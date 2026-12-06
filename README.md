# godbless

**Yan ekranın için sürekli açık duran, sessiz bir kontrol paneli.**

WhatsApp, Discord ve diğer uygulamaların Windows bildirimlerini bir akış olarak değil, **"cevap bekleyenler" listesi** olarak gösterir. Çalan şarkıyı ve sözlerini, sistem durumunu, Claude Code oturumlarını, notlarını, zamanlayıcını ve kısayollarını tek ekranda toplar. Oyuna girerken tek tıkla ince bir şeride iner ve kaynak kullanımını kısar.

![godbless — Cam teması, tam düzen](docs/gorseller/panel.jpg)

<sub>Ekran görüntüsündeki bildirimler ve şarkı örnek veridir.</sub>

## İçindekiler

- [Özellikler](#özellikler)
- [Kurulum](#kurulum)
- [İlk açılış](#i̇lk-açılış)
- [Kullanım](#kullanım)
- [Gizlilik](#gizlilik)
- [Kaynaktan derleme](#kaynaktan-derleme)
- [Bilinen sınırlar](#bilinen-sınırlar)
- [Lisans](#lisans)

## Özellikler

| | |
|---|---|
| 💬 **Bildirim panosu** | Mesajlar sohbet başına tek kart olur ve cevaplayana kadar durur. Bekleme süresi renkle yaşlanır; sabitleme, susturma, erteleme, gizli mod. Adın geçen mesaj en üste çıkar. |
| 🎵 **Medya ve şarkı sözleri** | Çalan parça ve kontroller. Sözler şarkıyla senkron akar ([LRCLIB](https://lrclib.net)). |
| ✨ **Söz kartında ışık** | Kartın çevresinde albüm kapağı renklerinde, müziğin gerçek vuruşuyla atan bir hale. Sakin bölümde kısık, nakaratta parlak. |
| 🌤️ **Saat ve hava durumu** | Saat, tarih; sıcaklık, hissedilen, en yüksek/en düşük ve sıradaki yağmur ([Open-Meteo](https://open-meteo.com), anahtarsız). |
| 🖥️ **Sistem ve ağ** | CPU, GPU (NVIDIA: yük, sıcaklık, VRAM), RAM; modem ve internet ping'i, indirme/yükleme. Eşik aşılınca uyarı. |
| 🤖 **Claude Code** | Cevap ya da izin bekleyen oturumlar en üstte; 5 saatlik ve haftalık kullanım limitin. |
| 🔊 **Ses** | Çıkış cihazı değiştirme, çıkış/mikrofon sesi ve uygulama bazında ses. |
| ⚡ **Kısayollar** | Uygulama, klasör, site, betik, hazır eylemler (kilitle, ekranı kapat, mikrofonu kapat) ve tek tıkla açılan gruplar. |
| 📝 **Notlar, görevler, zamanlayıcı** | Renkli not duvarı, Bugün/Sırada/Bitti panosu, pomodoro. |
| 🎮 **Oyun modu** | Tek tıkla şeride iner, ekran kartını oyuna bırakır, arka plan işlerini kısar. |
| 🎨 **Temalar** | Sakin, CarPlay ve Cam (kendi arka plan görselinle) iskeletleri; 8 renkli tema editörü. |

## Kurulum

### Gereksinimler

- **Windows 10 2004 (19041)** veya üstü; Windows 11 önerilir. Süreç ses yakalama (söz kartı ışığı) Windows 10 2004+ ister.
- **[.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)** (x64). İndirme sayfasında ".NET Desktop Runtime" başlığı altındadır.
- **WebView2 Runtime.** Windows 11'de hazır gelir; Windows 10'da yoksa [buradan](https://developer.microsoft.com/microsoft-edge/webview2/) "Evergreen Bootstrapper" ile kurulur.

Yönetici izni gerekmez.

### Hazır sürümle

1. [Releases](../../releases) sayfasından son `godbless-*-win-x64.zip` dosyasını indir.
2. Zip'i kalıcı bir klasöre çıkar (ör. `%LOCALAPPDATA%\Programs\godbless`). İndirilenler klasöründe bırakma; Windows ile başlat ayarı bu yolu kullanır.
3. `godbless.exe`'yi çalıştır. SmartScreen uyarı verirse "Ek bilgi → Yine de çalıştır" (uygulama imzasızdır).

Güncellemek için uygulamayı tepsiden kapat, yeni zip'in içeriğini aynı klasöre yaz. Ayarların `%APPDATA%\godbless` altında olduğu için korunur.

### Kaynaktan

[Kaynaktan derleme](#kaynaktan-derleme) bölümüne bak; sonuç `publish\godbless.exe` olur.

## İlk açılış

1. **Anahtar kelimeler:** adın, takma adın. Bir mesajda geçerse o sohbet en üste çıkar.
2. **Ekran:** panelin açılacağı ekranı ve kenarı seç (sonradan Düzenle → "Paneli taşı" ile değişir).
3. **Windows açılınca başlat:** isteğe bağlı; yalnızca onay verirsen kayıt defterine yazılır.
4. **Bildirim erişimi:** Windows izin ister; "İzin ver" de. Kaçırırsan Ayarlar → Kurulum → "Çöz".

İsteğe bağlı ayarlar:

- **Hava durumu:** Ayarlar → Sistem ve zamanlayıcı → "Hava durumu şehri" (yazıp Enter).
- **Tema:** Ayarlar → Tema. Cam temasında "Arka plan görseli seç…" ile kendi görselin.
- **Söz kartında ışık:** Ayarlar → Tema (varsayılan açık).

## Kullanım

### Üst çubuk

| Düğme | İş |
|---|---|
| Profil adı ▾ | Profiller arasında geçiş (ör. Çalışma, Oyun) |
| 🎮 | Oyun modu aç/kapat |
| ⤡ | Şerit ↔ tam düzen |
| ✎ | Düzenleme modu: modülleri sürükle, S/M/L boyutla, paneli başka ekrana taşı |
| ⚙ | Ayarlar |

### Bildirim kartları

- Karta tıklayınca uygulama öne gelir ve kart düşer.
- Sağ tık: sabitle / normal / sessiz, erteleme, "Göreve çevir".
- Kart, uygulamada cevap verince ya da bildirim temizlenince kendiliğinden düşer.

### Oyun modu

Üst çubuktaki oyun kolu ya da tepsideki "Oyun modu (aç/kapat)". Oyun profiline geçer: ince şerit, ekran kartı kullanılmaz (`--disable-gpu`), izleyiciler seyrekleşir. Tekrar basınca önceki profile döner. Oyun algılama otomatik değildir; ne zaman gerektiğine sen karar verirsin.

### Klavye kısayolları

Ayarlar'dan değiştirilebilir.

| Kısayol | İş |
|---|---|
| `Ctrl+Alt+H` | Gizli mod (mesaj metinleri gizlenir) |
| `Ctrl+Alt+P` | Sıradaki profil |
| `Ctrl+Alt+G` | Paneli öne getir |
| `Ctrl+Alt+N` | Hızlı not (Enter kaydeder, Esc kapatır) |

### Betiklerden kart düşürmek

Panel açıkken komut satırından (yalnızca aynı kullanıcı):

```powershell
godbless.exe notify --title "Derleme" --text "bitti" --app "build"
```

Çıkış kodu: `0` gönderildi, `1` panel açık değil, `2` hatalı argüman. Dakikada en fazla 30 kart.

### Claude Code kullanım limiti

Claude Code'a giriş yaptıysan modül 5 saatlik ve haftalık limit yüzdesini kendiliğinden gösterir. Claude Code statusLine'ına `godbless.exe usage` eklersen veri anlık gelir. Ayrıntı: [docs/faz-4-kararlar.md](docs/faz-4-kararlar.md).

## Gizlilik

- **Mesaj içerikleri hiçbir zaman diske veya günlüğe yazılmaz.** Ertelemeler yalnızca sohbet adını saklar.
- **Söz kartı ışığı** yalnızca çalan müzik uygulamasının sesini bellekte işler; ses kaydedilmez, gönderilmez.
- **Dışarıya giden istekler:** şarkı sözleri için parça adı/sanatçı/albüm/süre ([lrclib.net](https://lrclib.net)), hava durumu için şehir adı ve koordinat ([open-meteo.com](https://open-meteo.com)), ping için modem ve `1.1.1.1`. Claude kullanım limiti için Anthropic. Arayüzün güvenlik politikası (CSP) başka hiçbir adrese bağlantıya izin vermez.
- **Claude Code:** `~/.claude/.credentials.json` içinden yalnızca erişim anahtarı okunur, hiçbir yere yazılmaz ve günlüğe geçmez.

| Ne | Nerede |
|---|---|
| Ayarlar, profiller, notlar, temalar, kısayollar | `%APPDATA%\godbless\data\` (her dosyanın `.bak` yedeği var) |
| Günlük | `%APPDATA%\godbless\logs\godbless.log` (en fazla 3 × 5 MB) |
| WebView2 verisi | `%LOCALAPPDATA%\godbless\WebView2` |
| Windows ile başlama | `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\godbless` (yalnızca onayla) |

Kaldırmak için: uygulamayı kapat, Ayarlar'dan "Windows açılınca başlat"ı kapat (ya da kayıt anahtarını sil), program klasörünü ve yukarıdaki iki `godbless` klasörünü sil.

## Kaynaktan derleme

Ek gereksinimler: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) ve Node.js 24.

```powershell
git clone https://github.com/Omercekadam/godbless.git
cd godbless
./build.ps1
```

`build.ps1` sırayla arayüz bağımlılıklarını kurar, lint ve testleri çalıştırır, arayüzü derler, C# testlerini çalıştırır ve `publish\` klasörüne yayın sürümünü çıkarır. Panel açıksa önce kapat.

### Geliştirme

Arayüzü Vite ile canlı geliştirmek için iki terminal:

```powershell
npm --prefix ui run dev
```

```powershell
$env:GODBLESS_DEV_URL = 'http://localhost:5173'; dotnet run --project src/Godbless
```

Arayüzü tek başına tarayıcıda açarsan (`http://localhost:5173`) örnek verilerle çalışır; `?tema=cam` ilk açılışı atlar.

Testler:

```powershell
npm --prefix ui run test
```

```powershell
dotnet test godbless.sln
```

### Yapı

| Klasör | İçerik |
|---|---|
| `src/Godbless` | Windows uygulaması: WinForms + WebView2 kabuğu, bildirim/medya/ses/sistem izleyicileri, tepsi, kısayollar |
| `src/Godbless.Core` | Platformdan bağımsız mantık: köprü komutları, kurallar, vuruş dedektörü, LRC ayrıştırma |
| `src/Godbless.Tests` | C# testleri (xUnit) |
| `ui` | Svelte 5 + TypeScript arayüz |
| `docs` | Tasarım belgeleri, faz kararları, ölçümler |

Arayüz ile çekirdek yalnızca tanımlı bir mesaj köprüsüyle konuşur. Hiçbir komut serbest dosya yolu, komut satırı ya da süreç kimliği almaz. Dosyalar yalnızca Windows'un kendi dosya seçicisinden gelir.

## Bilinen sınırlar

- Karta tıklayınca belirli sohbete gidilemez; yalnızca uygulama öne gelir.
- Uygulama Windows bildirimi üretmezse (sohbet açıkken, bildirimleri kapalıyken) panel de görmez. WhatsApp'ta önizleme kapalıysa kartta yalnızca "Yeni mesaj" yazar.
- GPU bilgisi yalnızca NVIDIA'da; CPU sıcaklığı bilinçli olarak yok (çekirdek sürücüsü gerekir).
- Varsayılan ses cihazını değiştirmek belgelenmemiş bir Windows arabirimiyle yapılır; bir Windows güncellemesi bozabilir.
- Şarkı sözleri topluluk veritabanından gelir; az bilinen parçalarda olmayabilir. Tarayıcıdaki videolarda başlık ve sanatçı çoğunlukla eşleşmez.
- Claude Code oturum dosyaları ve kullanım adresi belgelenmemiştir; değişirse ilgili modül sessizce boş kalır ya da "alınamıyor" yazar.

## Lisans

[MIT](LICENSE). Bazı teknikler [PhoneBox](https://github.com/ersinkoc/phonebox)'tan (MIT) uyarlandı; ayrıntılar [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)'de.
