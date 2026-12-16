# godbless v1.1: kurulum, otomatik güncelleme, cam saydamlığı, 5 günlük hava (tasarım)

Tarih: 2026-12-16. Durum: kullanıcı onayı bekliyor.

## Amaç ve neden

Paneli artık yalnızca Ömer değil, bir arkadaşı da kullanıyor. Bugün her sürüm elle zip taşımak demek. v1.1 kurulumu tek dosyaya indirir ve sonraki sürümleri ayarları bozmadan kendiliğinden ulaştırır. Bu yüzden ilk sırada.

Arkadaşına az bildirim geldiği için kartlar çoğunlukla boş duruyor; arkasındaki görseli görmek istiyor. Hava durumu için de önümüzdeki günleri ve rüzgârı istediler.

## Sürüm planı

| Sürüm | İçerik |
|---|---|
| **v1.1 (bu belge)** | Kurulum + güncelleme, cam saydamlığı, 5 günlük hava + rüzgâr, söz ışığı düzeltmesi |
| v1.2 | Günlük takip (zincir + grafik), takvim + tarihli görevler |
| v1.3 | Ses spektrumu, fotoğraf kartı |
| v1.4 | Sudoku, yılan |

v1.2 ve sonrası ayrı tasarım belgeleriyle ele alınır.

## Hedefler

1. `Setup.exe` çalıştırılınca panel kurulur ve açılır. Eksik .NET 10 Desktop Runtime ve WebView2 kurulum sırasında tamamlanır.
2. v1.0.0 zip'ini kullanan biri kurulumdan sonra aynı notları, görevleri, profilleri, temayı ve ayarları görür.
3. Yeni sürüm arka planda iner, panelde "Güncelleme hazır" çıkar, tek tıkla kurulur.
4. Cam temasında kartların saydamlığı sürgüyle ayarlanır.
5. Saat kartında sonraki 5 gün ve rüzgâr görünür.

## Hedef olmayanlar

- Panelin arkasındaki canlı masaüstünü göstermek (kullanıcı: "gerek yok").
- Cam dışındaki temalarda saydamlık.
- İmza sertifikası. İlk kurulumda SmartScreen uyarısı çıkabilir; README'de anlatılır.
- Eski sürüme dönme, deneme kanalı, sürüm notlarını panelde göstermek.

## Kaçınılacaklar (çalışsa bile başarısızlık sayılır)

- Güncellemenin, kullanıcı basmadan çalışan paneli kapatması.
- Güncelleme sırasında kaydedilmemiş not ya da ayarın kaybolması.
- Kaldırma işleminin notları ve ayarları silmesi.
- Saydamlık yüzünden kart yazılarının okunmaması.
- v1.0.0'dan geçen birinin panelinin, sürgüye dokunmadan farklı görünmesi.

## Kısıtlar

- Kurulum yönetici izni istemeden, kullanıcı başına yapılır. .NET kurulumunun kendisi Windows'ta bir kez izin isteyebilir (denenmedi).
- Köprü kuralı: hiçbir komut serbest yol, adres ya da sürüm numarası almaz.
- Güncelleme yalnızca bu deponun GitHub sürümlerinden gelir. GitHub'a hesap, ayar ya da kullanım bilgisi gönderilmez.
- Kod tanımlayıcıları İngilizce, yorumlar ASCII Türkçe, arayüz metni Türkçe.
- Performans ölçütü işlemci; ~%2 düzeyindeki farklar kabul.

## Değerlendirilen yollar

**Kurulum ve güncelleme** (kullanıcı 1'i seçti, 2026-12-16)

1. **Seçilen: Velopack** (MIT, NuGet 1.2.161). Tek `Setup.exe`, kullanıcı başına kurulum, GitHub Releases'tan fark paketleriyle güncelleme, eksik bileşenleri kurma. Bedeli projeye bir NuGet bağımlılığı.
2. Inno Setup. Kurulum ekranı daha esnek, ama güncelleme sistemini bizim yazmamız gerekir.
3. MSIX / Microsoft Store. Güncellemeyi Windows yapar, ama sertifika ya da mağaza onayı ister.

**Cam saydamlığı**

1. **Seçilen: görselin istenen bulanıklıkta kopyasını bir kez üretmek.** Kart bugünkü gibi kendi arkasına denk gelen görsel parçasını çizer; sürgü yalnızca kopyanın bulanıklığını ve üstündeki örtüyü değiştirir. Ek çizim yükü yok, oyun modunda da aynı görünür, söz ışığına dokunmaz.
2. `backdrop-filter`. En kolayı, ama ekran kartı kapalıyken her çizimde işlemcide yeniden hesaplanır.
3. Bulanık katmanı yarı saydam yapmak. Net ve bulanık görsel üst üste binip çift görüntü verir.

## Tasarım

### 1. Paket ve klasörler

- Paket kimliği **`GodblessPanel`**, görünen ad `godbless`. Kimlik bilerek `godbless` değil: Velopack `%LocalAppData%\{kimlik}` klasörüne kurar ve kaldırırken bu klasörü siler. `%LocalAppData%\godbless` ise bugün WebView2 verisinin yeri.

| Klasör | İçerik | Güncellemede | Kaldırmada |
|---|---|---|---|
| `%LocalAppData%\GodblessPanel` | Program | Değişir | Silinir |
| `%AppData%\godbless` | Ayarlar, notlar, görevler, kayıtlar | Dokunulmaz | **Kalır** |
| `%LocalAppData%\godbless\WebView2` | Tarayıcı önbelleği | Dokunulmaz | Silinir |

- Gereken bileşenler: `net10.0-x64-desktop` ve `webview2`.
- Kısayollar: Başlat menüsü ve masaüstü.
- Sürüm numarası tek yerde durur: `Godbless.csproj` içindeki `<Version>` (1.1.0).

### 2. Açılış sırası (`Program.cs`)

Sıra önemli:

1. `notify` ve `usage` alt komutları bugünkü gibi en başta çalışıp çıkar. Güncelleme koduna hiç uğramaz (Claude durum satırı gecikmesin).
2. `VelopackApp.Build()…Run()`: kurulum ve kaldırma çağrılarını karşılar. **Açılışta otomatik uygulama kapalıdır.** Açık kalsaydı, panel çalışırken kısayola ikinci kez basmak bekleyen güncellemeyi uygulayıp açık paneli kaydetmeden kapatabilirdi.
3. Tek kopya kilidi alınır.
4. Kilit alındıktan sonra inmiş ve bekleyen güncelleme varsa uygulanır ve panel yeni sürümle açılır. Düğmeye hiç basmayan biri de böylece bir sonraki açılışta güncellenir.

**Kurulumdan sonraki ilk açılışta** kilidi başka bir `godbless.exe` (zip'ten açılmış eski kopya) tutuyorsa, onun penceresine düzgün kapanma isteği gönderilir ve en fazla 5 sn beklenir. v1.0.0 bu isteği kayıtlarını yazarak karşılıyor. Kapanmazsa yeni kopya "Açık olan eski godbless'i kapatıp yeniden deneyin" iletisiyle çıkar.

**Windows ile başlama:** kurulu kopya açılışta, kayıt varsa ve başka bir godbless yolunu gösteriyorsa onu kendi yoluyla değiştirir. Kayıt yoksa eklemez. Bunu yalnızca kurulu kopya yapar; geliştirme derlemesi dokunmaz.

**Kaldırma:** Windows ile başlama kaydı ve WebView2 önbelleği silinir. Ayarlar ve notlar kalır; tamamen silmek isteyen için klasör README'de yazar.

### 3. Güncelleme hizmeti (`src/Godbless/Update/UpdateService.cs`)

- **Ne zaman bakar:** açılıştan 30 sn sonra, sonra 6 saatte bir ve "Şimdi denetle" düğmesiyle. Zamanlama kuralı `Godbless.Core` içinde saf bir sınıftır ve test edilir.
- **Oyun modunda** denetim ve indirme yapılmaz; moddan çıkınca zamanı geçmiş denetim yapılır.
- **İndirme** kendiliğindendir. "Otomatik güncelle" kapalıysa yalnızca elle denetlenince bakılır ve iner.
- **Uygulama:** kullanıcı düğmeye basınca bugünkü çıkış el sıkışması işler (arayüz bekleyen kayıtları yazar, en fazla 1,5 sn), panel kapanır, güncelleme kurulur, panel açılır.
- **Hata:** internet yoksa ya da GitHub cevap vermezse panelde uyarı çıkmaz, bir sonraki zamanda denenir. Kayda hata türü bir kez yazılır. Elle denetlemede "Denetlenemedi" görünür.
- **Kurulu olmayan kopya** (geliştirme, zip): denetim yapılmaz. Ayarlarda "Bu kopya kurulumla yüklenmemiş, kendiliğinden güncellenmez" yazar.

**Köprü**

- Olay: `update.state { status, current, next? }`. `status`: `idle`, `checking`, `downloading`, `ready`, `failed`, `unsupported`.
- Komutlar: `update.check {}`, `update.apply {}`, `update.setAuto { on }`. `update.apply` yalnızca `ready` durumunda iş yapar.

**Arayüz**

```
üst çubuk:   … [Güncelleme hazır]  Çalışma ▾  🎮  ⛶  ⚙

Ayarlar > Sürüm
  godbless 1.1.0                    Güncel
  [Şimdi denetle]      ☑ Otomatik güncelle
```

Düğme yalnızca `ready` iken görünür; üstüne gelince sürümü yazar ("1.2.0 kurulacak, panel birkaç saniye kapanır"). Oyun modunda gizlenir.

### 4. Yayın betiği (`release.ps1`)

- `build.ps1` adımları → `vpk pack` (önceki sürüm indirilir, fark paketi çıkar) → `-Publish` verilirse GitHub'a yükleme. `-Publish` olmadan yalnızca yerel klasöre yazar.
- `vpk` sürümü depoda sabitlenir (yerel dotnet aracı). GitHub anahtarı o an `gh`'den alınır, dosyaya ya da ekrana yazılmaz.
- GitHub sürümünde yalnızca kurulum dosyası ve güncelleme paketleri olur; zip yayınlanmaz. README'nin kurulum bölümü `Setup.exe`'ye göre yeniden yazılır, "dışarıya giden istekler" listesine GitHub eklenir.

### 5. Cam saydamlığı (arayüz)

- **Yer:** Ayarlar > Tema, arka plan düzenleyicisinde Karartma'nın altında "Cam saydamlığı" (%0–100, 5'er). Yalnızca tema Cam ve görsel varken görünür. Ayar adı `glassClarity`, varsayılan 0.
- **%0 bugünkü görünümün aynısıdır.** %100'de kart neredeyse yalnızca ince kenarı ve yazısıyla görünür.
- Sürgü üç şeyi birlikte değiştirir:
  - görsel kopyasının bulanıklığı (bugünkü düzeyden sıfıra),
  - kartın üstündeki beyaz örtü (%10'dan %4'e),
  - yazı gölgesi (saydamlaştıkça belirginleşir).
- **Üretim:** `lib/theme/glass.ts`, arka plan görselinden canvas'ta istenen bulanıklıkta kopya üretip `--bg-blur` değişkenine verir. Sürgü durduktan 150 ms sonra bir kez çalışır. %0'da çekirdeğin bugünkü kopyası, %100'de görselin kendisi kullanılır, canvas çalışmaz. Üretim başarısız olursa çekirdeğin kopyası kalır.
- Menüler, not penceresi ve ayarlar opak kalır.
- **Kenar kırılması (deneme):** kartın en dış ~6 px'inde aynı görsel çok az büyütülmüş çizilir, cam kenarı gibi durur. Sabit çizimdir, animasyon yoktur. Ekran görüntüsüyle kullanıcıya gösterilir; beğenilmezse çıkarılır, sürümü bekletmez.

### 6. Hava durumu (arayüz)

```
 14:32                         ⛅ 12°
 Çarşamba, 16 Aralık    Hissedilen 9° · 14° / 7°
                        Yağmur 18:00'de %60
 ─────────────────────────────────────────
  Per      Cum      Cmt      Paz      Pzt
  🌧️       ☁️       ⛅       ☀️       ☀️
 11°/6°   12°/7°   14°/8°   15°/9°   16°/9°
```

- **Tam düzen:** 5 gün satırı hep görünür. **Şerit:** yer dar olduğu için hava kısmına tıklayınca açılır.
- **Ayrıntı:** hava kısmına tıklayınca rüzgâr (km/sa ve yön: "23 km/sa kuzeydoğu"), nem ve her günün altında yağmur olasılığı ile en yüksek rüzgâr açılır; yeniden tıklayınca kapanır. Şeritte 5 gün satırı ve ayrıntı birlikte açılır. Durum saklanmaz.
- **Kuvvetli rüzgâr:** o anki rüzgâr 40 km/sa ve üstündeyse ayrıntı kapalıyken de bir satırla yazar.
- **Veri:** aynı Open-Meteo isteğine alan eklenir (`wind_speed_10m`, `wind_direction_10m`, `relative_humidity_2m`; günlük `weather_code`, `precipitation_probability_max`, `wind_speed_10m_max`; `forecast_days=6`). Yeni adres ya da ek istek yok. Alanlar 2026-12-16'da gerçek istekle doğrulandı.
- Bir alan boş gelirse yalnızca o bilgi gizlenir, kart bozulmaz.

### 7. Söz ışığı düzeltmesi

Kod hazır ve commit'li (0c2f6df): kısık seste vuruşlar bulunur; 8 sn ses gelmezse süreç yeniden aranır ve kayda yazılır. Arkadaşın bilgisayarında denenmedi. v1.1 kurulunca denenir; düzelmezse kayıttaki satıra göre ayrıca ele alınır, v1.1'i bekletmez.

## Kabul

1. **Temiz kurulum:** Setup yönetici sormadan kurar, panel açılır, iki kısayol da çalışır.
2. **Geçiş:** v1.0.0 zip'i açık ve veriliyken Setup çalıştırılır. Eski kopya kapanır, notlar, görevler, profiller ve tema aynen gelir, Windows ile başlama kaydı yeni yolu gösterir.
3. **Güncelleme:** kurulu deneme sürümü, daha yeni deneme sürümünü bulur ve indirir. Not düzenlenirken düğmeye basılır; panel yeni sürümle açılır ve not durur.
4. **İkinci açılış:** güncelleme beklerken kısayola tekrar basmak açık paneli kapatmaz.
5. **Kaldırma:** program ve başlangıç kaydı gider, `%AppData%\godbless` kalır. Yeniden kurunca her şey yerinde.
6. **Cam:** v1.0.0 ayarlarıyla görünüm değişmez. Açık renkli ve karmaşık bir görselde %100'de yazılar okunur (ekran görüntüsüyle bakılır).
7. **Hava:** iki düzende de 5 gün ve ayrıntı doğru görünür; eksik alanlı cevapta kart bozulmaz.
8. Tüm arayüz ve C# testleri geçer.

Kurulum denemeleri bu bilgisayarda, `%AppData%\godbless` yedeklendikten sonra yapılır. Güncelleme denemesi GitHub'a hiçbir şey yüklemeden, yerel klasörden güncellenen özel bir deneme derlemesiyle yapılır. Bu seçenek yayınlanan derlemede bulunmaz. Setup ve panel bu denemelerde Claude oturumundan değil, Gezgin'den açılır: Claude paketli bir uygulama olduğu için onun başlattığı süreçler `%AppData%` yı ayrı bir kopyada görür ve sonuç yanıltıcı olur.

## Uygulayıcıya kalanlar

- Canvas kopyasının çözünürlüğü ve JPEG kalitesi (az bulanıklıkta yeterince keskin, çok bulanıklıkta küçük).
- Yazı gölgesinin saydamlığa göre tam değerleri.
- 5 gün satırının dar kartta nasıl sığacağı (gerekirse 4 güne düşer).

## Benim verdiğim kararlar (kullanıcı düzeltebilir)

- Kaldırınca notlar ve ayarlar silinmez.
- Düğmeye hiç basılmazsa güncelleme bir sonraki açılışta kurulur.
- Güncelleme 6 saatte bir denetlenir, oyun modunda hiç denetlenmez.
- "Otomatik güncelle" varsayılan açık.
- Artık zip yayınlanmaz, yalnızca `Setup.exe`.
- Cam saydamlığı %0'dan başlar; kimsenin paneli kendiliğinden değişmez.
