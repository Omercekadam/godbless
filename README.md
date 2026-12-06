# godbless

Yan ekranda sürekli açık duran küçük bir pano. WhatsApp, Discord ve diğer uygulamaların Windows bildirimlerini bir akış olarak değil, **"cevap bekleyenler" listesi** olarak gösterir. Çalan medyayı gösterir ve kontrol eder. Oyun modunu açınca (üst çubuktaki oyun kolu düğmesi ya da tepsi) ince bir şeride geçer ve kaynak kullanımını kısar.

Faz 1 kapsamı: bildirim panosu (öncelik, erteleme, gizli mod), medya, saat, profiller (şerit / tam ekran, ekran seçimi), oyun algılama ve performans modu (oyun algılama 2026-12-06'da kaldırıldı; oyun modu artık elle), tepsi menüsü, genel kısayollar, üç tema iskeleti. Ayrıntılı tasarım: [docs/superpowers/specs/2026-10-26-godbless-design.md](docs/superpowers/specs/2026-10-26-godbless-design.md).

## Gereksinimler

- Windows 10 2004 (19041) veya üstü; Windows 11 önerilir
- [.NET 10 SDK](https://dotnet.microsoft.com/download) (yalnızca çalıştırmak için .NET 10 Desktop Runtime yeter)
- Node.js 24 (arayüz derlemesi için)
- WebView2 Runtime (Windows 11'de hazır gelir)

Yönetici izni gerekmez; uygulama hiçbir yerde yönetici yetkisi istemez.

## Derleme

```powershell
./build.ps1
```

Sırayla arayüz bağımlılıklarını kurar, lint ve testleri çalıştırır, arayüzü derler, C# testlerini çalıştırır ve `publish\` klasörüne yayın sürümünü çıkarır. Bir adım başarısız olursa durur. Sonuç: `publish\godbless.exe`.

## Geliştirme

Arayüzü Vite ile canlı geliştirmek için iki terminal:

```powershell
npm --prefix ui run dev
```

```powershell
$env:GODBLESS_DEV_URL = 'http://localhost:5173'; dotnet run --project src/Godbless
```

`GODBLESS_DEV_URL` yalnızca Debug derlemede okunur; Release her zaman paketlenmiş arayüzü (`wwwroot`) yükler. Arayüzü tek başına tarayıcıda açarsanız (`http://localhost:5173`) sahte verilerle çalışır.

Şarkı sözleri kartının çevresinde, albüm kapağı renklerinde müziğin vuruşuyla atan bir ışık var (Ayarlar → Tema → "Söz kartında ışık"). Vuruş, yalnızca çalan müzik uygulamasının sesinden bellekte çıkarılır; ses kaydedilmez, hiçbir yere gönderilmez.

WebView2 çalışma (normal) modunda ekran kartını kullanır, oyun modunda GPU'suz çalışır (`--disable-gpu`; panel oyunla ekran kartını paylaşmaz). Mod değişince arayüz bir kez yeniden yüklenir (bekleyen kayıtlar önce yazılır); son mod `data/perf-mode.txt` dosyasında tutulur, açılışta doğrudan doğru ayarla kurulur. Uzaktan hata ayıklama için `WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS` ortam değişkenini kullanırsanız bu ayarı her iki modda da ezer.

Testler:

```powershell
npm --prefix ui run test
```

```powershell
dotnet test godbless.sln
```

Performans ölçümü (uygulama açıkken): `./tools/olcum.ps1 -Label normal`. Sonuçlar [docs/olcumler.md](docs/olcumler.md)'de.

## Kullanım

- **İlk açılış:** anahtar kelimeler (adınız, takma adınız; bir mesajda geçerse o sohbet en üste çıkar), ekran kontrolü ve "Windows açılınca başlat" onayı sorulur.
- **Bildirim erişimi:** Windows ilk açılışta izin ister. Kapalıysa Ayarlar → Kurulum → "Çöz".
- **Kartlar:** tıklayınca uygulama öne gelir ve kart düşer. Sağ tık menüsünde öncelik (sabitle / normal / sessiz) ve erteleme var.
- **Yerleşim:** tam düzen genişliğe göre 1–3 sütun; uzayan modüller boşluğu S/M/L oranında paylaşır. Üst çubuktaki şerit düğmesi normal modda paneli şeride indirir, tekrar basınca tam düzene döner.
- **Düzenleme modu:** üst çubuktaki kalem simgesi (yalnızca normal modda). Modülleri sürükleyerek sıralayın ya da başka sütuna taşıyın, S/M/L ile boyutlandırın, "Paneli taşı" ile paneli başka ekrana sürükleyin.
- **Sistem / Ağ:** sistem kartına tıklamak Görev Yöneticisi'ni açar. CPU, GPU (yük, sıcaklık, VRAM; NVIDIA sürücüsüyle), RAM, açık kalma süresi; modem ve internet ping'i, indirme/yükleme. Eşik aşılınca değer uyarı rengine ve "▲" işaretine döner, tam düzende en çok CPU kullanan 3 işlem görünür. Eşikler Ayarlar → Sistem.
- **Yayında göstergesi:** mikrofonu ya da kamerayı kullanan uygulama üst çubukta yazar ("Mikrofon · Discord").
- **Claude Code:** cevap ya da izin bekleyen oturumlar bildirimlerin üstünde görünür; oturum yeniden çalışınca düşer.
- **Görevler ve zamanlayıcı:** Bugün / Sırada / Bitti (yalnızca tam düzende), sürükle-bırak, çift tıkla düzenle. Bildirim menüsündeki "Göreve çevir" yalnızca sohbet adıyla görev açar. Zamanlayıcıda hazır süreler, pomodoro 25/5 ve "Özel" (saat + dakika, en fazla 24 sa); ses isteğe bağlı.
- **Not duvarı:** renkli not kutucukları; tıklayınca not defteri açılır (başlık, içerik, renk). Başlık boşsa ilk cümle başlık olur.
- **Bildirim logoları:** kartta bildirimi gönderen uygulamanın simgesi görünür.
- **Claude kullanımı:** 5 saatlik ve haftalık limit yüzdesi ve sıfırlanma saati. Veri Claude Code statusLine'ından (`godbless.exe usage`) ya da yoksa Claude Code girişiyle 5 dakikada bir gelir; ayrıntı `docs/faz-4-kararlar.md`.
- **CarPlay ve Cam temaları:** Ayarlar → Tema. CarPlay: siyah zemin, çerçevesiz yuvarlak kartlar, büyük kalın rakamlar. Cam: kartlar buzlu cam, arkada kendi seçtiğin görsel. "Arka plan görseli seç…" ile görsel uygulamaya küçültülüp kopyalanır (JPG/PNG/BMP, en fazla 30 MB); karartma ve göster/gizle ayarı var. Bu iki temada kısayollar CarPlay ana ekranı gibi simge olarak görünür; her kısayola "Simge…" ile kendi PNG/JPG simgeni atayabilirsin.
- **Şarkı sözleri:** çalan parçanın sözleri şarkıyla senkron akar, o anki satır vurgulanır (şeritte tek satır, tamda birkaç satır). Satır değişirken eski satır yukarı süzülüp kaybolur, liste yumuşakça kayar. Sözler [LRCLIB](https://lrclib.net)'ten gelir (modülde kaynak yazısı gösterilmez): yalnızca modül görünürken ve parça değişince parça adı, sanatçı, albüm ve süre lrclib.net'e gönderilir. Sözler yalnızca bellekte tutulur. Spotify'ın kendi sözleri kullanılmaz (resmi API yok, hesap çerezi gerekirdi). Senkron söz yoksa düz metin ya da "bulunamadı" görünür. Modülü kaldırmak için Ayarlar → Profiller.
- **Tema editörü:** Ayarlar → Tema (yalnızca normal modda): 8 renk, canlı kontrast uyarısı, dosyaya dışa/içe aktarma, profil başına tema.
- **Ses:** çıkış cihazını değiştirme, çıkış ve mikrofon sesi/sessizliği, uygulama bazında ses. Şeritte cihaz adı, ses ve mikrofon düğmeleri, altında çıkış, mikrofon ve uygulama kaydırıcıları.
- **Kısayol paneli:** uygulama (Başlat menüsünden ya da dosyadan), klasör, betik, site, hazır eylemler (kilitle, ekranı kapat, mikrofonu/sesi kapat-aç) ve gruplar (ör. "Beach Game": Unity Hub + GitHub + Claude tek tıkla). Uygulama zaten açıksa yeniden açılmaz, penceresi öne gelir (tepsiye küçülmüş uygulamalar yeniden başlatılır, tek örnekliyse kendini öne getirir). İlk açılışta Beach Game, YouTube, Claude ve Spotify hazır gelir. Ayarlar → Kısayol paneli. Dosya yolları yalnızca Windows dosya seçicisiyle eklenir; betikler argümansız çalışır.
- **Oyun modu:** üst çubuktaki oyun kolu düğmesi ya da tepsideki "Oyun modu (aç/kapat)". Açınca oyun profiline (varsayılan: şerit + performans modu) geçer, tekrar basınca önceki profile döner. Hangi profilin kullanılacağı Ayarlar → Profiller'de "Oyun modunda bu profil kullanılsın". Otomatik oyun algılama yok.
- **Tepsi simgesi:** profil seçimi, gizli mod, oyun modu, paneli öne getirme, Ayarlar, çıkış.

Varsayılan kısayollar (Ayarlar'dan değişir):

| Kısayol | İş |
|---|---|
| Ctrl+Alt+H | Gizli mod (mesaj metinleri gizlenir) |
| Ctrl+Alt+P | Sıradaki profil |
| Ctrl+Alt+G | Paneli öne getir |
| Ctrl+Alt+N | Hızlı not (klavye odağı alır; Enter kaydeder, Esc kapatır) |

Betiklerden ve Claude Code hook'larından panele kart düşürmek için (panel açıkken; yalnızca aynı kullanıcı):

```powershell
godbless.exe notify --title "Derleme" --text "bitti" --app "build"
```

Çıkış kodu: 0 gönderildi, 1 panel açık değil, 2 hatalı argüman. Kart düz metindir, diske yazılmaz; dakikada en fazla 30 kart.

## Veri ve kayıtlar

| Ne | Nerede |
|---|---|
| Ayarlar, profiller, kurallar, ertelemeler, kartlar ve notlar, zamanlayıcı, temalar, kısayollar, arka plan (`background*.jpg`), kısayol simgeleri (`shortcut-icons\`) | `%APPDATA%\godbless\data\*.json` (her birinin `.bak` yedeği var) |
| Uygulama günlüğü | `%APPDATA%\godbless\logs\godbless.log` (en fazla 3 × 5 MB) |
| WebView2 verisi | `%LOCALAPPDATA%\godbless\WebView2` |
| Windows ile başlama | `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\godbless` (yalnızca onay verilirse) |

**Mesaj içerikleri hiçbir zaman diske veya günlüğe yazılmaz.** Ertelemeler ve "Göreve çevir" yalnızca sohbet adını saklar. Claude Code için yalnızca `%USERPROFILE%\.claude\sessions\*.json` durum dosyalarının pid/klasör/ad/durum alanları okunur. Kullanım limiti için `.credentials.json` içinden yalnızca erişim anahtarı okunur, hiçbir yere yazılmaz.

## Bilinen sınırlar

- Karta tıklayınca belirli sohbete gidilemez; yalnızca uygulama öne gelir.
- Panel yeniden başlayınca WhatsApp kartlarının sayacı 1'den başlar (bildirim merkezinde yalnızca son mesaj durur).
- Uygulama Windows bildirimi üretmezse (sohbet açıkken, bildirimleri kapalıyken) panel de görmez. WhatsApp'ta önizleme kapalıysa kartta yalnızca "Yeni mesaj" yazar.
- Discord'un kendi sustur durumu görünmez.
- Varsayılan ses cihazını değiştirmek belgelenmemiş bir Windows arabirimiyle yapılır; bir Windows güncellemesi bozabilir (diğer ses ayarları etkilenmez).
- CPU sıcaklığı bilinçli olarak yok (çekirdek sürücüsü gerekir). GPU bilgisi yalnızca NVIDIA'da.
- Claude Code oturum dosyaları Claude Code'un iç biçimidir; değişirse modül sessizce boş kalır.
- Claude kullanım yedek yolu belgelenmemiş bir Anthropic adresi kullanır; değişirse modül "alınamıyor" yazar. Giriş anahtarının süresi dolunca (yaklaşık 8 saatte bir) panel senin `claude.exe` programını penceresiz çalıştırır ve yenilemeyi o yapar: önce ücretsiz `claude auth status`, o yetmezse araçsız, eklentisiz, haiku ile tek kelimelik bir istek (5 saatlik limitten çok küçük bir pay). En fazla 30 dakikada bir dener; olmazsa modül terminalde bir kez `claude` çalıştırmanı söyler. Yalnızca `~/.local/bin` ya da PATH'teki `claude.exe` aranır (npm'in `claude.cmd`'si kullanılmaz). Masaüstü uygulamasının Code sekmesi statusLine çalıştırmaz.
- Şarkı sözleri topluluk veritabanından gelir: az bilinen parçalarda olmayabilir, bazen birkaç yüz ms kayık olabilir. Tarayıcıdaki videolarda (YouTube) başlık ve sanatçı çoğunlukla eşleşmez.
- Oyun içi kare süresi etkisi ölçülmedi (kullanıcı kararı, 2026-10-26); takılma fark edilirse performans modu gözden geçirilir.

## Lisans ve teşekkür

Bazı teknikler [PhoneBox](https://github.com/ersinkoc/phonebox)'tan (MIT) uyarlandı; ayrıntılar [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)'de.
