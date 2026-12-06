# godbless — Müziğe atan söz halesi ve moda göre ekran kartı (tasarım)

Tarih: 2026-12-06. Durum: kullanıcı onayı bekliyor.

## Amaç ve neden

Kullanıcı, bir Instagram videosunda gördüğü "müzikle nabız gibi atan, albüm kapağı renginde kenar ışığı" etkisini panelde istiyor. Denenen dört tasarımdan **A · Kart halesi**'ni seçti: söz kartının çevresinde kapak renklerinde ince bir çerçeve ve dışında yumuşak bir hale ([deneme sayfası](https://claude.ai/artifact/Ka85YMRrgqsW3jRd8Zk3T9), `Main.dc.html`). Hale **müziğin gerçek vuruşuna** tepki vermeli ("ritmi dinlesin").

Kullanıcı ayrıca ekran kartının çalışma modunda açılmasını istedi: işlemci asıl çalışırken lazım, grafik yükünü ekran kartı alsın. Oyun modunda ekran kartı bugünkü gibi kapalı kalacak.

## Hedefler

1. Söz kartının çevresinde A tasarımındaki hale: kapağın iki baskın renginden ince çerçeve ve dışında bulanık bir parıltı.
2. Hale, çalan müzik uygulamasının (Spotify vb.) sesindeki vuruşlarla atar.
3. **Sakin/nakarat farkı:** halenin taban parlaklığı şarkının o anki genel şiddetini izler (sakin bölümde kısık, nakaratta güçlü). Vuruşlar bunun üstüne biner.
4. Çalışma modunda WebView2 ekran kartıyla, oyun modunda ekran kartısız (`--disable-gpu`) çalışır. Mod değişince panel kendini yeniden yükler (~1 sn boş görünür; kullanıcı onayladı).

## Hedef olmayanlar

- Sözlerin Apple tarzı (kelime kelime dolan) gösterimi. Belki ileride ayrı bir tema olur.
- Panelin bütün kenarında ışık (B) ve diğer denemeler.
- Hava durumu: ayrı ve küçük bir iş olarak bunun ardından ele alınacak.
- Ses kaydı, ses dosyası, sesin herhangi bir yere gönderilmesi.

## Kaçınılacaklar (çalışsa bile başarısızlık sayılır)

- Discord konuşması ya da oyun sesinin haleyi attırması.
- Halenin her karede yeniden çizilmesi: vuruşlar arasında sürekli animasyon olmamalı.
- Oyun modunda panelin ekran kartını kullanması.
- Mod değişiminde kaydedilmemiş ayarların, notların ya da kartların kaybolması.
- Sesin ya da ses verisinin diske, günlüğe ya da ağa gitmesi.

## Kısıtlar

- Performans: ölçüt işlemci; bellek esnek (250 MB sorun değil). ~%2 düzeyindeki küçük farklar kabul (kullanıcı, 2026-12-06).
- Ses: Core Audio COM arabirimleri NuGet'siz, `src/Godbless/Audio/AudioInterop.cs` tarzında yazılır.
- Kod tanımlayıcıları İngilizce, yorumlar ASCII Türkçe, arayüz metni Türkçe. `{@html}` yok.
- Köprü kuralı: hiçbir komut serbest yol ya da süreç kimliği almaz. Hangi uygulamanın dinleneceğine çekirdek, medya oturumundan kendisi karar verir.
- Testlerde medya oynatılmaz ve sistem ses ayarlarına dokunulmaz.

## Değerlendirilen yollar

**Vuruşun kaynağı**

1. **Seçilen — yalnızca müzik uygulamasının sesini dinlemek.** Windows 11'in süreç bazlı ses yakalaması (process loopback) ile çalan medya uygulamasının süreç ağacı dinlenir. Bas enerjisindeki ani yükselişler vuruş sayılır ve arayüze vuruş başına tek mesaj gider (saniyede 2–3). Oyun ve Discord sesi karışmaz, yük düşük.
2. Bilgisayarın bütün sesini dinlemek (normal loopback). Daha basit, ama oyun ve konuşma sesleri de haleyi attırır. Kullanıcı oyun oynarken müzik dinlediği için elendi.
3. Ses seviyesini sürekli (saniyede ~30 kez) göndermek. Daha akışkan, ama sürekli çizim ve köprü trafiği getiriyor. Yalnızca hafif hâli alındı: "sakin/nakarat" taban seviyesi saniyede 4 kez gönderilir.
- Elendi: Spotify'ın tempo ve analiz verisi. Spotify bu uç noktaları 2024'te yeni uygulamalara kapattı ve hesap girişi gerekiyordu.

**Ekran kartı**

1. **Seçilen — moda göre.** Çalışma modunda açık, oyun modunda kapalı. WebView2 tarayıcı argümanları yalnızca ortam kurulurken verilebildiği için her mod değişiminde tarayıcı yeniden kurulur ve arayüz yeniden yüklenir. Kullanıcı bu bir saniyelik kırpışmayı kabul etti.
2. Hep açık. Kırpışma yok, ama oyun sırasında panel de ekran kartını kullanır. Elendi.

## Tasarım

### 1. Moda göre ekran kartı (çekirdek, `ShellForm`)

- Ortam argümanı moda göre seçilir: oyun modunda `--disable-gpu`, normal modda yok. Başlangıçta, kalıcı olarak saklanan son uygulanan mod kullanılır (aşağıya bakın).
- Mod değişimi (`ApplyPerfIfChanged` içinde, mod gerçekten değişince):
  1. Arayüzden bekleyen kayıtları boşaltması istenir. Çıkıştaki `app.exiting` → `app.exitReady` el sıkışması yeniden kullanılır, 1,5 sn sınırla. Yanlışlıkla çıkış yapılmaması için el sıkışmasının "bitince" eylemi parametre olur: çıkış ya da yeniden kurulum.
  2. WebView denetimi kaldırılır ve atılır. Eski ortamın `BrowserProcessExited` olayı beklenir (en fazla ~5 sn). Aynı veri klasöründe farklı argümanlı ikinci bir ortam, eski tarayıcı süreci yaşarken kurulamaz.
  3. Yeni argümanla ortam kurulur ve `InitializeAsync` yolu izlenir. Bu yol bugün çökme sonrası yeniden kurulumda kullanılıyor (`OnProcessFailed` → `Recreate`).
  4. Arayüz açılınca `ui.ready` gelir ve mevcut `UiReady` abonelikleri durumu yeniden gönderir.
- Yeniden kurulum, çökme sayacını (`ProcessFailurePolicy`) artırmamalı; bu kasıtlı bir yeniden kurulum.
- Geçiş sürerken gelen ikinci bir mod değişimi kuyruğa alınır. Bitince yalnızca son istenen mod uygulanır.
- Son uygulanan mod `data` klasöründe küçük bir dosyada (`perf-mode.txt`: `normal` | `game`) tutulur. Panel oyun profilinde açılırsa açılışta gereksiz bir yeniden kurulum yaşanmaz.
- `WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS` ortam değişkeni (geliştirme) yine her şeyi ezer; README'de belirtilir.
- Oyun modunda uygulanan öncelik ve EcoQoS ayarları (`PerfModeApplier`) yeni tarayıcı süreçlerine de uygulanır. `ProcessInfosChanged` aboneliği yeni ortama da bağlanmalı.

### 2. Vuruş için ses yakalama (çekirdek, yeni `src/Godbless/Audio/BeatCapture.cs`)

- **Ne zaman çalışır:** arayüz `beat.subscribe {on:true}` gönderdiyse, ki bunun koşulu söz modülü görünür ve "Söz kartında ışık" ayarı açık olmasıdır, ve hedef medya oturumu `playing` durumundaysa. Aksi hâlde yakalama tamamen kapalıdır: COM nesneleri bırakılır, iş parçacığı uyur.
- **Hedef süreç:** sözlerin hedeflediği medya oturumu, yani `LyricsService` ile aynı seçim (çalan oturum; ikisi de çalıyorsa şu anki oturum). AUMID'den süreç kimliği bulunur:
  - Win32 uygulamaları (`Spotify.exe` gibi): exe adı → o addaki süreçlerden, ebeveyni aynı exe olmayan kök süreç. Spotify sesi alt süreçte çaldığı için süreç ağacı dahil edilir.
  - Paketli uygulamalar (`...!App`): paket aile adından çalışan süreç (`GetApplicationUserModelId` ile doğrulanır).
  - Bulunamazsa yakalama yapılmaz ve hale "sabit nefes" düzenine düşer (aşağıya bakın). Bütün sisteme düşülmez (kaçınılacaklar).
- **API:** `ActivateAudioInterfaceAsync(VIRTUAL_AUDIO_DEVICE_PROCESS_LOOPBACK, IID_IAudioClient, AUDIOCLIENT_ACTIVATION_PARAMS{ ProcessLoopback, { pid, INCLUDE_TARGET_PROCESS_TREE } })`, ardından `IAudioClient.Initialize(shared, LOOPBACK | EVENTCALLBACK, 48 kHz float32 stereo)` ve `IAudioCaptureClient`. Bu istemcide `GetMixFormat` desteklenmez; biçim açıkça verilir (Microsoft "ApplicationLoopback" örneği).
- **İş parçacığı:** tek arka plan iş parçacığı, olay beklemeli; yoklama yok. Örnekler mono'ya indirilir ve doğrudan dedektöre verilir. Tampon tutulmaz, diske yazılmaz.
- **Dayanıklılık:** hedef süreç kapanır ya da değişirse yakalama durdurulup yeniden kurulur, en fazla 5 sn'de bir. Etkinleştirme başarısız olursa günlüğe bir kez (kısıtlı) uyarı düşer ve sabit nefese geçilir. Günlüğe süreç adı ya da şarkı adı yazılmaz; yalnızca hata türü yazılır.

### 3. Vuruş ve seviye bulma (çekirdek, saf ve test edilebilir: `src/Godbless.Core/Media/BeatDetector.cs`)

- **Girdi:** mono float örnekler ve örnekleme hızı. Çıktı: vuruş olayları (güç 0–1) ve seviye (0–1).
- **Vuruş:**
  - Tek kutuplu alçak geçiren süzgeç (~150 Hz) bas bandını ayırır. 1024 örneklik pencerelerde (~21 ms) bas enerjisi hesaplanır.
  - Bir pencere vuruş sayılır, eğer: enerji son ~1,3 sn'nin ortalamasının 1,4 katından büyük, mutlak bir eşiğin (sessizlik) üstünde ve son vuruştan bu yana en az 250 ms geçmiş.
  - Güç, ortalamaya oranın 1,4–3 aralığına doğrusal olarak eşlenmesidir.
- **Seviye (sakin/nakarat):** tüm bandın ~3 sn'lik kayan ortalama karekök değeri, son ~30 sn'nin en yükseğine bölünür. Saniyede 4 kez yayımlanır ve yalnızca 0,05'ten büyük değişimlerde gönderilir.
- **Testler:** sentetik sinyallerle yapılır.
  - 120 BPM bas darbeleri vuruşları ±1 pencere doğrulukla bulmalı.
  - Sessizlik hiç vuruş üretmemeli.
  - Sabit ton vuruş üretmemeli.
  - Sessizden yükseğe geçişte seviye artmalı.
  - 250 ms içinde ikinci bir vuruş çıkmamalı.

### 4. Köprü

- Komut: `beat.subscribe { on: boolean }`.
- Olaylar:
  - `media.beat { strength: number }`: vuruş başına bir tane.
  - `media.level { level: number }`: en fazla saniyede 4.
  - `media.beatSource { status: 'listening' | 'unavailable' | 'off' }`: arayüz sabit nefese geçmek için kullanır.
- Olaylarda süreç, uygulama ya da şarkı adı yok.

### 5. Arayüz: hale (`LyricsModule.svelte`)

- **Yapı:** A tasarımı. Kartın etrafında bir kap; içinde iki katman (ince çerçeve ve bulanık parıltı) ve kartın kendisi en üstte. Kartın zemini halenin üstünde kalır, böylece çerçeve yalnızca 2 px kenarda görünür.
- **Renkler:** kapaktan (`state.arts`, 128 px) şarkı başına bir kez iki baskın renk çıkarılır (`lib/media/colors.ts`, saf fonksiyon):
  - 32×32 örneklem, renk tonuna göre kovalar.
  - Çok koyu, çok açık ya da gri pikseller atlanır.
  - En kalabalık iki ayrık ton seçilir, doygunluk ve parlaklık için alt sınır uygulanır.
  - Kapak yoksa ya da renk çıkmazsa tema vurgu rengi kullanılır.
  - Şarkı değişince renkler ~0,8 sn'de yumuşakça geçer.
- **Vuruşta:** parıltı katmanında `element.animate` ile kısa bir atış: parlaklık zirveye çıkar, ölçek 1,03 olur, ~0,4 sn'de taban değerine söner. Zirve, vuruşun gücüne bağlıdır. Atışlar arasında animasyon yoktur.
- **Taban parlaklığı:** `media.level` değerinden (sakin ~0,25, nakarat ~0,6), 0,5 sn'lik geçişle.
- **Sabit nefes:** dinleme kullanılamıyorsa (`unavailable`), müzik duraklatılmışsa ya da kullanıcı hareketi azaltmayı seçmişse hale sabit ve kısık durur. `unavailable` durumunda müzik çalarken 2,5 sn'lik yavaş bir nefes atar. `prefers-reduced-motion` açıksa nefes de kapanır.
- **Çizim yükü:** parıltı katmanı kendi katmanında (`will-change: transform, opacity`) bir kez çizilir. Atışlar yalnızca `opacity` ve `transform` değiştirir, böylece bulanıklık yeniden hesaplanmaz. A denemesindeki sürekli renk akışı animasyonu alınmaz (vuruşlar arası sürekli çizim olurdu).
- **Şerit ve tam düzen:** hale her iki düzende ve her boyutta çalışır. Tek satırlık şeritte ince çerçeve ve dar parıltı (~10 px), tam düzende ~16 px.
- **Ayar:** Ayarlar'da "Söz kartında ışık" (varsayılan açık), bütün temalarda geçerli. Kapalıyken hale de dinleme de yoktur.
- **Nereye takılır:** paneldeki "kart", modülün yuvasıdır (`Panel.svelte` `.slot`, tema zemini ve köşe yuvarlaklığı orada). Hale bu yuvanın çevresine çizilir: yuvanın içine değil. Sütun ya da şerit kapları parıltıyı kesmemeli (gerekirse kabın taşmasına izin verilir ya da halenin yayılması komşu modüller arasındaki boşluğa sığacak kadar tutulur). Parıltı komşu kartların yazısını okunmaz yapmamalı.
- **Söz bulunamazsa:** müzik çaldığı sürece hale yine atar (kart "bulunamadı" yazsa da).

### 6. Kabul ve ölçüm

- Çalışma modunda, şarkı çalarken, hale açık: panelin işlemci kullanımı bugünkü ölçümden (söz modülü görünürken ~%2,0) yüksek olmamalı. Ekran kartı açık olduğu için düşmesi beklenir.
- Oyun modunda (ekran kartı kapalı), şerit düzende, hale açık: haleye göre fark en fazla ~%1.
- Mod değişiminde kaydedilmemiş bir not ve bir ayar kaybolmamalı. Test: değişiklik yapılıp hemen oyun modu açılır.
- Discord ya da oyun sesi çalarken (müzik duraklatılmışken) hale atmamalı.
- Ölçümler `olc.ps1` ile 40 sn alınır ve `docs/faz-4-kararlar.md`'ye eklenir.

## Uygulayıcıya kalanlar

- Eşik ve süre sabitlerinin ince ayarı (1,4×, 250 ms, ~150 Hz). Gerçek şarkıda denenerek ayarlanır; değişirse belgeye yazılır.
- Renk çıkarmanın ayrıntıları (kova sayısı, alt sınırlar). Tasarımdaki ilkeler korunmalı.
- `ActivateAudioInterfaceAsync` tamamlanma arabiriminin (`IActivateAudioInterfaceCompletionHandler`, `IAgileObject`) COM tanımları.

## Benim verdiğim kararlar (kullanıcı onaylamadı, düzeltebilir)

- Süreç bulunamazsa bütün sisteme düşmek yerine sabit nefes.
- "Söz kartında ışık" ayarı varsayılan açık ve bütün temalarda geçerli.
- Hale oyun modunda da çalışır (ekran kartı kapalıyken). Ölçüm kabulü aşarsa oyun modunda sabit nefese düşürülür.
- Sürekli renk akışı animasyonu alınmadı (işlemci için).
- Son mod dosyada tutulur; oyun profiliyle açılışta çift yükleme olmaz.
