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
