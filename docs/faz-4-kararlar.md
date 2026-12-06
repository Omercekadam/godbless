# Faz 4 kararları (2026-12-06)

Kapsam: kullanıcı geri bildirimi (2026-12-06). Arayüzdeki boşluklar, çalışma modunda şerit, bildirim logoları, Görev Yöneticisi, özel süre, not duvarı ve Claude kullanım limiti. `faz-4` dalında yapıldı.

## Kararlar

- **Yerleşim:** tam düzen artık sütun ızgarası. Genişliğe göre 1–3 sütun (≥820 px 2 sütun, ≥1400 px 3 sütun). Modül sütunu düzenleme modunda sürükleyerek değişir ve modül kaydında `col` olarak saklanır. Kart, bildirim ve not gibi uzayan modüller sütundaki boşluğu S/M/L ağırlığıyla (1/2/3) paylaşır. Böylece dev boş alanlar kalmaz.
- **Çalışma modunda şerit:** üst çubuktaki düğme tam düzen ile şerit arasında geçiş yapar (yalnızca normal modda). Şerit, oyun modundaki şeritle aynı tasarım. Kartlar, kısayollar ve notlar şeritte görünmez.
- **Not duvarı:** notlar görev panosundan ayrıldı (`notes` modülü). Notlar renkli kutucuklar olarak görünür, tıklayınca not defteri görünümü açılır: başlık, içerik, renk, Sil ve Kapat (Esc). Başlık boşsa içeriğin ilk cümlesi (60 karakter) başlık olur. Not en fazla 5000, başlık en fazla 80 karakter. Boş bırakılan yeni not kapanınca silinir. Hızlı not (Ctrl+Alt+N) "Not" hedefinde duvara yazar.
- **Bildirim logosu:** `shell:AppsFolder\<AUMID>` öğesinden 32 px resim alınır, STA iş parçacığında okunur ve PNG veri adresi olarak önbelleğe girer. Yalnızca bilinen AUMID'ler için çalışır. Okunamazsa önbelleğe yazılmaz; arayüz dakikada bir, en fazla 3 kez yeniden ister.
- **Görev Yöneticisi:** sistem kartına tıklanınca `taskmgr.exe` açılır. Köprü komutu argümansızdır.
- **Özel süre:** zamanlayıcıda "Özel" bölümü saat ve dakika alır (en fazla 24 saat).
- **Claude kullanım limiti** (5 saatlik ve haftalık yüzde, sıfırlanma zamanı, %80'de uyarı) iki kaynaktan gelir:
  1. Claude Code `statusLine`: `~/.claude/settings.json` içindeki `godbless.exe usage` komutu. Bu komut stdin'deki resmi `rate_limits` alanını okur, kanala yalnızca bu iki pencereyi yazar ve tek satırlık durum metni basar. Masaüstü uygulamasının Code sekmesi statusLine çalıştırmıyor (2026-12-06'da denendi, veri gelmedi). Terminaldeki `claude` ise çalıştırır.
  2. Yedek yol: statusLine verisi 5 dakikadan eskiyse çekirdek, `~/.claude/.credentials.json` içindeki `claudeAiOauth.accessToken` ile belgelenmemiş `api.anthropic.com/api/oauth/usage` adresini sorar. Yalnızca modül görünürken ve en fazla 5 dakikada bir sorar. Anahtar yalnızca okunur: yazılmaz, yenilenmez, günlüğe geçmez. Süresi dolmuşsa ya da cevap 401/403 ise modül "Claude Code girişi yenilenmeli" yazar. Bir kez terminalde `claude` çalıştırmak anahtarı yeniler.
- **Geçiş:** `modulesVersion` 4. Mevcut profillere notlar ve Claude modülü bir kez eklenir.

## Doğrulananlar

- C# 196/196, arayüz 194/194, lint ve tip denetimi temiz.
- Yalıtılmış canlı çalıştırma: bildirim kartlarında logolar göründü, `godbless usage` stdin'den okuyup kanala yazdı (0,86 sn).
- Yedek yol denendi: bu makinedeki Claude Code anahtarının süresi dolmuş (adres 401 döndü). Modül doğru şekilde "girişi yenilenmeli" yazdı ve günlüğe anahtar düşmedi.

## Doğrulanmayanlar (elle test)

- Geçerli anahtarla gerçek kullanım yüzdeleri. Terminalde `claude` bir kez çalıştırılınca yedek yolun beş dakika içinde göstermesi gerekir.
- Sistem kartına tıklayınca Görev Yöneticisi'nin açılması (odak çalmamak için denenmedi).
- Gerçek fareyle sütunlar arasında sürükleme, not düzenleyicide yazma, şerit/tam düzen düğmesi.

## Ek: kısayol gruplari ve one getirme (2026-12-06, `faz-5` dalı)

- **Başlat menüsü uygulaması** (`startApp`): çekirdek `shell:AppsFolder` klasörünü tarar ve arayüze yalnızca ad ile `s<n>` belirteci gönderir. Kayıtta kabuk adı (çoğunlukla AUMID) tutulur. Uygulama `explorer.exe shell:AppsFolder\<ad>` ile, tek argüman olarak açılır.
- **Grup:** var olan kısayolların kopyası (en fazla 8 üye, iç içe grup yok). Üyeler sırayla açılır, son açılan önde kalır.
- **Açıksa öne getir:** görünür, sahipsiz, araç penceresi olmayan pencereler taranır. Eşleşme pencerenin ya da sürecin AUMID'ine veya exe yoluna göre yapılır (.lnk hedefi çözülür, Başlat menüsü öğesinin hedefi `System.Link.TargetParsingPath`'ten okunur). Öne alma, panelin klavye modundaki yöntemle aynı: sıfır hareketli sahte fare girdisi ve ardından `SetForegroundWindow`. Pencere bulunamazsa uygulama başlatılır.
- **Hazır kısayollar:** ilk açılışta bir kez eklenir (`shortcutsSeed`). Yalnızca bu makinede bulunan uygulamalar eklenir; silinenler geri gelmez.
- **Doğrulanan:** C# 206/206, arayüz 196/196. Yalıtılmış çalıştırmada 254 Başlat menüsü öğesi okundu, hazır kısayollar eklendi. Açık Claude penceresinin süreç AUMID'i kayıtla birebir eşleşiyor (salt okuma ile denendi).
- **Elle test:** öne getirme gerçek tıklamayla denenmedi (odak çalmamak için). Unity Hub penceresinin exe yoluyla bulunması da doğrulanmadı.

## Ek: CarPlay ve Cam temaları (2026-12-06, `tema-carplay-cam` dalı)

Tasarım: `docs/superpowers/specs/2026-12-06-godbless-carplay-cam-tema-design.md`. Plan: `docs/superpowers/plans/2026-12-06-godbless-carplay-cam-tema.md`.

- **Yeni iskeletler:** `carplay` ve `cam`. Mevcut üç tema değişmedi; rakam kalınlığı yeni `--weight-num` değişkeniyle yalnızca yeni temalarda 700.
- **Cam efekti:** arka planın 1/8 boyutta önceden bulanıklaştırılmış kopyası kart zemini olur (`background-attachment: fixed`). `backdrop-filter` kullanılmadı, çünkü GPU kapalıyken her çizimde işlemciyi yorardı.
  - Cam temasının `--card` değeri opak `#1A1D24`'tür; menüler ve hızlı not bunu kullanır. Cam katmanı sabit %10 beyazdır.
- **Arka plan:** çekirdek Windows dosya seçicisiyle aldırır, uzun kenarı 2560'a küçültür (JPEG 85) ve bulanık kopya üretir; EXIF yönü uygulanır. Dosyalar önce `.tmp` olarak yazılıp sonra yerine taşınır. Orijinal yol saklanmaz.
- **Kısayol simgesi:** 128 px PNG, saydamlık korunur. Kısayol silinince simgesi de silinir; açılışta sahipsiz simgeler temizlenir.
  - Başlat menüsü kısayollarının logosu çekirdekten `app.icon` `shortcut:<id>` anahtarıyla gelir.
- **Ölçüm** (oyun modu, şerit, 2560×1440 test görseli, 60 sn):

  | Durum | CPU | Bellek |
  |---|---|---|
  | Arka plan var | %0,90 | 169 MB |
  | Arka plan yok | %0,82 | 167–191 MB |

  Cam teması etkinken (arka plan açık, oyun modu): CPU %0,83, bellek 171 MB. Fark gürültü içinde. Kullanıcı kararı: bellek için katı bütçe yok, ölçüt CPU (2026-12-06).
- Son inceleme düzeltmeleri: karartma cam kartlara da uygulanır; liste okunamazsa simge temizliği yapılmaz; Başlat menüsü logoları 128 px istenir; özel simge karede kırpılmaz.
- **Elle test:**
  - Dosya seçiciyle gerçek bir fotoğraf seçmek (EXIF yönlü telefon fotoğrafı dahil) ve simge seçmek. Çekirdekteki çözme ve kodlama yolu yalnızca derlemeyle doğrulandı.
  - Açık renkli bir duvar kağıdında okunurluk.

## Ek: Claude girişinin kendiliğinden yenilenmesi (2026-12-06)

- Sorun: giriş anahtarı 8 saat geçerli; yenileyen tek şey terminaldeki `claude`. Masaüstü Code sekmesi kendi girişini kullanıyor, `.credentials.json`'u yenilemiyor (16:29'da terminalden `claude` açılınca dosya iki saniye sonra yenilendi; masaüstü süreçleri yazmadı).
- Karar: godbless giriş dosyasına yine hiç yazmaz ve anahtarı kendisi yenilemez. Süre dolmuşsa ve modül görünürse kullanıcının `claude.exe`'si penceresiz, düşük öncelikli, geçici boş bir klasörde, sabit argümanlarla çalıştırılır; çıktısı okunup atılır (hesap bilgisi içerebilir, günlüğe geçmez).
  1. `claude auth status --json` (ücretsiz).
  2. Dosyadaki bitiş zamanı ileri gitmediyse: `claude -p ok --safe-mode --strict-mcp-config --tools "" --system-prompt ... --model haiku --no-session-persistence`.
- En fazla 30 dakikada bir denenir, her adım 60 sn'de kesilir. Olmazsa modül "otomatik yenilenemedi" yazar.
- 401/403 (anahtar iptal) durumunda deneme yapılmaz: süre dolmadan geçersizleşen girişi CLI de yenileyemez.

## Ek: Şarkı sözleri (2026-12-06)

- Kaynak: LRCLIB (`lrclib.net`), ücretsiz, anahtarsız açık veritabanı. Spotify'ın kendi söz uç noktası seçilmedi: resmi API yok, `sp_dc` oturum çerezi (fiilen hesap girişi) gerekir ve büyük olasılıkla Spotify kurallarına aykırı (kullanıcı kararı).
- Çekirdek arar (`LyricsService`), yalnızca "Şarkı sözleri" modülü görünürken (`lyrics.subscribe`). Parça değişince 800 ms beklenir (hızlı atlamada istek atılmaz). Sıra: albümlü tam eşleşme → albümsüz → eklerden arınmış adla arama → ilk sanatçıyla arama. Aramada ad aynı olmalı (arama bulanık: "Gel" → "Gel Kıyma") ve süre ±3 sn içinde olmalı. Son 30 parça bellekte; hata önbelleğe alınmaz.
- Giden veri: parça adı, sanatçı, albüm, süre. Sözler diske ve günlüğe yazılmaz; günlüğe parça adı da geçmez.
- Hedef parça: çalan oturum, ikisi de çalıyorsa Windows'un "şu anki" oturumu; arayüz aynı sırayla seçer.
- Senkron: konum medya durumundan gelir, arayüz yerel olarak ilerletir. Zamanlayıcı yalnızca bir sonraki satırın başladığı ana kurulur (sürekli yenileme yok), bu yüzden oyun modunda da açık. Oyun modunda konum olayları normalde gönderilmez; sözler modülü görünürken ileri/geri sarmalar 2 sn'de bir toplanarak gönderilir.
- Varsayılan: modül her profile medyanın hemen arkasına bir kez eklenir (tamda M, şeritte S; `modulesVersion` 5).
- Doğrulama: gerçek panelde Spotify'daki parça için sözler geldi (parça duraklatılmıştı). Çalarken satır akışı yalnızca otomatik testle (sahte zamanla) doğrulandı; medya oynatma testte yapılmadı.

## Ek: Elle oyun modu, söz animasyonu, şeritte ses kaydırıcıları (2026-12-06)

- **Oyun algılama kaldırıldı (kullanıcı kararı):** "performans gerektiğinde elimle değiştiririm". Çekirdekte `GameDetector`, `GameSignalSource`, `game.setExceptions`, `game.state` ve `auto.paused` silindi; `PerfModePolicy.Effective` artık yalnızca istenen mod. Saniyelik döngü yalnızca öncelik yeniden uygulama ve şerit katmanı için çalışıyor (algılama yükü de gitti).
- **Elle geçiş:** üst çubukta oyun kolu düğmesi (oyun modunda da görünür) ve tepside "Oyun modu (aç/kapat)". Açmak oyun profiline geçer (önceki profil hatırlanır); kapatmak önceki profile, yoksa oyun profili dışındaki ilk profile döner. Ayarlar'daki "Oyun algılama" (istisna listesi) bölümü kaldırıldı; kayıtlı `gameExceptions` alanı zararsız olarak duruyor.
- **Söz animasyonu:** şeritte (tek satır) eski satır yukarı süzülüp solar, yenisi aşağıdan gelir (Svelte `fly`, 450/300 ms). Çok satırda bütün liste pencerede kayar (`transform`, 650 ms, yumuşak yavaşlama), o anki satır tam opak ve ölçek 1, diğerleri soluk ve %94. Hepsi aynı kalınlıkta; vurgu yalnızca opaklık ve ölçekle, böylece satırlar yeniden kırılıp zıplamaz. Kenarlar maskeyle solar. Sürekli animasyon yok: animasyon yalnızca satır değişiminde çalışır. `prefers-reduced-motion` açıksa geçiş kapanır. "Sözler: LRCLIB" yazısı kaldırıldı (kaynak README'de).
- **Şeritte ses:** üst satır (cihaz, ses ve mikrofon düğmeleri) korunur; altına çıkış, mikrofon ve uygulama kaydırıcıları eklendi. Uygulama adına tıklamak o uygulamayı susturur.
- **Moda göre ekran kartı (kullanıcı kararı):** çalışma modunda WebView2 ekran kartını kullanır (çizim yükü işlemciden kalkar), oyun modunda `--disable-gpu` (oyunla kart paylaşılmaz). Tarayıcı argümanı ortam kurulurken verilir, bu yüzden geçişte arayuz yeniden kurulur: önce `app.exiting` ile bekleyen kayıtlar boşaltılır (en çok 1,5 sn), denetim atılır, eski tarayıcı sürecinin kapanması beklenir (en çok 5 sn), yeni argümanla kurulur. Geçiş sürerken gelen istekler kuyruğa alınır, yalnızca son hedef uygulanır. Kasıtlı yeniden kurulum çökme sayacına yazılmaz. Son mod `data/perf-mode.txt`'de; açılışta oyun profiliyle başlanırsa çift kurulum olmaz. Elle doğrulama (2026-12-06): oyun modunda tarayıcıda `--disable-gpu`, gpu-process WARP (yazılım); normal modda ikisi de yok. Geçişten hemen önce yapılan profil değişikliği yeniden yüklemeden sonra korunuyor.
- **Soz karti isigi (A tasarimi):** soz kartinin cevresinde kapak renklerinde 2 px cerceve + parilti, butun kartlarin arkasinda (z-index -1). Cekirdek, sozlerin hedefi olan oturumun surecini (AUMID; paketli uygulamada en cok alt surecli kok) surec loopback'iyle dinler, `BeatDetector` vurus ve 3 sn'lik seviye cikarir; ses verisi diske/kayda/aga gitmez. Dinleme kurulamazsa sabit nefes. Olcum (2026-12-06, normal mod, GPU acik): ilk surum (filter: blur + 60 kare/sn atis) ~+2,5 puan ekliyordu; atis 5 adima indirildi, parilti golgeyle cizildi, taban parlakligi gecissiz. Sonrasi ayni oturumda bilesen bilesen: isik gizli %1,6-2,3, sabit %1,7, seviye %1,3, vurus %1,4 (olcum gurultusu icinde). Yakalama cekirdege ~+0,1 puan.

