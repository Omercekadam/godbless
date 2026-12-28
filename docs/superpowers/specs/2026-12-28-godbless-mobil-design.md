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

## Telefona gelmeyecekler

Bildirimler, müzik, şarkı sözü, sistem ve ağ göstergeleri, ses mikseri, kısayollar, fotoğraf, zamanlayıcı, kullanım kartı. Bunlar bilgisayara ait.

## İlk sürümde olmayacaklar

Nota fotoğraf ekleme, not paylaşarak ortak yazma, görev hatırlatma bildirimi.

## iPhone

Aynı ekranlar web sürümü olarak "Ana Ekrana Ekle" ile çalışır. Web sürümünde widget ve telefon takvimi yoktur; Takvim sekmesi gizlenir. Gerçek iPhone uygulaması için 99 dolarlık Apple üyeliği gerekir.

## Açık konular

- Görünüm onaylandı: "Telefon, bütün ekranlar" sayfasındaki birleşik tasarım.
- Dik yazılı sekmelerin Android widget'ında çizilip çizilemeyeceği denenmedi; taslakta widget sekmeleri bu yüzden yazısız.
- Telefonun yazıya çevirmesinin Türkçe'de internetsiz çalışıp çalışmadığı denenmedi.
