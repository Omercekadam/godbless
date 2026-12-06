# CarPlay ve Cam temaları, özel arka plan (tasarım, 2026-12-06)

## Neden

Kullanıcının arkadaşı paneli gördü ve Apple/CarPlay widget'ları gibi bir görünüm önerdi: o tarz font, daha saydam ve yuvarlak köşeli kartlar. Kullanıcı CarPlay Ultra, Liquid Glass ve Corsair Xeneon Edge örneklerini gördü ve "karışım" yolunu seçti (2026-12-06).

## Hedefler

- İki yeni hazır iskelet:
  - **CarPlay:** opak siyah zemin, çerçevesiz kartlar, büyük ve kalın rakamlar, ince renkli vurgu çubukları.
  - **Cam:** buzlu cam kartlar ve arkada bulanık görünen bir arka plan.
- **Özel arka plan:** görsel Ayarlar → Tema'dan uygulamanın içinden seçilir (Windows dosya seçicisi). Her temada görünür; cam kartlar yalnızca Cam temasında.
- Köşeler belirgin şekilde yuvarlak (kullanıcı: "köşesiz", CarPlay gibi yuvarlak demek).
- Mevcut tema editörü, profil başına tema ve dışa/içe aktarma bu iskeletlerle de çalışır.

## Hedef olmayanlar

- Masaüstünü panelin arkasından göstermek (Acrylic/gerçek saydamlık). Kullanıcı bunu istemedi.
- Hareketli ya da video arka plan; Liquid Glass'ın kırılma ve parıltı efektleri.
- Apple'ın SF Pro fontu (lisansı Apple dışında kullanıma izin vermiyor). Yerine gömülü Inter kullanılır.

## Olmaması gerekenler

- Oyun modunda kare hızını etkileyen sürekli çizim maliyeti (performans birinci öncelik, spec 3.3).
- Okunmayan metin: parlak bir görselde yazıların kaybolması.
- Arayüzün disk yolu görmesi (spec 9).

## Yaklaşımlar

1. **CarPlay iskeleti + Cam iskeleti + uygulama içi arka plan (seçilen).** Cam efekti, arka planın önceden bulanıklaştırılmış bir kopyasıyla taklit edilir. Kartın zemini bu kopyanın aynı konumdaki parçası olur (`background-attachment: fixed`), üstüne yarı saydam bir renk tabakası biner. Çizim başına bulanıklaştırma yapılmaz, maliyet sıfıra yakındır.
2. **CSS `backdrop-filter: blur()`.** Gerçek bulanıklık verir. Ancak WebView2 `--disable-gpu` ile çalıştığı için her yeniden çizimde (saniyede bir saat ve sistem değerleri) işlemcide yeniden bulanıklaştırır. Performans kuralına aykırı olduğu için elendi.
3. **Windows Acrylic ile masaüstü saydamlığı.** Kullanıcı istemedi; açık renkli duvar kağıdında okunurluk riski de var. Elendi.

## Tasarım

### İskeletler (`ui/src/lib/theme/skeletons.ts`, `SkeletonId`'ye `carplay`, `cam`)

- **Ortak:**
  - Font Inter: metin 500, rakam ve saat 700 (`@fontsource/inter/700.css` eklenir).
  - `--radius: 22px`, `--border-width: 0`, `--clock-size: 52px`, etiketler küçük ve soluk.
- **CarPlay renkleri:**

  | Rol | Değer |
  |---|---|
  | bg | `#000000` |
  | card | `#1C1C1E` |
  | text | `#FFFFFF` |
  | muted | `#8E8E93` |
  | important | `#FF453A` |
  | warn | `#FFD60A` |
  | ok | `#30D158` |
  | accent | `#0A84FF` |

- **Cam renkleri:**
  - bg `#0B0D12` (arka plan yoksa görünür).
  - card `#FFFFFF`. Cam katmanı bu rengin %10'u kadar karıştırılır; kontrol koyu karartmaya göre yapılır.
  - text `#FFFFFF`, muted `#C7CBD1`, accent `#64D2FF`.
  - Kartın üst kenarında 1 px'lik ince bir parlama çizgisi bulunur.
- Kart içi düzen değişmez. Yalnızca boşluklar biraz artar (kartlar arası 10 px) ve sayılar büyür. Modül bileşenleri mevcut CSS değişkenlerini kullandığı için ek bileşen değişikliği gerekmez.

### Özel arka plan

- **Komutlar:**
  - `theme.pickBackground`: argümansız. Çekirdek Windows dosya seçicisini açar (jpg, jpeg, png, bmp; en fazla 30 MB).
  - `theme.clearBackground`: argümansız.
- **Çekirdeğin işi (seçimden sonra):**
  - Görseli en uzun kenarı en fazla 2560 px olacak şekilde küçültür ve `data\background.jpg` olarak kaydeder (kalite 85).
  - Ayrıca 1/8 boyutunda, kutu bulanıklığı uygulanmış `data\background-blur.jpg` üretir.
  - Orijinal dosyanın yolu saklanmaz.
- **Olay:** `theme.background` `{ image, blurred }` (data URL; mevcut CSP `img-src data:` izin veriyor) ya da `null`. Açılışta ve değişince gönderilir.
- **Ayarlar** (`settings`): `backgroundDim` 0–70 (karartma, varsayılan 35) ve `backgroundOn` (görsel silinmeden gizlenebilir).
- **Arayüz:**
  - Panelin en altında sabit bir katman: `cover` ile yerleşir, üstünde karartma tabakası var.
  - Cam temasında kartlar: `background: <bulanık görsel> fixed cover` ve üstüne `color-mix(card %10)`.
  - Diğer temalarda kartlar opak kalır, arka plan yalnızca boşluklarda görünür.
- **Şerit:** aynı katman kullanılır. Görsel sabit olduğu için ek çizim maliyeti yoktur.

### Kısayollar CarPlay görünümünde

- CarPlay ve Cam temalarında kısayol düğmeleri, kullanıcının gönderdiği CarPlay ana ekranı gibi görünür: yuvarlak kare simge ve altında ad.
- Başlat menüsü uygulamalarında simge, mevcut `AppIconService` ile alınır. Bunun için izin listesine kayıtlı `startApp` kimlikleri eklenir.
- Diğer kısayol türlerinde mevcut sembol simgeleri büyütülüp renkli bir kare içinde gösterilir.
- **Özel simge (kullanıcı isteği, 2026-12-06):** her kısayola PNG ya da JPG simge atanabilir. Ayarlar → Kısayol paneli'nde her satırda "Simge…" ve "Simgeyi kaldır" bulunur. Grup kısayollarında da çalışır.
  - Komutlar `shortcuts.pickIcon {id}` ve `shortcuts.clearIcon {id}` yalnızca kimlik alır. Dosyayı çekirdek, Windows dosya seçicisiyle seçtirir (en fazla 5 MB).
  - Çekirdek görseli 128×128 PNG'ye küçültür (oran korunur, saydamlık korunur) ve `data\shortcut-icons\<id>.png` olarak kaydeder. Orijinal dosyanın yolu saklanmaz. Kısayol silinince simgesi de silinir.
  - `ShortcutView` yeni bir `icon` alanı alır (data URL ya da null).
  - Simge önceliği: özel simge, sonra uygulama logosu, sonra sembol.
  - Özel simge her temada görünür. Sakin, Kokpit ve Sıcak temalarında küçük boyutta gösterilir.

### Performans ve okunurluk

- **Bellek:** çözülmüş 2560×1440 görsel yaklaşık 15 MB ekler. Oyun modunda ölçülür. Bütçeyi aşarsa oyun modunda yalnızca bulanık küçük kopya gösterilir.
- **Okunurluk:** metne çok hafif bir gölge (0 1px 2px, %40 siyah) eklenir. Kontrast uyarısı cam kartlarda karartılmış ortalama renge göre hesaplanır. Görsel seçilince çekirdek bulanık kopyanın ortalama parlaklığını da gönderir; arayüz bunu kullanır.

## Test

- **İskeletler:** değer testleri, kontrast eşikleri, ayar temizleme (yeni `skeleton` ve `backgroundDim` alanları).
- **Çekirdek:**
  - Küçültme ve bulanık kopya üretimi (boyut ve biçim).
  - Simge küçültme (128 px, saydamlık korunur) ve kısayol silinince simge dosyasının silinmesi.
  - Desteklenmeyen ya da bozuk dosyanın reddedilmesi.
  - Komutların argümansız olduğu.
- **Canlı (yalıtılmış):** iki temayla ekran görüntüsü, oyun modunda CPU ve bellek ölçümü.

## Kurucuya kalanlar

Kesin boşluk ve punto değerleri, parlama çizgisinin tonu, kısayol simge karesinin renkleri.
