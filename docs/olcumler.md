# Ölçümler

## Faz 1 — 2026-11-24

**Ortam:** AMD Ryzen 5 5500 (6 çekirdek / 12 iş parçacığı), 32 GB RAM, RTX 3060, Windows 11 Pro 10.0.26200, WebView2 Runtime 157.0.4341.60. Panel yan ekranda (1920×1080). Ölçülen derleme: Release yayını (`build.ps1`'deki `dotnet publish` komutu, `publish\godbless.exe`), `faz-1` dalı.

**Yöntem:** [`tools/olcum.ps1`](../tools/olcum.ps1). godbless.exe ve tüm alt süreçleri (WebView2) 10 sn aralıkla örneklenir.
- CPU = toplam işlemci süresi / (geçen süre × 12 mantıksal çekirdek).
- Bellek = özel bayt toplamı.
- Betik, ölçüm sırasında performans modu değişirse uyarı verir ve %1'i aşan örneklerde en çok CPU kullanan süreci yazar.

**Bütçe (plan, Genel kısıtlar):** oyun modunda CPU < %0,5 ve bellek < 200 MB; normal modda CPU < %2 ve bellek < 300 MB.

### Sonuçlar

Tablodaki üç değer: ortalama / medyan / en yüksek.

| # | Saat | Mod | WebView2 | Süre | CPU % | Bellek MB | Sonuç |
|---|---|---|---|---|---|---|---|
| 1 | 00:10 | normal (Çalışma, tam) | GPU açık | 10 dk | 0,21 / 0,19 / 0,58 | 252 / 261 / 264 | geçti |
| 2 | 00:21 | oyun (Oyun, şerit) | GPU açık | 10 dk | 0,69 / 0,26 / 11,42 | 246 / 234 / 276 | **geçersiz**: 6,5. dk'da profil elle normale döndü; 2.–3. dk'da kaynağı belirsiz, %11'e varan ~1 dk'lık sıçrama (tekrarlanmadı) |
| 3 | 00:34 | oyun | GPU açık | 10 dk | 0,25 / 0,25 / 0,39 | 242 / 239 / 269 | CPU geçti, **bellek kaldı** |
| 4 | 00:40 | normal | GPU kapalı (deneme) | 5 dk | 0,29 / 0,29 / 0,70 | 146 / 145 / 149 | geçti |
| 5 | 00:45 | oyun | GPU kapalı (deneme) | 5 dk | 0,35 / 0,33 / 0,55 | 145 / 146 / 153 | geçti |
| 6 | 01:16 | oyun (son derleme) | GPU kapalı | 10 dk | 0,36 / 0,34 / 0,80 | 140 / 140 / 148 | geçti |

**6. ölçüm hakkında:** 01:08:37–01:10:13 arasında oyun (Football Manager) kapandı ve yeniden açıldı; panel bu 1,6 dk'da normal moddaydı. O aralık çıkarılınca yalnız oyun modu (49 örnek): CPU ort %0,36, en yüksek %0,63; bellek ort 139 MB, en yüksek 147 MB.

**Normal mod, son derleme:** 10 dk ölçülemedi. Ölçüm sırasında Football Manager açıktı ve oyun algılama paneli oyun modunda tutuyordu. 4. ölçüm aynı çizim yapılandırmasıyla (GPU kapalı) alındı; son derlemedeki diğer değişiklikler yalnızca oyun modunu ve pencere sırasını etkiliyor.

### Bellek nereye gidiyor

Oyun modunda, süreç başına özel bellek:

| Süreç | GPU açık | GPU kapalı |
|---|---|---|
| godbless.exe (.NET çekirdek) | 34–35 MB | 30–32 MB |
| WebView2 tarayıcı | 40–41 MB | 40 MB |
| WebView2 GPU süreci | **122–128 MB** | **14–20 MB** |
| renderer (arayüz) | 50–51 MB | 27–34 MB |
| ağ + depolama yardımcıları, crashpad | 22 MB | 23 MB |
| **Toplam** | **~270 MB** | **~135–145 MB** |

GPU açıkken normal modda bellek ~2,5. dakikada 228 MB'tan 262 MB'a tek basamakta çıktı, sonra 252–264 MB'ta sabit kaldı; sızıntı işareti görülmedi.

### Karar: WebView2 GPU'suz çalışır

Kabuk `--disable-gpu` ile başlıyor (`ShellForm.InitializeAsync`).
- **Kazanç:** yaklaşık 100 MB bellek. Panel oyunla aynı ekran kartını paylaşmaz.
- **Bedel:** CPU'da yaklaşık +0,1 puan (oyun modu %0,25 → %0,36).
- **Geri almak:** tek satır. Panelde sürekli animasyon olmadığı için yazılımla çizim yeterli.

### Ölçümler sırasında bulunan ve düzeltilen hatalar

1. **Renderer önceliği oyun modunda geri dönüyordu.** Chromium, görünür renderer'ın önceliğini Normal'e çekiyor ve verimlilik modu (EcoQoS) bitini siliyordu. Artık oyun modunda 5 sn'de bir yeniden dayatılıyor (`ProcessLowering`, `ReassertSchedule`). Sonrasında tüm süreçler BelowNormal + EcoQoS; WebView2 çöküp yeniden kurulduktan sonra da öyle.
2. **Şerit en üstte kalmıyordu.** `ShowInTaskbar = false` WinForms'ta pencereyi gizli bir sahibe bağlıyor; sahipli pencere TOPMOST'ta tutunamıyordu. Sahip kaldırıldı; pencere `WS_EX_TOOLWINDOW` olduğu için görev çubuğunda ve Alt+Tab'da yine görünmüyor (UI Automation ile doğrulandı). Düzeltmeden sonra doğrudan şeritte 3 açılışın 3'ünde en üstteydi. Yedek olarak saniyelik kontrol (`ZOrderPolicy`) var; tetiklenirse günlüğe bir kez yazar.
3. **Alt+F4 / Görev Yöneticisi süreci askıda bırakıyordu.** Pencere kapanıyor, süreç tepside kalıyordu. Artık uygulamadan düzgünce çıkılıyor ve AppBar bırakılıyor.
4. **Gereksiz WPF referansı.** `Microsoft.Web.WebView2.Wpf.dll` derlemeden çıkarıldı (MSB3277 uyarısı).

## İlk gösterim odak testi (spec 11.2)

Football Manager öndeyken her yoldan bir açılış yapıldı. Açılıştan sonraki 6 sn boyunca 100 ms'de bir ön plandaki pencereye bakıldı.

| Yol | Sonuç |
|---|---|
| Doğrudan başlatma | godbless hiç öne geçmedi; panel 3,5 sn'de göründü |
| Masaüstü kısayolu (.lnk) | hiç öne geçmedi; 3,5 sn |
| Gezgin'den açma (çift tıkla aynı yol) | hiç öne geçmedi; 3,8 sn |
| Oturum açılışında `Run` kaydı | **yapılmadı**: oturumu kapatıp açmak gerekiyor → elle test listesinde |

## Elle testler (spec 11.5)

| Test | Durum | Sonuç |
|---|---|---|
| WebView2 sürecini sonlandırma | yapıldı | Tarayıcı süreci: ortam yeniden kuruldu. Renderer: arayüz yeniden yüklendi. 60 sn içinde 3. çöküş: arayüz durdu, uygulama açık kaldı. Yeniden kurulan süreçler oyun modunda BelowNormal. Tepsi ipucunun değiştiği ekranda görülmedi (kodda `UiStopped`'a bağlı). |
| Gerçek oyunla oyun algılama | yapıldı (Football Manager) | fm algılandı, panel Oyun profiline geçti (400 px şerit, en üstte), öncelikler düştü; oyun kapanınca geri döndü |
| Pencereyi kapatma (Alt+F4, Görev Yöneticisi) | yapıldı | Süreç düzgünce kapanıyor, çalışma alanı geri veriliyor |
| Monitör kablosunu çıkar/tak | bekliyor | |
| Gezgin'i yeniden başlat | bekliyor | |
| Uyku/uyanma (bekleyen erteleme varken) | bekliyor | |
| Ekran ölçeğini değiştir | bekliyor | |
| CS2 içinden panele tık | bekliyor | |
| Tam ekran YouTube (oyun sayılmamalı) | kısmen | Kullanıcı testinde şerit yan ekrandaki tam ekran videonun üstünde kalıyordu; düzeltildi (aşağıda), test penceresiyle doğrulandı. Oyun sayılıp sayılmadığı bekliyor |
| Gerçek WhatsApp / Discord mesajı | bekliyor | Yalnızca test bildirimiyle doğrulandı |
| Tepsi simgesi ve menüsü | bekliyor | |
| Medya komutları (oynat/duraklat, ileri, geri) | bekliyor | Çalan müziği değiştirmemek için denenmedi |
| Gerçek fareyle sürükle-bırak, klavye modu | klavye yapıldı | Kullanıcı testinde metin alanına yazılamıyordu; düzeltildi (aşağıda). Gerçek tıklama + gerçek tuşla doğrulandı. Sürükle-bırak bekliyor |
| İlk açılış ve "Windows açılınca başlat" | bekliyor | Aşağıdaki nota bakın |
| Oturum açılışında `Run` kaydından başlama (odak) | bekliyor | |

### Test ortamı notu

Bu ölçümler Claude masaüstü uygulamasının içinden başlatıldı. Uygulama bir MSIX paketi olduğu için oradan başlayan godbless örneklerinin yazmaları paket sanallaştırmasına girdi: `%APPDATA%`, `%LOCALAPPDATA%` ve büyük olasılıkla HKCU kayıt defteri, `…\Packages\Claude_…\LocalCache` altına yönlendirildi.
- Bu testler gerçek godbless verisine dokunmadı; gerçek veride ilk açılış hâlâ bekliyor.
- Aynı nedenle "Windows açılınca başlat" (HKCU `Run`) doğrulaması gerçek ortamda, godbless'i Gezgin'den açarak tekrarlanmalı.

## Kullanıcı testi düzeltmeleri (2026-11-25)

1. **Metin alanına yazılamıyordu.** Panel tıklamada etkinleşmediği için Chromium alanın `focus` olayını göndermiyordu. İstek artık alana basıldığı an (`pointerdown`) gidiyor; çekirdek, imleci kıpırdatmayan sahte bir fare girdisiyle paneli öne alıyor.
2. **Öne alınınca odak "Kapat" düğmesine kayıyordu.** WebView2 etkinleşmede odağı sayfanın ilk öğesine taşıyor. Kullanıcı başka yere ya da Tab'a basmadıysa alan 80 ms içinde geri odaklanıyor.
3. **Şerit tam ekran videonun üstünde kalıyordu.** Şeridin ekranını tamamen kaplayan görünür bir pencere varken şerit onun arkasına geçiyor, bitince en üste dönüyor. Büyütülmüş pencereler, araç pencereleri ve saydam kaplamalar sayılmıyor.
4. **Tama geçince panel kaybolmuş gibi görünüyordu.** Panel tama geçtiği anda bir kez öne geliyor, en üstte sabit kalmıyor (kullanıcı isteği).
