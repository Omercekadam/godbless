# godbless — Ölçüm denemesi bulguları

Deneme kodu (`spike/olcum/`) atılacak; bu dosya kalır; anonim örnekler `ui/src/lib/notifications/fixtures/bildirimler.json`e taşındı.
Ham kayıtlar (`spike/kayitlar/`) mesaj içeriği içerdiği için commit edilmez ve deneme bitince silinir.

Makine: Ryzen 5 5500 (6C/12T), RTX 3060, 32 GB, Windows 11 (26200), .NET SDK 10.0.101, WebView2 155.
Ekranlar: DISPLAY1 2560×1440 birincil; DISPLAY2 1920×1080 (S22D300) ana ekranın solunda.

| # | Soru | Durum |
|---|---|---|
| 1 | Paketsiz uygulama bildirimlere erişebiliyor mu, olay mı yoklama mı? | ✅ Ölçüldü |
| 2 | WhatsApp/Discord okununca bildirimi siliyor mu? | ✅ Ölçüldü |
| 3 | Ryzen CPU sıcaklığı | ✅ Karar: dahil edilmiyor |
| 4 | Tam ekran oyun algılama | ✅ Ölçüldü |
| 5 | Sahte panelin kaynak kullanımı + oyunda kare süreleri | ✅ Kaynak ölçüldü; kare süreleri kullanıcı kararıyla ölçülmedi |
| 6 | Odak çalmayan pencere + WebView2 | ✅ Doğrulandı; oyun içi tık Faz 1 elle testlerinde |
| 7 | Gerçek bildirim formatları | ✅ Ölçüldü |
| 8 | Temaların TN panelde görünümü | ✅ A seçildi |

## 1. Erişim ve olay/yoklama (2026-10-26)

- `GetAccessStatus` ve `RequestAccessAsync`: **Allowed**. Paketsiz bir konsol uygulaması bildirim merkezini okuyabiliyor.
- `NotificationChanged` olayına abone olmak: **COMException 0x80070490** (öğe bulunamadı). Paketsiz uygulamada olay yok.
- **Karar:** 1 sn aralıklı yoklama + fark alma (yeni id = eklendi, kaybolan id = silindi).
- **Maliyet:** ~16 dakika boyunca 60 sn'lik ölçümler: CPU **%0,07–0,14** (12 iş parçacığı toplamı), RAM **17–21 MB** (.NET çalışma ortamı dahil). Bütçenin (%0,5) çok altında.
- Bazı uygulamaların bildirimlerinde `AppInfo` okunamıyor (uygulama adı `?`). WhatsApp ve Discord'da sorun yok. Tanınmayan uygulamalar için yedek tanıma gerekecek.

## 2. Okununca silinme (2026-10-26)

Her iki uygulama da mesaj okununca kendi bildirimini merkezden siliyor. "Listeden düşme"nin otomatik yolu çalışıyor.

Ama iki uygulama farklı davranıyor:

- **WhatsApp:** Aynı sohbetten yeni mesaj gelince **önceki bildirimi aynı anda siliyor**. Merkezde sohbet başına hep tek bildirim kalıyor. Sohbet açıkken gelen mesajın bildirimi ~1 sn içinde siliniyor.
- **Discord:** Aynı sohbetin bildirimlerini **biriktiriyor**; okununca hepsini aynı turda siliyor. Sunucu kanalı ayrı sohbet.

**Tasarıma etkisi:**
- Kart sayacı merkezdeki bildirim sayısından değil, **"eklendi" olaylarından** hesaplanmalı (WhatsApp'ta merkezde hep 1 tane var).
- Ayırt etme kuralı: aynı yoklama turunda aynı sohbet için hem ekleme hem silme varsa → **yer değiştirme**, kart kalır, sayaç artar. Sadece silme varsa → **okundu**, kart düşer.
- Panel yeniden başlarsa WhatsApp sohbetlerinin sayacı 1'den başlar (merkezde sadece son mesaj var). Kabul edilebilir sınır.

## 3. Ryzen CPU sıcaklığı (2026-10-26, araştırma)

- Ryzen sıcaklığı çekirdek seviyesinde sürücü ister. Eski WinRing0, Defender tarafından zararlı olarak işaretleniyor; LibreHardwareMonitor ve FanControl PawnIO'ya geçti.
- FACEIT, PawnIO'yu imza sertifikası yüzünden engelledi (Eylül 2025); geliştiriciye göre 2.1.0 (Şubat 2026) ile çözüldü. Kullanıcı FACEIT ile CS2 oynuyor; risk kabul edilmedi.
- **Karar (kullanıcı):** CPU sıcaklığı panelde **yok**. CPU yükü (Windows sayaçları) ve GPU sıcaklığı/yükü (NVML) sürücüsüz okunur.
- **Mimariye etkisi:** Yönetici yetkili ayrı sensör yardımcısına gerek kalmadı. Uygulamanın tamamı normal kullanıcı yetkisiyle çalışır; tasarımdan bir güvenlik açısından hassas parça çıktı.
- Kaynaklar: [PawnIO.Setup #1](https://github.com/namazso/PawnIO.Setup/issues/1), [FanControl](https://github.com/Toto-Wolf/FanControl), [FanControl #3537](https://github.com/Rem0o/FanControl.Releases/discussions/3537).

## 4. Tam ekran oyun algılama (2026-10-26, CS2)

`SHQueryUserNotificationState` + öndeki pencerenin ekranı tamamen kaplayıp kaplamadığı, saniyede bir.

| Durum | Windows durumu | Öndeki pencere |
|---|---|---|
| CS2 "Tam ekran", oyunda | `RUNNING_D3D_FULL_SCREEN` | cs2, DISPLAY1'i kaplıyor |
| CS2 "Tam ekran", Alt-Tab ile çıkıldı | `ACCEPTS_NOTIFICATIONS` (oyun küçülür) | başka uygulama |
| CS2 "Tam ekran pencereli", oyunda | `BUSY` | cs2, DISPLAY1'i kaplıyor |
| CS2 "Tam ekran pencereli", Alt-Tab ile çıkıldı | **`BUSY` sürüyor** (oyun açık olduğu sürece) | başka uygulama |
| Opera'da tam ekran YouTube | `BUSY` | opera, DISPLAY1'i kaplıyor → **yanlış pozitif** |
| Masaüstüne tıklama | `ACCEPTS_NOTIFICATIONS` | explorer ekranı kaplıyor (durum BUSY olmadığı için tetiklemez) |

**Tasarıma etkisi (kural):**
- Oyun başladı = `RUNNING_D3D_FULL_SCREEN` **veya** (`BUSY` **ve** öndeki pencere ana ekranı tamamen kaplıyor **ve** süreç istisna listesinde değil).
- Girişte oyunun süreç adı hatırlanır; çıkış = durum `ACCEPTS_NOTIFICATIONS`'a döndükten 5 sn sonra ya da süreç kapandığında.
- Pencereli oyunda Alt-Tab sırasında `BUSY` sürdüğü için panel Oyun profilinde kalır (istenen davranış).
- İstisna listesi varsayılan olarak dolu gelmeli: tarayıcılar (opera, chrome, msedge, firefox, brave), video oynatıcılar (vlc, mpv, mpc-hc), explorer.

## 5. Sahte panelin kaynak kullanımı (2026-10-26)

A temalı sahte panel (WebView2, saniyede bir güncelleme, oyun modu iyileştirmeleri **yok**), ~10 dk, 10 sn aralıklı 57 ölçüm:

- CPU (12 iş parçacığı toplamı): ortalama **%0,26**, medyan **%0,16**, en yüksek %2,53 (tıklama/tema değişimi anları).
- Özel bellek (çekirdek + tüm WebView2 süreçleri): **167–198 MB**. En büyük pay WebView2 GPU süreci (~70 MB).
- Normal mod bütçesinin (CPU %2, RAM 300 MB) rahatça altında; oyun modu bütçesinin (CPU %0,5, RAM 200 MB) sınırında ama altında. Oyun modundaki düşük bellek hedefi ve düşük öncelik henüz uygulanmadı; bunlarla daha da düşmesi beklenir.

**Kare süreleri:** İlk deneme geçersizdi (kayıt sırasında oyun büyük ölçüde arka plandaydı; CS2 odakta değilken FPS'ini ~30-40'a düşürüyor). **2026-10-26: Kullanıcı kare süresi ölçümünden vazgeçti.** Tasarımdaki önlemler (animasyon yok, saniyede bir güncelleme, oyun modunda düşük öncelik ve verimlilik modu) yerinde kalır; panel oyunda takılma yaratırsa kullanım sırasında fark edilip ele alınır.

## 6. Odak çalmayan pencere (2026-10-26)

`WS_EX_NOACTIVATE` + `WS_EX_TOOLWINDOW` + `WS_EX_TOPMOST` + `WM_MOUSEACTIVATE → MA_NOACTIVATE`, içinde WebView2.

- 30'dan fazla tıklamada sistemin öndeki penceresi **hiç değişmedi** (Opera ve Claude önde kaldı).
- Sadece ilk tıklamada formun kendi iş parçacığı içinde bir `Activated` olayı oluştu, ama ön plan değişmedi.
- Kullanıcı gözlemi: oyunda panele tıklayınca oyun odağı kaybetmedi. Kayıtta CS2 öndeyken yapılmış bir tık görünmüyor; bu kontrol Faz 1'in elle test listesinde (plan Görev 18) gerçek panelle yapılır.

Deneme kodu (`spike/olcum/`, `spike/olcum-kare.ps1`) ve ham kayıtlar 2026-10-26'da silindi.

## 8. TN panelde temalar (2026-10-26)

Kullanıcı üç temayı S22D300'de oturduğu yerden karşılaştırdı: **A (Sakin) en okunaklı.** Varsayılan tema A olarak kesinleşti.

## 7. Bildirim formatları (2026-10-26)

Anonim örnekler ve olay dizileri: `ui/src/lib/notifications/fixtures/bildirimler.json` (çözümleyici testlerinin girdisi).

| Uygulama / tür | metin[0] | metin[1] |
|---|---|---|
| WhatsApp özel | gönderen | mesaj |
| WhatsApp grup | grup adı | `Gönderen` + **U+200E** + `: mesaj` |
| WhatsApp grup yanıtı | grup adı | `Size yanıt verdi: ` + yukarıdaki biçim (yerelleştirilmiş!) |
| WhatsApp çıkartma | grup adı | `Gönderen‎:  Çıkartma‎` (medya yer tutucusu, yerelleştirilmiş) |
| Discord özel | kullanıcı adı | mesaj |
| Discord sunucu | `⁨gönderen⁩ (⁨#kanal⁩, ⁨Sunucu⁩)`, parçalar **U+2068/U+2069** ile sarılı | mesaj; etiket `⁨@Görünen Ad⁩` |

**Tasarıma etkisi:**
- Tüm örnekler `ToastGeneric` şablonu, 2 metin satırı.
- WhatsApp'ta özel/grup ayrımı: metin[1]'de U+200E'li `İsim‎:` öneki varsa grup.
- WhatsApp ifadeleri ("Size yanıt verdi", "Çıkartma") Windows/WhatsApp diline göre değişir; çözümleyici Türkçe ve İngilizce kalıpları tanımalı, tanımazsa metni olduğu gibi göstermeli.
- Discord sunucu mesajında gruplama anahtarı `Sunucu #kanal`; anahtar kelime kuralı (`@Ömer`) etiketi yakalayabiliyor.
- Görünmez yön karakterleri ayrıştırmadan önce temizlenmeli, gösterimde de atılmalı.
