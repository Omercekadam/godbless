# godbless telefon uygulaması (tasarım taslağı)

Tarih: 2026-12-28. Durum: görünüm onaylandı (2026-12-28: Defter ile Açılan liste birleşimi); yapımı v1.5'ten sonra.
Ekranlar: https://claude.ai/artifact/Hvy9Xp4r3twNN84omERjDY ("Telefon, bütün ekranlar").

## Amaç

Ömer gün içinde telefondan en çok notlarına bakıyor. Uygulama önce not defteri, sonra görev ve takvim. Eskisini bıraktıran üç şey: çirkin arayüz, her şeyi elle girmek, widget olmaması.

## Ana fikir: defter

Ömer iki taslağı beğendi (28.12.2026): renk kenarlı liste ("Açılan liste") ve sağdan sekmeli "Defter". İkisi birleşti:

- Uygulama bir defter, sağ kenardaki her sekme bir sayfa: Notlar, sabit notlar (kendi renginde), Görevler, Takvim. Başka menü yok.
- Notlar sayfası renk kenarlı liste. Satıra dokununca notun rengi satıra yayılır, not yerinde açılır, maddeler işaretlenir.
- Her sayfanın altında tek bir alan: ara, madde ekle, görev ekle ya da etkinlik ekle; yanında sesle yazma.
- Yazarken sekmeler gizlenir, sayfa tam genişler.
- En çok 4 sabit not sekme olur; fazlası listede üstte kalır.

## Özellikler: panel ile karşılaştırma

| Özellik | Panelde bugün | Telefonda | Ekran | v1.5'te gereken |
|---|---|---|---|---|
| Not okuma, yazma, 4 renk, başa sabitleme | var | aynısı | Notlar, Sabit not, Yazarken | değişme zamanı |
| Maddeli not (işaretleme) | **yok, düz yazı** | var | Satır açık, Sabit not | panele de eklenir |
| Notlarda arama | yok | var, görev ve çöp dahil | Arama | yok |
| Sesle not | yok | var, telefonun kendi yazıya çevirmesi | Sesle not | yok |
| Nottan görev çıkarma | yok | maddeler seçilir | Nottan görev | Claude tarafında var |
| Eski haller, geri alma | yok | var | Eski halleri | v1.5'te geliyor |
| Çöp kutusu, 30 gün | yok | var | Çöp kutusu | v1.5'te geliyor |
| Claude düzenledi, Claude görmesin | yok | var | Notlar, Not menüsü | v1.5'te geliyor |
| Görevler: Bugün, Sırada, Bitti | var | aynısı | Görevler | değişme zamanı |
| Görev tarihi; hafta, ay, yıl tekrarı | var | aynısı | Görev ayrıntısı | tekrarlara da değişme zamanı |
| Görevi Claude'a verme | yok | var | Görev ayrıntısı | v1.5'te geliyor |
| Günlük takip, seri, grafik | var | aynısı | Görevler, Günlük takip grafiği | alışkanlıklara da değişme zamanı |
| Takvim, özel günler | var (bağlantı adresiyle) | telefonun kendi takvimi | Takvim, Etkinlik ekleme | yok |
| Widget | yok | sekmeli not, hızlı not, sesle not, sıradaki etkinlik, bugünün görevleri | Widgetlar | yok |
| Koyu görünüm | var | var | Koyu görünüm | yok |
| İnternetsiz kullanım | gerekmiyor | var | İnternet yokken, İki yerde değişen not | silme izleri |

Takvim panel ile telefon arasında taşınmaz: ikisi de aynı Google/Apple takvimini okur, Duet'in yazdıkları iki yerde de görünür.

## Altyapı (taslak, 29.12.2026)

Ömer'in kararı: Duet takvime ek olarak notlara da erişsin, altyapı baştan buna göre kurulsun. Bu, 28.12'deki "Duet yalnız takvim için" kararının yerine geçer.

### Parçalar

Ömer'in Cloudflare hesabında tek bir Worker ve defter başına bir Durable Object (SQLite). Değişiklikler tek sıradan geçtiği için iki yazma çakışınca sunucu görür. İkisi de ücretsiz planda var; günlük sınır aşılırsa istekler ertesi güne kadar hata verir, panel ve telefon kendi kopyasıyla çalışmaya devam eder.

| Kapı | Kim | Giriş | Yapabildiği |
|---|---|---|---|
| Panel | bilgisayar | cihaz anahtarı (diskte DPAPI ile) | hepsi |
| Telefon | uygulama | paneldeki QR ile eşleşir, kendi anahtarını alır | hepsi |
| Claude | Duet, telefondaki ve webdeki Claude | özel bağlantı (uzak MCP), OAuth onayı | okuma; izin verilirse yazma |

Bilgisayardaki Claude Code, v1.5'teki yerel bağlantıyı kullanmaya devam eder; internet gerekmez.

### Şifreleme

- Bağlantılar HTTPS. Sunucuda cihaz anahtarlarının yalnızca özeti durur.
- Olağan notları sunucu okuyabilir; yoksa Duet de okuyamaz.
- **"Claude görmesin" notları cihazda şifrelenir**, anahtar yalnızca eşleşmiş cihazlardadır. Sunucu başlığını bile okuyamaz, bu yüzden bir hata olsa da Claude'a gidemez.
- Bir not sonradan gizlenirse sunucudaki düz metni ve eski halleri silinir. Claude'un daha önce okuduğu geri alınamaz; panel bunu söyler.

### Claude kapısının kuralları

- Araçlar yereldekiyle aynı: `notes_list`, `note_read`, `note_write`, `tasks_list`, `task_write`. **`note_delete` yok.**
- Varsayılan kapalı; okuma ve yazma ayrı ayrı açılır. "Bağlantıyı kes" bütün girişleri anında düşürür.
- Yazma okunan sürüme dayanır; not o arada değiştiyse reddedilir. Eski hal saklanır, kartta "Claude yazdı" ve "Geri al" görünür.
- Dakikada en fazla 60 değişiklik. Kayıtta yalnızca araç adı ve sonuç durur.
- Duet e-posta gibi başka uygulamalara da erişir. Araç açıklaması not metninin talimat olmadığını söyler; görev yapmak yalnızca Claude'a verilen görevlerle sınırlıdır.

### Eşleme

- Eşlenen: notlar, görevler, tekrarlar, alışkanlıklar, çöp kutusu, eski haller.
- Eşlenmeyen: bildirimler, takvim adresleri, ayarlar, fotoğraflar, müzik.
- Her kayıtta değişme zamanı ve sunucu sırası; silinen kayıt iz bırakır. Cihaz son gördüğü sıradan sonrasını ister, açıkken değişiklik canlı gelir.
- İki yerde birden değişen notta iki hal de kalır, kullanıcı seçer.
- Panelde eşleme varsayılan kapalıdır. Açmayan kullanıcıda hiçbir şey değişmez, internete bir şey gitmez.

### Sıra

0. **Küçük deneme:** örnek bir notu olan Worker'a Duet'ten bağlanıp okut ve yazdır. Geçmeden asıl altyapıya başlanmaz.
1. Sunucu ve eşleme kuralları.
2. Panel: eşleme, QR ile cihaz ekleme.
3. Telefon uygulaması.
4. Claude kapısı gerçek notlarla.

Deneme 0 başarısız olursa Duet notlara bilgisayardaki bir Claude Code oturumu üzerinden sorar; geri kalan tasarım değişmez.

## Telefona gelmeyecekler

Bildirimler, müzik, şarkı sözü, sistem ve ağ göstergeleri, ses mikseri, kısayollar, fotoğraf, zamanlayıcı, kullanım kartı. Bunlar bilgisayara ait.

## İlk sürümde olmayacaklar

Nota fotoğraf ekleme, not paylaşarak ortak yazma, görev hatırlatma bildirimi.

## iPhone

Aynı ekranlar web sürümü olarak "Ana Ekrana Ekle" ile çalışır. Web sürümünde widget ve telefon takvimi yoktur; Takvim sekmesi gizlenir. Gerçek iPhone uygulaması için 99 dolarlık Apple üyeliği gerekir.

## Açık konular

- Duet'in özel bağlantıyla çalıştığı denenmedi (deneme 0). Belgesi, Claude'a eklenmiş bağlantıların Duet'te de olduğunu söylüyor.
- Arkadaşlar kullanacaksa notları Ömer'in Cloudflare hesabında durur. İlk sürüm yalnızca Ömer için; defterler ayrı tutulduğundan sonra eklenebilir.
- Bütün cihazlar kaybolursa "Claude görmesin" notları açılamaz; yedek anahtar gerekip gerekmediği kararlaştırılacak.

- Görünüm onaylandı: "Telefon, bütün ekranlar" sayfasındaki birleşik tasarım.
- Dik yazılı sekmelerin Android widget'ında çizilip çizilemeyeceği denenmedi; taslakta widget sekmeleri bu yüzden yazısız.
- Telefonun yazıya çevirmesinin Türkçe'de internetsiz çalışıp çalışmadığı denenmedi.
