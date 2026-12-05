# Faz 3 kararları (2026-12-06)

Kapsam: tasarım belgesi bölüm 2 Faz 3 (ses paneli, kısayol paneli). `faz-3` dalında.

## Kararlar

- **Ses, NuGet'siz COM:** `IMMDeviceEnumerator`, `IAudioEndpointVolume`, `IAudioSessionManager2`; tüm çağrılar tek bir MTA iş parçacığında. Durum 2 sn'de bir (oyun modunda 5 sn) okunur, yalnızca değişince gönderilir; komuttan hemen sonra yeniden okunur. Yalnızca ses modülü etkin profilde görünürken çalışır (`audio.subscribe`).
- **Varsayılan cihaz:** belgelenmemiş `IPolicyConfig` (SoundSwitch/EarTrumpet ile aynı yol); üç rol birden (konsol, multimedya, iletişim). Çekirdek yalnızca o an listede olan cihaz kimliğini kabul eder.
- **Uygulama sesi:** aynı sürecin oturumları tek satır; sistem sesleri gösterilmez.
- **Kısayollar çekirdekte:** `data\shortcuts.json` çekirdeğe özel `JsonStore` örneğiyle yazılır; köprünün `store.save`'i bu anahtarı kabul etmez. Arayüz yalnızca kimlik (`k<n>`) gönderir, yol hiç görmez (yalnızca dosya adı/site adı).
- **Ekleme:** uygulama/klasör/betik yalnızca çekirdeğin açtığı Windows dosya seçicisiyle; site yalnızca http/https (kullanıcı adı/parola içeren adres yok); argüman yok. Diskten gelen kayıt yeniden doğrulanır (mutlak yol + izinli uzantı).
- **Betikler:** `.ps1` → `powershell -NoProfile -File` (yürütme ilkesi atlanmaz), `.bat/.cmd` → `cmd /c`; argümanlar `ArgumentList` ile, kabuk birleştirmesi yok.
- **Makrolar (tuş/yazı gönderme) yapılmadı:** genel tuş basışı yanlış pencereye gidebiliyor (Faz 2 denemesinde Claude penceresine gitti). Yerleşik eylemler: kilitle, ekranı kapat, mikrofonu/sesi kapat-aç.
- **Geçiş:** `modulesVersion` 3; tam düzendeki profillere ses ve kısayollar bir kez eklenir. Kısayollar şeritte görünmez.

## Doğrulananlar

- C# 190/190, arayüz 183/183, lint/tip denetimi temiz.
- Yalıtılmış canlı çalıştırma: gerçek cihaz listesi, çıkış/mikrofon ve 6 uygulama oturumu okundu; köprüden site ve eylem kısayolu eklendi; `file://` adresi ve yol içeren `shortcuts.run` reddedildi.

## Doğrulanmayanlar (elle test)

- Ses seviyesi, sessize alma ve varsayılan cihaz değiştirme (senin ayarlarını değiştirmemek için denenmedi).
- Dosya seçiciyle uygulama/klasör/betik ekleme ve çalıştırma; "Kilitle" ve "Ekranı kapat" eylemleri.
