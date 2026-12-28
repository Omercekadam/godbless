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
| 🎚️ **Ses spektrumu** | Çalan müziğin frekansları, albüm kapağı renklerinde ince çubuklar olarak akar. Oyun modunda durur. |
| 🌤️ **Saat ve hava durumu** | Saat, tarih; sıcaklık, hissedilen, sıradaki yağmur ve 5 günlük tahmin. Tıklayınca rüzgâr, nem ve günlerin yağış ihtimali; bir güne tıklayınca saat saat tahmini tarayıcıda ([Open-Meteo](https://open-meteo.com), anahtarsız). |
| 🖥️ **Sistem ve ağ** | CPU, GPU (NVIDIA: yük, sıcaklık, VRAM), RAM; modem ve internet ping'i, indirme/yükleme. Eşik aşılınca uyarı. |
| 🤖 **Claude Code** | Cevap ya da izin bekleyen oturumlar en üstte. İstersen Claude notlarını ve görev panonu okur, düzenler, sana verdiğin işi alır. |
| 📊 **Kullanım limitleri** | Claude ve Antigravity'nin 5 saatlik ve haftalık doluluğu; büyük boyda yan yana. |
| 🔊 **Ses** | Çıkış cihazı değiştirme, çıkış/mikrofon sesi ve uygulama bazında ses. |
| ⚡ **Kısayollar** | Uygulama, klasör, site, betik, hazır eylemler (kilitle, ekranı kapat, mikrofonu kapat) ve tek tıkla açılan gruplar. |
| 📝 **Notlar, görevler, zamanlayıcı** | Renkli not duvarı (önemli notu başa sabitle, satırları işaretlenen maddelere çevir, eski hallerine dön), 30 günlük çöp kutusu, Bugün/Sırada/Bitti panosu (görevlere tarih verilebilir), pomodoro. |
| 🔥 **Günlük takip** | Her gün işaretlediğin alışkanlıklar ve zincirin uzunluğu; tıklayınca GitHub tarzı 26 haftalık grafik. |
| 📅 **Takvim** | Ay görünümü; tarihli görevler gününde nokta olarak görünür, günü gelen "Sırada" görevi "Bugün"e geçer. Her hafta / ay / yıl tekrarlanan görevler (kira, doğum günü), resmî tatiller ve özel günler (yılbaşı, bayramlar, kandiller, anneler günü), gün araması. Google ve Apple takvimini bağlayınca derslerin ve etkinliklerin saatleriyle görünür. |
| 🖼️ **Fotoğraf** | Seçtiğin fotoğraflar sırayla geçer (1/5/15/60 dk ya da sabit); kartta hangi kısmın görüneceğini sen seçersin. Kalem düğmesi önizlemeli düzenlemeyi açar: ekle, kaldır, sürükleyerek sırala. |
| 🎮 **Oyun modu** | Tek tıkla şeride iner, ekran kartını oyuna bırakır, arka plan işlerini kısar. |
| 🎨 **Temalar** | Sakin, CarPlay ve Cam (kendi arka plan görselinle, saydamlığı ayarlanır) iskeletleri; 8 renkli tema editörü. |

## Kurulum

1. [Releases](../../releases/latest) sayfasından **`GodblessPanel-win-Setup.exe`** dosyasını indir ve çalıştır.
2. SmartScreen uyarı verirse "Ek bilgi → Yine de çalıştır" de (uygulama imzasızdır).
3. Panel kurulur ve açılır; masaüstüne ve Başlat menüsüne kısayol eklenir.

Windows 10 2004 (19041) veya üstü gerekir; Windows 11 önerilir. Panel kullanıcı klasörüne kurulur. [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) ve WebView2 eksikse Setup bunları indirip kurar; .NET kurulumu bu sırada yönetici izni isteyebilir.

### Güncelleme

Panel açılışta ve 6 saatte bir yeni sürüme bakar, varsa arka planda indirir ve üst çubukta **"Güncelleme hazır"** düğmesini gösterir. Basınca birkaç saniye kapanıp yeni sürümle açılır. Basmazsan güncelleme panelin bir sonraki açılışında kurulur; açık panel kendiliğinden kapanmaz. Kurmadan önce **"Neler geliyor?"** ile değişiklikleri okuyabilirsin; güncellemeden sonra bir kez özet çıkar, eskiler Ayarlar > Sürüm > Yenilikler'dedir. Ayarların, notların ve temaların korunur. Oyun modunda denetim yapılmaz.

Kapatmak ya da elle denetlemek için: Ayarlar → Sürüm.

### Zip sürümünden (v1.0.0) geçiş

Setup'ı çalıştırman yeterli: açık olan eski panel kapanır, ayarların yeni panelde aynen gelir. Sonra eski klasörü ve varsa elle yaptığın kısayolları silebilirsin.

### Kaldırma

Windows Ayarlar → Uygulamalar → godbless → Kaldır. Ayarların ve notların `%APPDATA%\godbless` altında kalır; onları da istemiyorsan bu klasörü sil.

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
- **Fotoğraf kartı:** Ayarlar → Profiller → Modüller → "Fotoğraf", sonra kartta "Fotoğraf ekle…".

## Kullanım

### Üst çubuk

| Düğme | İş |
|---|---|
| Profil adı ▾ | Profiller arasında geçiş (ör. Çalışma, Oyun) |
| 🎮 | Oyun modu aç/kapat |
| ⤡ | Şerit ↔ tam düzen |
| ✎ | Düzenleme modu: modülleri sürükle, S/M/L boyutla, paneli başka ekrana taşı |
| ⚙ | Ayarlar |

### Kart boyutları

Düzenleme modunda her kartın köşesindeki harf boyutunu değiştirir: **S** kısa özet, **M** olağan görünüm, **L** büyük ve ayrıntılı (ör. takvimde hafta / ay / ay + yaklaşan görevler). Şeritte yer dar olduğu için L, kartın tam görünümünü açar.

### Bildirim kartları

- Karta tıklayınca uygulama öne gelir ve kart düşer.
- Sağ tık: sabitle / normal / sessiz, erteleme, "Göreve çevir".
- Kart, uygulamada cevap verince ya da bildirim temizlenince kendiliğinden düşer.

### Görevler, takvim ve günlük takip

- Görev kartındaki takvim simgesiyle tarih ver ya da kartı takvimdeki bir güne sürükle. Takvimde bir güne tıklayınca o günün görevleri açılır, oradan yeni görev de eklenir.
- Tekrarlanan görev: günü seç, `+`, adını yaz, "Her ay" ya da "Her yıl"a bas, Enter. Günü gelince kendiliğinden "Bugün"e düşer; panel o gün kapalıysa sonraki açılışta düşer.
- Takvimdeki arama `18`, `31 temmuz`, `cuma`, `yarın` gibi günleri, görev adlarını ve `anneler günü` gibi özel günleri bulur.
- Resmî tatiller kırmızı, özel günler vurgu renginde yazılır; Ayarlar'dan kapatılabilir. Dini günler Diyanet takvimine göre 2030'a kadar hazırdır.
- Görevler gibi etkinlikler de güne tıklayınca listelenir; bugünün ve yarının etkinlikleri takvimin altında yazar.
- Günlük takipte son 7 gün işaretlenebilir. Bugünü henüz işaretlememek zinciri bozmaz; gün boş geçerse zincir sıfırlanır.

### Google ve Apple takvimini bağlama

Takvim kartındaki **Bağla** (ya da Ayarlar → Takvim) adım adım gösterir:

| | Adres nereden alınır |
|---|---|
| **Google** | Bilgisayarda Google Takvim → Ayarlar → takvimin → *Takvimi entegre et* → **iCal biçimindeki gizli adres** |
| **Apple** | [icloud.com/calendar](https://www.icloud.com/calendar/) → *Takvim Bilgileri* → *Genel Takvim* → **Kopyala**; ya da iPhone'da Takvimler → ⓘ → *Herkese Açık Takvim* → **Bağlantıyı Paylaş** |

- En fazla 8 takvim bağlanır, her birinin rengi ayrıdır (Ayarlar'da renge tıklayınca değişir). Outlook'un yayımladığı `.ics` adresleri de kabul edilir.
- Tek yönlüdür: etkinlikler panelde görünür, panelden eklenen görev takvime yazılmaz. Panel 15 dakikada bir bakar; Google ya da Apple bağlantıyı daha geç güncelleyebilir.
- Google adresi gizlidir, kimseyle paylaşma. Apple'da gizli adres yoktur: bağlantıyı bilen herkes o takvimi görebilir.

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

### Claude notlarını düzenlesin

Ayarlar > Claude bölümünde **Notlarımı ve görevlerimi görsün**'ü aç; panel kendini Claude Code'a tanıtır (`claude mcp add`, yalnızca bu bilgisayarda). Açık Claude oturumlarını yeniden başlat, sonra "notlarımdan stand listesini oku, eksikleri panoya yaz" gibi iste.

- **Üç ayrı izin:** görsün, değiştirebilsin, silebilsin. Üçü de başta kapalıdır.
- **Görevi Claude'a ver:** karttaki **Claude** düğmesine bas, sonra Claude'a "panelden verdiğim işleri yap" de. Panel Claude'u kendiliğinden başlatmaz.
- **Geri al:** Claude'un değiştirdiği notun ve görevin üstünde "Geri al" çıkar (bir gün ya da notu açıp kapatana kadar). Notun **Eski halleri**'nden 30 gün geriye dönebilirsin. Sen bir nota yazarken Claude onu değiştiremez.
- **Claude görmesin:** notu açıp bunu seçersen o not Claude'a hiçbir yoldan verilmez.
- Claude'un okuduğu not, o sohbetin parçası olarak Anthropic'e gider.

### Antigravity kullanım limiti

Antigravity kuruluysa kullanım kartında **Claude / Antigravity** seçimi çıkar. Veri, açık olan Antigravity'nin bu bilgisayardaki kendi servisinden gelir; internete ya da Google hesabına bağlanılmaz. Antigravity kapalıyken son değer ve ne kadar eski olduğu görünür.

### Claude Code kullanım limiti

Claude Code'a giriş yaptıysan modül 5 saatlik ve haftalık limit yüzdesini kendiliğinden gösterir. Claude Code statusLine'ına `godbless.exe usage` eklersen veri anlık gelir. Ayrıntı: [docs/faz-4-kararlar.md](docs/faz-4-kararlar.md).

## Gizlilik

- **Mesaj içerikleri hiçbir zaman diske veya günlüğe yazılmaz.** Ertelemeler yalnızca sohbet adını saklar.
- **Söz kartı ışığı ve ses spektrumu** yalnızca çalan müzik uygulamasının sesini bellekte işler; ses kaydedilmez, gönderilmez.
- **Fotoğraf kartı** seçtiğin görselin küçültülmüş kopyasını saklar; asıl dosyaya dokunmaz, yerini kaydetmez, hiçbir yere göndermez.
- **Dışarıya giden istekler:** şarkı sözleri için parça adı/sanatçı/albüm/süre ([lrclib.net](https://lrclib.net)), hava durumu için şehir adı ve koordinat ([open-meteo.com](https://open-meteo.com); bir güne tıklarsan tarayıcında [meteoblue.com](https://www.meteoblue.com) sayfası açılır), ping için modem ve `1.1.1.1`. Takvim bağlarsan yalnızca o adres (google.com, icloud.com ya da Outlook) okunur; adres diske Windows hesabınla şifrelenerek yazılır, etkinlikler diske yazılmaz. Claude kullanım limiti için Anthropic, güncelleme için bu deponun sürümleri (github.com; kişisel bilgi gönderilmez). Arayüzün güvenlik politikası (CSP) başka hiçbir adrese bağlantıya izin vermez.
- **Claude Code:** `~/.claude/.credentials.json` içinden yalnızca erişim anahtarı okunur, hiçbir yere yazılmaz ve günlüğe geçmez.
- **Claude ve notların:** Ayarlar > Claude kapalıyken bağlantı hiç kurulmaz. Açıkken yalnızca aynı Windows kullanıcısının programları, yalnızca notlara ve görevlere ulaşır. Günlüğe yalnızca "not değişti" türünden satır düşer, içerik yazılmaz.

| Ne | Nerede |
|---|---|
| Ayarlar, profiller, notlar, temalar, kısayollar | `%APPDATA%\godbless\data\` (her dosyanın `.bak` yedeği var) |
| Fotoğraf kartı kopyaları | `%APPDATA%\godbless\data\photos\` |
| Günlük | `%APPDATA%\godbless\logs\godbless.log` (en fazla 3 × 5 MB) |
| WebView2 verisi | `%LOCALAPPDATA%\godbless\WebView2` |
| Program (Setup ile) | `%LOCALAPPDATA%\GodblessPanel` |
| Windows ile başlama | `HKCU\Software\Microsoft\Windows\CurrentVersion\Run\godbless` (yalnızca onayla) |

Kaldırmak için: [Kaldırma](#kaldırma).

## Kaynaktan derleme

Ek gereksinimler: [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) ve Node.js 24.

```powershell
git clone https://github.com/Omercekadam/godbless.git
cd godbless
./build.ps1
```

`build.ps1` sırayla arayüz bağımlılıklarını kurar, lint ve testleri çalıştırır, arayüzü derler, C# testlerini çalıştırır ve `publish\` klasörüne yayın sürümünü çıkarır. Panel açıksa önce kapat. Bu kopya kendiliğinden güncellenmez.

Kurulum dosyasını `./release.ps1` üretir (çıktı: `releases\yayin\`).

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
| `src/Godbless.Mcp` | Claude Code'un başlattığı küçük yardımcı program; istekleri panele iletir |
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
- Claude Code oturum dosyaları, kullanım adresi ve Antigravity'nin yerel servisi belgelenmemiştir; değişirse ilgili modül sessizce boş kalır ya da "alınamıyor" yazar.

## Lisans

[MIT](LICENSE). Bazı teknikler [PhoneBox](https://github.com/ersinkoc/phonebox)'tan (MIT) uyarlandı; ayrıntılar [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md)'de.
