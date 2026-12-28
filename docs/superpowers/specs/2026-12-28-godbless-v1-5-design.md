# godbless v1.5: Claude bağlantısı, Antigravity kullanımı, yenilikler ekranı, hava simgeleri (tasarım ve plan)

Tarih: 2026-12-28. Durum: onaylandı (2026-12-28), `surum-1.5` dalında yapıldı.
Görünüm: https://claude.ai/artifact/Hvy9Xp4r3twNN84omERjDY ("Panel 1.5" ve "Telefon, bütün ekranlar" sayfaları).

## Amaç ve neden

Ömer notlarını panelde tutuyor ama Claude bunları göremiyor; her seferinde anlatması gerekiyor. v1.5 ile Claude paneldeki notları ve panoyu okur, düzenler, nottan görev çıkarır. Ömer Claude'u telefondan uzaktan kontrolle bilgisayar üzerinden kullandığı için bağlantı tamamen yereldir, internet servisi gerekmez.

Telefon uygulaması ayrı bir iştir (aşağıda "Sonrası"). v1.5 onun için gereken veri alanlarını şimdiden koyar.

## Kapsam

| # | Özellik | Kısaca |
|---|---|---|
| 1 | Claude bağlantısı | Notlar ve pano: gör, düzenle, görev çıkar, iş al |
| 2 | Geri alma ve çöp kutusu | Her değişikliğin eski hali; silinen not 30 gün durur |
| 3 | Antigravity kullanımı | Kullanım kartında Claude ya da Antigravity seçilir; L boyda ikisi birlikte |
| 4 | Yenilikler ekranı | Güncelleme öncesi ve sonrası ne değiştiği |
| 5 | Hava simgeleri | Sisli günlerdeki beyaz kare hatası |
| 6 | Maddeli notlar | Not içinde işaretlenen satırlar |

## Hedef olmayanlar

- Beyni telefona ya da panele bağlamak, telefondaki Claude'un ya da Duet'in notlara erişmesi (Ömer: önemli değil).
- Claude'un kendiliğinden, söylenmeden işe başlaması.
- Takvime yazmak: onu Duet yapıyor, panel okumaya devam eder.
- Oyun modunda yeni bir arka plan yükü.

## 1. Claude bağlantısı

**Kullanım:** "notlarıma bak", "Film ödevi notunu toparla", "bu nottan görev çıkar", "panelden sana verdiğim işleri yap". Sonuç panelde anında görünür.

**Nasıl:** Claude Code'un başlattığı küçük bir yardımcı program (`godbless-mcp.exe`, MCP stdio) çalışan panele adlandırılmış boruyla bağlanır (`\\.\pipe\godbless-notlar`, yalnızca aynı Windows kullanıcısı). Notların tek yazarı arayüz kalır: istek çekirdekten arayüze gider, oradaki kart kurallarıyla uygulanır, cevap döner.

- Yardımcı program `%LOCALAPPDATA%\GodblessPanel\claude\` altına kopyalanır, `current\` içinden çalıştırılmaz: açık bir Claude oturumu güncellemeyi kilitlemesin.
- Ayar açılınca panel `claude mcp add --scope user` ile kaydeder, kapanınca kaldırır. Komut sabittir.

**Araçlar (6):**

| Araç | İş |
|---|---|
| `notes_list` | Başlık, ilk satır, renk, sabitlik, değişme zamanı |
| `note_read` | Tek notun tamamı ve sürümü |
| `note_write` | Yeni not ya da düzenleme (okunan sürümle) |
| `note_delete` | Çöpe atma |
| `tasks_list` | Pano; istenirse yalnızca Claude'a verilenler |
| `task_write` | Ekle, metin/tarih/sütun değiştir, Claude'a ver, bitir |

**Kurallar:**
- Üç ayrı ayar: görsün, değiştirebilsin, silebilsin. İlk kurulumda üçü de kapalı.
- "Claude görmesin" işaretli not hiçbir araçta görünmez, sayısı da söylenmez.
- Not panelde açık ve yazılıyorsa ya da okunduktan sonra değiştiyse yazma reddedilir; Claude yeniden okur. Kullanıcının yazdığı hiçbir zaman ezilmez.
- Dakikada en fazla 60 değişiklik; mevcut sınırlar geçerli (300 kart, not 20.000 karakter; 5000 idi, 29.12.2026).
- Not içeriği Claude'a veri olarak sunulur. İçerik günlüğe yazılmaz; yalnızca araç adı ve sonuç yazılır.
- Panel kapalıysa araç "panel açık değil" der.

**Panoda Claude:** kart menüsünde "Claude'a ver" / "Geri al". Karttaki etiket: "Claude'da", bitince "Claude yaptı".

## 2. Geri alma ve çöp kutusu

- Not başına son 10 hal, en fazla 30 gün; kim değiştirdi (sen / Claude) ve ne zaman. Kullanıcının peş peşe yazması tek hal sayılır.
- Claude düzenleyince notta "Claude düzenledi" ve "Geri al" görünür; not açılınca ya da 24 saat sonra kaybolur, eski haller durur.
- Kullanıcının sildikleri de çöpe gider. 30 gün sonra silinir; çöp kutusu ayarlardan açılır.
- Kart alanları: `updatedAt`, `deletedAt`, `owner`, `hiddenFromAi`. Eski veriler olduğu gibi açılır.
- Telefon eşitlemesine hazırlık: günlük takip ve tekrar kayıtlarına da `updatedAt` ve `deletedAt` eklenir.

## 3. Antigravity kullanımı

28.12.2026'da bu bilgisayarda denendi (Antigravity 2.36.0): yerel servis iki grup için (Gemini; Claude ve GPT) 5 saatlik ve haftalık kalan oranı ve sıfırlanma zamanını veriyor.

- Kaynak: `~/.gemini/antigravity/daemon/hub_<port>.json` (en yeni, işlemi yaşayan) ile `127.0.0.1` üzerindeki `RetrieveUserQuotaSummary`. Google hesabının anahtarı kullanılmaz, internete istek çıkmaz. Yerel anahtar yalnızca bellekte tutulur, günlüğe geçmez.
- "Claude kullanımı" kartının adı "Kullanım" olur; başlığında Claude / Antigravity seçimi durur (Ömer, 28.12.2026), S ve M boyda tek kaynak görünür, L boyda "İkisi" seçeneği de vardır ve ilk hâli odur (Ömer, 28.12.2026). Seçim hatırlanır. S boyda karta dokununca diğerine geçer ve Antigravity'nin en dolu grubu yazar. Antigravity kurulu değilse seçim görünmez.
- Kalan oran, Claude'unki gibi "kullanılan" yüzdeye çevrilir.
- Yalnızca kart görünürken ve yalnızca seçili kaynaklar, 5 dakikada bir sorulur. Antigravity kapalıysa son değer yaşıyla birlikte durur.
- Belgelenmemiş bir yoldur: Antigravity güncellenince bozulabilir. O zaman yalnızca o satırlar "alınamıyor" der.

## 4. Yenilikler ekranı

- Tek kaynak: depo kökünde `YENILIKLER.md`, sürüm başına sade Türkçe maddeler.
- Güncelleme hazır olunca "Neler geliyor?" ile kurmadan önce okunur (metin güncelleme paketinin içinden gelir).
- Güncellemeden sonraki ilk açılışta bir kez gösterilir; birkaç sürüm atlandıysa hepsi. Oyun modunda bekler.
- Ayarlar → Güncelleme → "Yenilikler" ile her zaman açılır.
- `release.ps1`, o sürümün maddesi yoksa yayınlamaz; aynı metin GitHub sürüm sayfasına da gider.

## 5. Hava simgeleri

Sebep: Windows "sis" emojisini (🌫️) dolu beyaz bir kare gibi çiziyor. Yedi durumun hepsi panelin kendi çizdiği simgelerle değişir (açık, parçalı, kapalı, sisli, yağmurlu, karlı, fırtınalı); renkler açık ve koyu temada okunur.

## 6. Maddeli notlar

Paneldeki not bugün düz yazı; telefon taslağındaki işaretlenen maddeler ve "nottan görev çıkar" buna dayanıyor.

- Metin olarak saklanır: `- [ ] Sticker`, `- [x] Kablo`. Böylece eski notlar, Claude ve telefon aynı biçimi okur; ayrı bir veri türü gerekmez.
- Not duvarında ve açık notta kutu olarak çizilir, tıklayınca işaretlenir. Yazarken metin kutusunda satır biçimi görünür; araç düğmesi seçili satırları maddeye çevirir.
- Not duvarında "1/5" ilerlemesi yazar.

## Yapım sırası

1. Hava simgeleri (küçük, bağımsız).
2. Kart alanları, maddeli notlar, eski haller, çöp kutusu: kurallar ve testler, sonra not defteri ve ayarlar ekranı.
3. Claude bağlantısı: boru ve protokol, yardımcı program, altı araç, ayarlar, panodaki etiketler.
4. Antigravity okuyucu ve kaynak seçimli kullanım kartı.
5. `YENILIKLER.md`, yenilikler ekranı, `release.ps1` denetimi.
6. README, tüm testler, deneme kurulumu 1.4.90, gerçek Claude oturumuyla deneme, sonra 1.5.0.

## Bitti sayılması için

- Claude Code oturumu gerçek panelde not okur, düzenler, görev ekler; "Geri al" eski metni aynen getirir.
- "Claude görmesin" işaretli not altı aracın hiçbirinde görünmez (test).
- Not yazılırken gelen Claude değişikliği reddedilir (test).
- Açık Claude oturumu varken panel güncellenir.
- Antigravity açıkken yüzdeler kendi ekranıyla aynı, kapalıyken panel hatasız.
- 1.4.7'den güncellemede tüm notlar, görevler ve ayarlar yerinde.
- Müzik çalarken CPU 1.4.7 ile aynı düzeyde.

## Riskler

- Claude'un okuduğu notlar o sohbetin parçası olarak Anthropic'e gider; ayar ekranında yazar.
- Claude masaüstünden başlatılan programlar ayrı bir AppData görüyor. Boru bundan etkilenmiyor (bugünkü "cevap bekliyor" haberi aynı yoldan geliyor); yine de kurulumlu panelde denenecek.
- Güncelleme paketindeki notların kurulumdan önce okunması ve GitHub sayfasına düşmesi henüz denenmedi (5. adımda doğrulanır).

## Sonrası: telefon uygulaması (v1.5'ten sonra, `2026-12-28-godbless-mobil-design.md`)

- Tasarımı: `2026-12-28-godbless-mobil-design.md`. Ömer'in beğendiği iki taslak ("Açılan liste" ve "Defter") birleşti; bütün ekranlar çizildi.
- Widget'lar: sabit not (maddeler işaretlenir), hızlı not, sesle not, sıradaki etkinlik.
- Panel ile eşitleme: Cloudflare ücretsiz katman, notlar uçtan uca şifreli, eşleştirme paneldeki kare kodla.
- Expo: Android gerçek uygulama; iPhone için web sürümü, 99 dolarlık Apple üyeliğiyle gerçek uygulama.
- Takvim telefonun kendi takviminden; Duet'in yazdıkları oradan görünür.
