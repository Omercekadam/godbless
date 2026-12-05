# godbless — Tasarım belgesi

- **Tarih:** 2026-10-26
- **Durum:** Kullanıcı incelemesinde
- **Ölçüm bulguları:** [`spike/BULGULAR.md`](../../../spike/BULGULAR.md)
- **Anonim bildirim örnekleri:** [`ui/src/lib/notifications/fixtures/bildirimler.json`](../../../ui/src/lib/notifications/fixtures/bildirimler.json)

---

## 0. Özet

godbless, yan monitörde sürekli açık duran bir paneldir. WhatsApp, Discord ve diğer uygulamalardan gelen bildirimleri **"şu an beni bekleyen ne var?"** sorusunu cevaplayan bir durum tablosuna çevirir, çalan medyayı gösterir ve kontrol ettirir. Sonraki fazlarda sistem durumu, notlar/görevler, zamanlayıcı, ses ve kısayol modülleri eklenir.

Teknik olarak ince bir C# çekirdeği (Windows API'leriyle konuşur) ve WebView2 içinde çalışan bir Svelte arayüzünden (ürün mantığı ve görünüm) oluşur. Performans birinci önceliktir: bir **oyun modu** (sıkı bütçe) ve **normal mod** (gevşek bütçe) vardır. Uygulamanın tamamı normal kullanıcı yetkisiyle çalışır.

Bu belge üç fazın tasarımını içerir; Faz 2 ve 3 bölümleri yön belirler. **Uygulama planı yalnızca Faz 1 için yazılır**; sonraki fazlar kendi planlarını Faz 1'in bulgularıyla alır.

---

## 1. Amaç

### 1.1 Problem

Kullanıcı yan ekranında WhatsApp, Discord ve Spotify'ı tam arayüzleriyle açık tutuyor; bu arayüzlerin neredeyse hiçbiri o an işe yaramıyor. Asıl ihtiyaç: bildirim var mı, kimden, kısaca ne; çalan şarkı ne, durdurabilir miyim.

### 1.2 Değer önerisi: akış değil durum

Windows bildirim merkezi **"ne oldu?"** sorusunu cevaplar (zamana göre sıralı olay listesi; gizli; tıklanınca açılır). godbless **"şu an beni bekleyen ne var?"** sorusunu cevaplar:

1. Kişi/sohbet bazında gruplama (30 satır yerine 1 kart).
2. Bekleme süresi (cevaplanmamış ilk mesajdan beri).
3. Kişi/grup/kanal bazında öncelik ve anahtar kelime vurgusu.
4. Oyun/tam ekran sırasında Windows'un sessize aldığı bildirimleri oyunu bölmeden göstermek.
5. Erteleme.

### 1.3 Başarı ölçütü

- Yan ekrana **bir saniyelik bakışla** "bir şey var mı, varsa kimden?" cevaplanıyor.
- WhatsApp ve Discord'u yan ekranda açık tutma ihtiyacı kalmıyor.
- Panel oyun performansını **ölçülebilir şekilde** etkilemiyor (bkz. 3.3).

---

## 2. Kapsam ve fazlar

### Faz 1 — Asıl ihtiyaç

- **Kabuk:** şerit ve tam ekran modları, profiller, profil başına ekran seçimi, sürükle-bırakla ekran değiştirme, kısayol tuşları, sistem tepsisi ikonu, tam ekran oyun algılama ve otomatik profil geçişi, oyun/normal performans modları.
- **Bildirimler:** gruplama, sayaç, bekleme süresi, öncelik kuralları, anahtar kelime, listeden düşme, **erteleme**, **gizli mod**.
- **Medya:** çalan parça, kapak, oynat/duraklat/önceki/sonraki.
- **Saat/tarih.**
- **Hatırlatma motorunun çekirdeği** (ertelemeyi taşır; Faz 2'de kartlar ve zamanlayıcı da kullanır).
- **Tema altyapısı** + 3 hazır iskelet arasında seçim (Sakin varsayılan).

### Faz 2

- **Sistem:** CPU yükü, GPU yükü/sıcaklığı/VRAM, RAM, açık kalma süresi, eşik uyarıları, en çok kaynak kullanan 3 işlem.
- **Ağ:** modeme ve internete ping, indirme/yükleme hızı.
- **Kartlar:** yapışkan not + mini kanban (Bugün / Sırada / Bitti), hızlı not kısayolu, bildirimden "göreve çevir".
- **Zamanlayıcı / pomodoro.**
- **Yayında göstergesi:** mikrofonu ve kamerayı şu an hangi uygulamanın kullandığı (ör. "Mikrofon açık · Discord"); sürücüsüz, kayıt defterinden (bkz. 7.1).
- **Claude Code oturumları:** cevap bekleyen oturumlar "bekleyenler" mantığıyla gösterilir; yalnızca Claude Code'un kendi durum dosyaları okunur, konuşma içeriği okunmaz (bkz. 7.1).
- **`godbless notify`:** betiklerin ve Claude Code hook'larının panele kart düşürebildiği komut satırı girişi; yerel adlandırılmış kanal, HTTP yok (bkz. 7.1).
- **Tema editörü:** 8 renk rolü, canlı kontrast kontrolü, kayıtlı temalar, dosyayla dışa/içe aktarma, profil başına tema.

### Faz 3

- **Ses:** çıkış cihazı değiştirme, uygulama bazında ses, Windows seviyesinde mikrofon durumu.
- **Kısayol paneli:** uygulama, klasör, site, script düğmeleri.

### İleride (planlanmadı)

- Albüm kapağından otomatik vurgu rengi (sadece normal mod).
- Bilgisayarda yüklü fontların seçilebilmesi.
- Kartların telefonla senkronu.
- **Otomasyon kuralları:** oyun → profil kuralının genelleşmiş hali (saat aralığı, mikrofon açık, CPU yüksek → profil değiştir / vurgula). Model olarak PhoneBox `RuleEngine`: koşulun sürme süresi, bırakma gecikmesi (titremeyi önler), tekrar bekleme süresi, "koşul sürdükçe" geri alma, toplu duraklatma.
- **ICS takvim bağlantısı:** Google girişi gerektirmeden "sıradaki etkinlik / ders" (bir ICS adresinden okunur).

### Kapsam dışı (bilinçli)

| Özellik | Neden |
|---|---|
| CPU sıcaklığı | Ryzen'de çekirdek sürücüsü (PawnIO) gerektiriyor; FACEIT ile uyum riski. Kullanıcı kararı. |
| Panelden mesaja cevap yazma | Başka uygulamanın bildirim eylemini tetikleyen açık API yok; amaç "görmek". |
| Bildirim geçmişi / arama | Seçilmedi; ayrıca mesaj içeriğinin diske yazılmasını gerektirirdi. |
| Açık tema | Yan ekran gün boyu açık; parlak alan göz ucunu yorar. |
| Hava durumu, ders programı | Seçilmedi. |
| Pano geçmişi | Windows'ta Win+V var. |
| Haber/sosyal akış | "Sessizlik testi"ni geçemiyor. |
| Oyun FPS göstergesi | Şimdilik değil. |
| Discord'un kendi sustur durumu | Discord onaylı uygulama izni gerektiriyor. |
| Tıklayınca belirli sohbete gitmek | Mümkün değil; uygulama öne getirilir. |
| Claude / Codex kullanım kotaları | Claude giriş anahtarını diskten okuyup belgelenmemiş bir adrese istek atmayı gerektiriyor; kimlik bilgisine dokunmaya değmez. |
| Panelden Claude izin sorusuna "İzin ver" | Yerel HTTP sunucusu gerektirir; yanlış bir tık tehlikeli bir komutu onaylayabilir. Panel izin bekleyen oturumu yalnızca gösterir. |

---

## 3. Kullanım bağlamı ve kısıtlar

### 3.1 Donanım ve ortam

- Ryzen 5 5500 (6 çekirdek / 12 iş parçacığı), RTX 3060, 32 GB RAM, Windows 11.
- **Ana ekran:** ViewSonic VX2718-2KPC, 2560×1440, 165 Hz, birincil (DISPLAY1).
- **Yan ekran:** Samsung S22D300, 21.5", 1920×1080, 60 Hz, **TN panel**, ~102 PPI, dokunmatik değil, ana ekranın **solunda** (DISPLAY2). Monitör adını Windows'a bildirmiyor.
- Kullanıcı FACEIT ile CS2 oynuyor (çekirdek seviyesinde anti-cheat).
- Kurulu: .NET SDK 10.0.101, Node 24, WebView2 Runtime 155.

### 3.2 Panele ne girer? Üç test

Her modül şu üç testi geçmeli:

1. **Bakış testi:** Bir saniyelik bakışla bilgi veriyor mu?
2. **Pencere testi:** Bu bilgi için bugün Alt-Tab yapılıyor ya da telefona uzanılıyor mu?
3. **Sessizlik testi:** Bir şey değişmediğinde sakin duruyor mu, göz ucunu boşuna çekmiyor mu?

### 3.3 Performans bütçesi (kabul kriteri)

| Ölçüt | Oyun modu | Normal mod |
|---|---|---|
| Boştaki CPU (12 iş parçacığı toplamı, 10 dk ortalama) | < %0,5 | < %2 |
| Özel bellek (çekirdek + tüm WebView2 süreçleri) | < 200 MB | < 300 MB |
| Oyun kare süreleri (panel görünür / gizli) | 1% low farkı < %2 | — |
| Sistem verisi güncelleme | 2 sn | 1 sn |
| Bildirim yoklama | 1 sn | 1 sn |
| Animasyon / geçiş | yok | hafif geçişlere izin var |

Ölçüm denemesinde sahte panel (oyun modu iyileştirmeleri olmadan) **ortalama %0,26 CPU** ve **167–198 MB** özel bellek kullandı; bildirim yoklaması tek başına **%0,07–0,14 CPU**.

---

## 4. Mimari

### 4.1 Genel yapı

```mermaid
flowchart TB
  subgraph W["Windows"]
    N["Bildirim merkezi"]
    M["Medya oturumları"]
    S["Performans sayaçları / NVML"]
    P["Pencereler, ekranlar, tam ekran durumu"]
  end
  subgraph C["C# çekirdek - ince"]
    A["Adaptörler"]
    O["Performans modu yöneticisi"]
    K["Köprü"]
    D["Kayıt: JSON dosyaları"]
  end
  subgraph U["Arayüz - WebView2 + Svelte"]
    R["Kurallar"]
    T["Durum deposu"]
    MO["Modüller"]
    PR["Profiller ve tema"]
  end
  W --> A
  A --> K
  O --> K
  D <--> K
  K <-->|JSON mesajlar| T
  T --- R
  T --- MO
  T --- PR
```

**İlke: ince çekirdek, kalın arayüz.** C# yalnızca Windows'la konuşur (okur, komut uygular, dosyaya yazar). Ürün mantığının tamamı (çözümleme, gruplama, öncelik, bekleme süresi, erteleme, profiller, tema) TypeScript'tedir.

- **Neden:** Kullanıcı C#'ı bilmiyor kabul edildi; web tarafını tanıyor. Tasarım yinelemesi web tarafında hızlı. C# tarafı küçük ve her adaptör tek işli kalır.
- **Tek istisna:** Oyun modunun performans garantileri (örnekleme hızı, süreç önceliği, WebView2 bellek hedefi) C#'ta uygulanır; arayüz yavaşlasa bile oyunu koruyan önlemler devrede kalır.

### 4.2 Teknoloji

| Katman | Seçim | Not |
|---|---|---|
| Çekirdek | C# / .NET 10 (LTS), `net10.0-windows10.0.22621.0` | WinRT API'lerine doğrudan erişim |
| Pencere | WinForms + WebView2 | Denemede çalıştı; WPF'ten hafif |
| WebView2 SDK | 1.0.4314 veya üstü | Runtime 155 kurulu |
| Arayüz | Svelte 5 + TypeScript + Tailwind + Vite | Sanal DOM yok; sadece değişen metin düğümü güncellenir |
| Testler | Vitest (TS), xUnit (C#) | |
| Paketleme | Paketlenmemiş masaüstü uygulaması | Bildirim erişimi paketsiz çalışıyor (ölçüldü) |

### 4.3 Süreçler ve yetki

- Tek uygulama süreci + WebView2'nin kendi alt süreçleri. **Yönetici yetkisi hiçbir yerde gerekmez.**
- Windows ile başlama: kullanıcı başlangıç kaydı (`HKCU\...\Run`).

### 4.4 C# çekirdek bileşenleri

| Bileşen | Görev | Faz |
|---|---|---|
| `NotificationAdapter` | 1 sn yoklama, fark alma, tur başına tek mesaj | 1 |
| `MediaAdapter` | Medya oturumları (GSMTC) olayları, komutlar, kapak küçültme | 1 |
| `GameDetector` | Tam ekran oyun algılama (bkz. 5.6) | 1 |
| `ShellWindow` | Şerit (AppBar) / tam ekran penceresi, odak çalmama, ekran seçimi, DPI | 1 |
| `DisplayWatcher` | Ekran ekleme/çıkarma, çözünürlük/ölçek değişimi | 1 |
| `HotkeyService` | Genel kısayol tuşları | 1 |
| `TrayIcon` | Tepsi menüsü | 1 |
| `PerfModeManager` | Oyun/normal mod garantileri | 1 |
| `Store` | JSON dosyaları, atomik yazma, `.bak` yedeği | 1 |
| `Bridge` | Mesaj şeması, komut beyaz listesi | 1 |
| `AppLauncher` | Bildirimin uygulamasını öne getirme / AUMID ile açma | 1 |
| `SystemAdapter` | CPU/RAM sayaçları, NVML (GPU), açık kalma süresi, en çok kaynak kullanan işlemler | 2 |
| `NetworkAdapter` | Ping (modem + internet), arayüz hız sayaçları | 2 |
| `AudioAdapter` | Core Audio, varsayılan cihaz değiştirme | 3 |
| `ShortcutRunner` | Kayıtlı kısayolları kimlikle çalıştırma | 3 |

### 4.5 Köprü protokolü

Tüm mesajlar JSON'dur: `{ "type": "...", "data": { ... } }`.

Alan adları camelCase. Faz 1 sözleşmesi aşağıdadır (uygulama planı Görev 2 ile genişletildi); C# karşılıkları `src/Godbless.Core/Bridge/`.

**Çekirdekten arayüze (olaylar):**

| Tür | Veri |
|---|---|
| `notifications.access` | `{ status: "allowed" \| "denied" \| "unspecified" }` |
| `notifications.snapshot` | `{ items: RawNotification[] }` — açılışta ve arayüz yeniden yüklenince merkezdeki tüm bildirimler |
| `notifications.tick` | `{ added: RawNotification[], removed: number[] }` — **aynı turdaki ekleme ve silme birlikte gelir** (yer değiştirme kuralı bunu gerektirir) |
| `media.state` | `{ sessionId, app, title, artist, status: "playing" \| "paused" \| "stopped", positionMs, durationMs, isCurrent }` |
| `media.removed` | `{ sessionId }` |
| `media.art` | `{ sessionId, dataUrl }` — parça değişince küçültülmüş kapak (~128 px) |
| `game.state` | `{ active, process }` |
| `perf.mode` | `{ mode: "game" \| "normal" }` |
| `auto.paused` | `{ paused }` |
| `display.changed` | `{ screens: Screen[] }` — `Screen = { id, index, name, bounds, workArea, primary, scale }`, `index` soldan sağa 1'den |
| `shell.status` | `{ visible, reason: "screen-missing" \| null }` |
| `shell.dropped` | `{ screenId, edge }` |
| `hotkey.pressed` | `{ action: "hidden" \| "nextProfile" }` |
| `hotkeys.status` | `{ hidden, nextProfile, focusPanel }` — kayıt başarılı mı |
| `tray.action` | `{ action: "profile" \| "hidden" \| "settings", id }` |
| `store.data` | `{ key, json \| null, restoredFromBackup }` |
| `power.resumed` | `{}` |
| `system.sample` (F2) | CPU yükü, GPU yükü/sıcaklık/VRAM, RAM, açık kalma süresi |
| `network.sample` (F2) | Ping'ler, hızlar |

`RawNotification = { id, aumid, app, template, texts: string[], createdAt /* ISO 8601 */ }`.

**Arayüzden çekirdeğe (komutlar, beyaz liste):**

| Komut | Veri ve kurallar |
|---|---|
| `ui.ready` | — ; çekirdek başlangıç olaylarını gönderir |
| `app.focus` | `{ aumid }` — uygulamayı öne getir; yalnızca görülmüş AUMID'ler |
| `media.command` | `{ action: playPause \| next \| previous, sessionId }` |
| `shell.apply` | `{ screenId, layout: strip \| full, edge: left \| right, width: 320–560 }` |
| `shell.keyboard` | `{ want }` — klavye gereken alan odaklandı/bıraktı |
| `shell.identify` | — ; her ekranda numara gösterir |
| `shell.dragStart` | — ; paneli sürüklemeyi başlatır |
| `perf.setMode` | `{ mode: game \| normal }` (elle geçiş) |
| `store.load` / `store.save` | `{ key }` / `{ key, json ≤ 1 MB }` — anahtarlar sabit liste: `settings`, `profiles`, `rules`, `snoozes`; F2'de `themes`, `cards` |
| `hotkeys.set` | `{ hidden, nextProfile, focusPanel }` — `Ctrl+Alt+H` biçimi |
| `game.setExceptions` | `{ processes }` — ≤ 100, her biri `^[A-Za-z0-9._-]{1,64}$` |
| `autostart.set` | `{ enabled }` |
| `tray.setProfiles` | `{ items: { id, name }[], activeId }` |
| `tray.setHidden` | `{ on }` |
| `system.openNotificationSettings` | — ; sabit `ms-settings:privacy-notifications` |

Bilinmeyen komut veya şemaya uymayan veri reddedilir ve kayda (içeriksiz) yazılır. Dosya yolu, komut satırı gibi serbest metin kabul eden bir komut **yoktur**.

### 4.6 Depo düzeni (önerilen)

```
godbless/
  src/Godbless/            C# çekirdek (WinForms + WebView2)
  src/Godbless.Tests/      xUnit
  ui/                      Svelte + TS + Tailwind (Vite); derleme çıktısı çekirdeğe kopyalanır
  docs/superpowers/specs/  tasarım belgeleri
  docs/olcumler.md         faz sonu performans ölçümleri
  spike/                   ölçüm denemesi (bulgular ve örnekler kalır, kod atılır)
```

### 4.7 Kod kuralları

- Kod tanımlayıcıları **İngilizce**; yorumlar ve arayüz metinleri **Türkçe**.
- Commit mesajları Türkçe, ASCII karakterle; Co-Authored-By satırı yok; push'u kullanıcı yapar.

---

## 5. Kabuk

### 5.1 Pencerenin iki hali

- **Şerit:** Seçili ekranın seçili kenarına **AppBar** olarak yapışır; Windows o alanı ayırır, büyütülen pencereler kalan alana sığar. Varsayılan: yan ekranın **sağ** kenarı (ana ekrana bitişik, en az göz/baş hareketi), genişlik 400 px (ölçekten bağımsız mantıksal piksel; 320–560 arası ayarlanabilir).
- **Tam:** Seçili ekranın çalışma alanını kaplayan çerçevesiz pencere; **arka katman** gibi davranır: diğer pencereler üstüne açılır, tıklamak paneli öne getirmez. Öne getirmek: tepsi menüsü veya kısayol.
- Görev çubuğunda düğme yok (`WS_EX_TOOLWINDOW`); sistem tepsisinde ikon.
- Windows Gezgini yeniden başlarsa (`TaskbarCreated` mesajı) AppBar kaydı yenilenir.
- Ekran başına DPI farkındalığı (Per-Monitor v2); panel her ekranda o ekranın ölçeğiyle çizilir.

### 5.2 Odak çalmama

- Pencere `WS_EX_NOACTIVATE`, `ShowWithoutActivation`, `WM_MOUSEACTIVATE → MA_NOACTIVATE` ile açılır. Denemede 30+ tıklamada ön plan hiç değişmedi.
- Klavye gerektiren alanlar (Faz 2 kartları, ayarlar, tema editörü) odaklanınca arayüz `shell.keyboard {want:true}` gönderir; çekirdek pencereyi geçici olarak etkinleştirir, alan bırakılınca eski hâline döner. Oyun profilinde klavye gerektiren alan yoktur.
- Gösterme/gizleme her zaman `SW_SHOWNOACTIVATE` / `SW_HIDE` ile yapılır.

### 5.3 Ekran seçimi

- Ekran **profilin** bir özelliğidir; cihaz kimliğiyle saklanır (sıra numarasıyla değil).
- Değiştirmenin iki yolu (aynı ayarı yazar): profil ayarlarında **ekran seçici** + "Ekranları tanı" (her ekranda büyük numara); düzenle modunda paneli tutamacından **sürükleyip bırakma**.
- Kural: panel **kendi kendine asla başka ekrana geçmez.** Seçili ekran yoksa panel gizlenir, tepside "Panel gizli: ekran bağlı değil" yazar; ekran geri gelince panel de döner. Kullanıcının elle seçimi (ana ekran dahil) her zaman geçerlidir.

### 5.4 Profiller

Profil alanları: `name`, `perfMode` (`game | normal`), `layout` (`strip | full`), `screenId`, `edge`, `width`, `modules` (sıra + boyut: küçük/orta/büyük), `themeId` (isteğe bağlı, F2).

- Hazır profiller: **Oyun** (şerit, oyun modu, yan ekran sağ kenar: saat, bildirimler, medya; F2'de sistem) ve **Çalışma** (tam ekran, normal mod, tüm modüller).
- Düzenleme: düzenle modunda sürükle-bırak ve boyut seçimi; sadece normal modda.
- Geçiş: tepsi menüsü, panel köşesindeki profil seçici, kısayol, otomatik kural.

### 5.5 Kısayol tuşları (değiştirilebilir)

| Kısayol | Eylem | Faz |
|---|---|---|
| Ctrl+Alt+H | Gizli modu aç/kapat | 1 |
| Ctrl+Alt+P | Sıradaki profile geç | 1 |
| Ctrl+Alt+G | Paneli öne getir (tam modda) | 1 |
| Ctrl+Alt+N | Hızlı not | 2 |

Kayıt başarısızsa (başka program kullanıyor) ayarlarda gösterilir.

### 5.6 Tam ekran oyun algılama ve otomatik profil

Ölçüm denemesi #4'e dayanır.

- **Oyun başladı:** `SHQueryUserNotificationState` = `RUNNING_D3D_FULL_SCREEN`, **veya** (`BUSY` **ve** öndeki pencere bulunduğu ekranı tamamen kaplıyor **ve** süreç istisna listesinde değil). Algılama yalnızca panelin bulunmadığı ekranlar için değil, **tüm ekranlar** için yapılır ama otomatik geçiş sadece oyun **ana ekrandaysa** tetiklenir.
- Girişte oyunun süreç adı hatırlanır. **Oyun bitti:** durum `ACCEPTS_NOTIFICATIONS`'a döndükten 5 sn sonra veya oyun süreci kapandığında. Pencereli oyunlarda Alt-Tab sırasında `BUSY` sürdüğü için panel Oyun profilinde kalır.
- Otomatik geçiş Oyun profiline yapılır; çıkışta önceki profile dönülür.
- **İstisna listesi** (varsayılan dolu, düzenlenebilir): `opera`, `chrome`, `msedge`, `firefox`, `brave`, `vlc`, `mpv`, `mpc-hc64`, `explorer`. Gerekçe: tam ekran YouTube, pencereli bir oyunla aynı görünüyor (ölçüldü).
- Tepside "Otomatik geçişi duraklat".

### 5.7 Performans modu yöneticisi

Oyun modunda:

- Sistem/ağ örnekleme hızları düşer (bkz. 3.3); görünmeyen modüllerin verisi toplanmaz (bildirimler hariç).
- Çekirdek ve WebView2 süreçleri (`GetProcessInfos`) **düşük öncelik** + Windows **verimlilik modu (EcoQoS)**.
- WebView2 `MemoryUsageTargetLevel = Low`.
- Arayüz kökünde `game-mode` sınıfı: tüm animasyon ve geçişler kapalı; medya ilerleme çubuğu durur.

---

## 6. Bildirim motoru

### 6.1 Okuma (C#)

- `UserNotificationListener` ile **1 sn aralıklı yoklama**; `NotificationChanged` olayı paketsiz uygulamada çalışmıyor (`0x80070490`, ölçüldü).
- Fark alma: yeni id → `added`, kaybolan id → `removed`; bir turun tüm değişiklikleri tek `notifications.tick` mesajıyla gider.
- godbless'in kendi bildirimleri (varsa) filtrelenir. Zamanlayıcı bitişi Windows bildirimi olarak gösterilmez.
- `AppInfo` okunamayan bildirimler "Bilinmeyen uygulama" olarak işlenir.

### 6.2 Çözümleyiciler (TS)

Girdi: `texts[]`. Çıktı: `{ conversation, sender, text, isGroup, isReply, mention }`. Önce görünmez yön karakterleri (U+200E, U+2068, U+2069 vb.) işaret olarak kullanılır, sonra metinden atılır.

| Uygulama / tür | Kural |
|---|---|
| WhatsApp özel | `texts[0]` = gönderen = sohbet; `texts[1]` = mesaj |
| WhatsApp grup | `texts[1]` içinde `İsim` + U+200E + `: ` öneki varsa grup; `texts[0]` = grup adı |
| WhatsApp yanıt | `Size yanıt verdi: ` / `replied to you: ` öneki atılır, `isReply = true` |
| WhatsApp medya | `Çıkartma`, `Fotoğraf`, `Video`, `Sticker`, `Photo` … yer tutucuları olduğu gibi gösterilir |
| Discord özel | `texts[0]` = kullanıcı = sohbet; `texts[1]` = mesaj |
| Discord sunucu | `texts[0]` = `⁨gönderen⁩ (⁨#kanal⁩, ⁨Sunucu⁩)`; sohbet = `Sunucu #kanal`; `⁨@Ad⁩` etiketleri `mention` |
| Genel (diğer) | `texts[0]` = sohbet, kalan satırlar birleşik = mesaj |

Türkçe ve İngilizce kalıplar tanınır; tanınmayan kalıpta metin olduğu gibi gösterilir. Test girdileri: `ui/src/lib/notifications/fixtures/bildirimler.json`.

### 6.3 Gruplama ve sayaç

- **Kart anahtarı:** `(uygulama, sohbet)`.
- **Sayaç** `added` olaylarından hesaplanır (WhatsApp merkezde sohbet başına tek bildirim tutar).
- **Yer değiştirme:** aynı turda aynı kart için hem ekleme hem silme → kart kalır, sayaç artar.
- **Okundu:** bir kartın bildirimleri, aynı turda o karta ekleme olmadan silinirse → kart düşer.
- Kartta: sohbet adı, uygulama ikonu (soluk), sayaç, son mesajın önizlemesi (grupta `Gönderen: mesaj`), bekleme süresi.

### 6.4 Bekleme süresi

Cevaplanmamış **ilk** mesajın zamanından itibaren sayılır.

| Süre | Görünüm |
|---|---|
| 0–30 dk | Normal |
| 30 dk – 3 sa | Uyarı rengi ("unutma") |
| 3 sa üstü | Soluk, "Eski" bölümüne iner |
| 24 sa üstü | Kart kendiliğinden düşer |

Eşikler ayarlanabilir.

### 6.5 Öncelik ve sıralama

- Seviyeler: **Önemli** (her zaman en üstte, önemli rengiyle sol kenar çizgisi; oyun şeridinde yer kalmasa bile gösterilir), **Normal**, **Sessiz** (önizleme yok; hepsi tek satır: "Sessiz: 3 sohbet · 27 mesaj").
- Kurallar kart üzerinden konur: sağ tık → "Önemli yap" / "Sessize al" / "Normale döndür". Kural anahtarı `(uygulama, sohbet)`.
- **Anahtar kelime kuralı:** mesajda listedeki bir kelime veya etiket geçerse kart o an Önemli'ye çıkar. Varsayılan liste ilk açılışta kullanıcıya sorulur (ör. adı, `@Ömer`).
- Sıralama: önce öncelik, aynı seviyede son hareketin yeniliği.

### 6.6 Listeden düşme

1. Karta tıklayınca: uygulama öne getirilir (`app.focus`) ve kart düşer.
2. Elle kapatma (×).
3. Uygulama kendi bildirimini silince (okundu kuralı, 6.3).
4. 24 saat sınırı.

### 6.7 Erteleme (Faz 1)

- Seçenekler: 15 dk, 1 sa, akşam (bugün 19:00; geçtiyse yarın 19:00; saat ayarlanabilir), özel saat.
- Ertelenen kart gizlenir; süre dolunca "hatırlatma" işaretiyle en üste döner.
- Ertelemeler `snoozes` anahtarında saklanır; **mesaj metni saklanmaz**, yalnızca `uygulama · sohbet · zaman`.
- Hatırlatma motoru: tek zamanlayıcı kuyruğu (en yakın zamana kurulur); panel kapalıyken geçen ertelemeler açılışta hemen gösterilir.

### 6.8 Gizli mod

- Ctrl+Alt+H veya tepsi menüsü. Açıkken tüm mesaj önizlemeleri gizlenir ("•••"); sohbet adları ve sayaçlar görünür.
- Durum diske yazılmaz; panel her açılışta gizli mod kapalı başlar.

### 6.9 Yeniden başlatma ve gizlilik

- Panel yeniden başlayınca kartlar bildirim merkezinden yeniden kurulur. **Bilinen sınır:** WhatsApp kartlarının sayacı 1'den başlar (merkezde son mesaj var).
- Mesaj içeriği **asla** diske veya kayıt dosyalarına yazılmaz.

---

## 7. Diğer modüller

| Modül | Şeritte | Tam ekranda | Kaynak | Güncelleme (oyun / normal) | Faz |
|---|---|---|---|---|---|
| Medya | Parça · sanatçı + oynat/duraklat | Kapak, ilerleme, önceki/sonraki, kaynak uygulama; birden çok oturumda seçici | GSMTC | Olay geldikçe; ilerleme oyun modunda durur | 1 |
| Saat | SS:DD | Saat + tarih | — | Dakikada bir; saniye yok | 1 |
| Sistem | CPU yükü, GPU sıcaklığı, RAM için renk noktaları | Sayılar, son 5 dk küçük grafikler (normal mod), açık kalma süresi, eşik uyarıları | Performans sayaçları, NVML | 2 sn / 1 sn; en çok kaynak kullanan 3 işlem sadece eşik aşılınca, 5 sn'de bir | 2 |
| Ağ | Ping | Modem ve internet ping'i, indirme/yükleme hızı | ICMP, arayüz sayaçları | Ping 10 / 5 sn; hız 2 / 1 sn | 2 |
| Kartlar | Görünmez | Yapışkan notlar + Bugün / Sırada / Bitti | `cards` | Değişince | 2 |
| Zamanlayıcı | Çalışan sayaç | Hazır süreler, pomodoro 25/5 | Hatırlatma motoru | Sayaç çalışırken 1 sn | 2 |
| Ses | Çıkış cihazı + mikrofon durumu | Cihaz değiştirme, uygulama sesi, mikrofonu kapatma | Core Audio | Değişince | 3 |
| Kısayollar | — | Düğme ızgarası | `settings` | — | 3 |

Notlar:

- **Medya:** tıklanınca kaynak uygulama öne gelir. Kapak yalnızca parça değişince okunur ve küçültülür.
- **Sistem eşikleri (varsayılan, ayarlanabilir):** GPU ≥ 83 °C; CPU yükü ≥ %90 (10 sn boyunca); RAM ≥ %90. Eşik aşılınca değer uyarı rengine döner; tam modda en çok kaynak kullanan 3 işlem görünür.
- **Ağ:** "internet yok" durumunda sorunun modemde mi dışarıda mı olduğu iki ping'den anlaşılır (varsayılan: varsayılan ağ geçidi + 1.1.1.1).
- **Kartlar:** model `{ id, text, color, column?: today | next | done, remindAt? }`; sütunsuz kart yapışkan nottur. "Bitti" sütunu 7 günden eskileri arşivler. Hızlı not kutusu panelin bulunduğu ekranda açılır ve klavye için odak alır (oyunda bu kabul edildi).
- **Zamanlayıcı:** bitince kart vurgulanır, isteğe bağlı kısa ses; Windows bildirimi yok.
- **Ses:** varsayılan cihazı değiştirmek belgelenmemiş bir Windows arayüzü gerektirir (SoundSwitch/EarTrumpet de kullanıyor); Windows güncellemesiyle bozulabilir — Faz 3'te olmasının bir nedeni.

### 7.1 PhoneBox'tan alınanlar (2026-11-08)

[PhoneBox](https://github.com/ersinkoc/phonebox) (MIT) eski bir Android telefonu masaüstü paneline çeviren, .NET 10 ajanlı bir proje. Windows bildirimlerini okumaz; sistem, medya, ses, kısayol ve Claude Code tarafında kodu uyarlanabilir. Kod alındığında `THIRD-PARTY-NOTICES.md`'ye MIT telif notu eklenir. Onların barındırma yapısı (`BackgroundService`, HTTP + SSE) bize uymadığı için doğrudan kopya değil uyarlama yapılır.

**Faz 1 (Görev 8, medya):** Spotify kapağı geç verdiği için kapak gelene kadar en fazla 8 deneme; çalma konumu `LastUpdatedTime`'dan geçen süre eklenerek hesaplanır (boş tarihe karşı yıl > 2000 koruması); oturum yokken oynat/duraklat medya tuşuna düşer (kayıtlı olmayan oynatıcıyı uyandırır); medya yöneticisi hata verirse yeniden istenir.

**Faz 2 teknikleri:** CPU yükü `GetSystemTimes` farkıyla, RAM `GlobalMemoryStatusEx` ile; ağ hızında sanal bağdaştırıcılar (Hyper-V, vEthernet, WSL, VMware, TAP, Bluetooth) dışarıda, hız ölçülen gerçek süreyle; en çok kaynak kullanan işlemler yalnızca ekranda istenirken örneklenir; ping'te son 5 dk ortalaması ve kayıp yüzdesi.

**Faz 3 teknikleri:** ses için NuGet'siz COM (`IMMDeviceEnumerator`, `IAudioEndpointVolume`), varsayılan cihazın 10 sn'de bir yeniden alınması; kısayol makroları (tuş, yazı, bekleme, başka kısayol; iç içe derinlik ≤ 3, bekleme ≤ 10 sn) ve yerleşik eylemler (kilitle, **ekranı kapat**, sessize al).

**Yayında göstergesi (F2):** `HKCU\Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone` ve `\webcam`; bir uygulama `LastUsedTimeStop == 0` ve `LastUsedTimeStart > 0` ise kullanıyordur. Masaüstü uygulamaları `NonPackaged` altında yol adıyla durur; yalnızca o isimde çalışan bir süreç varsa sayılır. Mağaza uygulamaları için son 12 saat sınırı (çöken uygulamanın kalıntısı). 2 sn yoklama; normal modda görünür, oyun modunda yalnızca durum değişince.

**Claude Code oturumları (F2):** `%USERPROFILE%\.claude\sessions\*.json` — Claude Code'un oturum başına kendisinin yazdığı durum dosyaları (bu bilgisayarda var olduğu 2026-11-08'de doğrulandı; alanlar arasında `pid`, `cwd`, `name`, `status`, `statusUpdatedAt`). Yalnızca bu alanlar okunur, konuşma dökümleri açılmaz; `pid` yaşamıyorsa oturum yok sayılır. Bekleyen oturum bir "bekleyenler" kartı olur: "Claude Code · <proje> · cevap bekliyor" ve bekleme süresi; oturum yeniden çalışınca kart düşer. Bu dosyalar Claude Code'un iç biçimidir; değişirse modül sessizce "veri yok" der.

**`godbless notify` (F2):** `godbless.exe notify --title "…" --text "…" [--app "…"]`. Uygulama zaten açıksa ikinci süreç mesajı yalnız geçerli kullanıcıya açık `\\.\pipe\godbless` kanalından gönderip çıkar; panel bunu "Yerel" uygulamalı bir kart olarak gösterir (düz metin, uzunluk sınırlı). Claude Code'un `Notification` / `Stop` hook'ları ve derleme betikleri bununla panele haber verebilir.

---

## 8. Görsel dil ve tema

### 8.1 Değişmez kurallar

- **TN panel:** yüzeyler arası belirgin ton adımları; gövde yazısı ≥ 13 px, önemli bilgi ≥ 15 px; anlam yalnız renkle verilmez (kenar çizgisi, ikon, konum).
- **Renk = anlam:** doygun renk yalnızca Önemli kart, bekleme uyarısı ve eşik aşımı için. Uygulama renkleri (WhatsApp yeşili vb.) yok; uygulamalar soluk ikonla ayırt edilir. Hata mesajları da kırmızı kullanmaz.
- **Tablo rakamları** (`font-variant-numeric: tabular-nums`): değişen sayılar titremez.
- **Sadece koyu tema.**
- **Fontlar uygulamaya gömülü** (CSP gereği internetten yüklenmez): Inter, JetBrains Mono, Space Grotesk, Instrument Serif (hepsi OFL). Türkçe karakter desteği zorunlu.

### 8.2 Tema modeli

- **İskelet** (hazır gelir): metin/sayı/saat fontları, köşe yuvarlaklığı, kart stili (dolu / çerçeveli / çıplak), çerçeve kalınlığı, saat boyutu, harf aralığı, sıkılık.
- **8 renk rolü** (kullanıcı değiştirir, F2): zemin, kart, metin, soluk metin, önemli, uyarı, iyi, vurgu. Çerçeve, üzerine gelme, ayırıcı gibi ara tonlar bu rollerden türetilir (`color-mix`).
- Tema = ~20 CSS değişkeni; değiştirmek tek seferlik stil hesaplaması, boştayken maliyetsiz.

### 8.3 Hazır iskeletler

| | Sakin (A, varsayılan) | Kokpit (B) | Sıcak (C) |
|---|---|---|---|
| Metin fontu | Inter | Space Grotesk | Inter |
| Sayı fontu | Inter (tablo rakamı) | JetBrains Mono | Inter (tablo rakamı) |
| Saat fontu | Inter | JetBrains Mono | Instrument Serif |
| Kart | Dolu, köşe 10 px | Çerçeveli 1 px, köşe 3 px | Dolu, köşe 16 px |
| Zemin / kart | #121417 / #1D2025 | #07090A / #07090A | #1B1916 / #24211D |
| Metin / soluk | #E9EBEE / #8F96A0 | #E3EAEE / #6F7E86 | #F1E9DC / #A3998A |
| Önemli / uyarı | #FF6B6B / #F0B44C | #FF4D4D / #FFB020 | #E8705A / #E0A458 |
| İyi | #5FD38D | #3DDC97 | #9CC98A |
| Vurgu | #7AA2F7 | #4FD1E8 | #8FA9C9 |

TN panelde göz kontrolü: **A en okunaklı** (ölçüldü).

### 8.4 Tema editörü (Faz 2)

- Canlı kontrast kontrolü (karta göre): metin ≥ 4.5:1, soluk metin / önemli / uyarı ≥ 3:1. Eşik altında uyarı gösterilir, engellenmez.
- Önemli ve uyarı renkleri birbirine çok yakınsa ayrıca uyarı.
- Kayıtlı temalar sınırsız; tek dosya olarak dışa/içe aktarma; profil başına tema seçimi isteğe bağlı.
- Editör yalnızca normal modda açılır.

---

## 9. Güvenlik ve gizlilik

- Uygulama normal kullanıcı yetkisiyle çalışır; yönetici gerektiren bileşen yok.
- Arayüz yerel klasörden sanal ana bilgisayar eşlemesiyle yüklenir (`SetVirtualHostNameToFolderMapping`). Dış adreslere gezinme ve yeni pencere açma engellenir. Geliştirici araçları sürüm derlemesinde kapalı.
- **CSP:** `default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; connect-src 'none'`.
- Mesaj metni her zaman düz metin olarak basılır; Svelte'te `{@html}` **yasak** (lint kuralıyla).
- Köprü komutları beyaz listeli ve şemalı (4.5); serbest yol/komut çalıştıran komut yok; kısayol paneli yalnızca kayıtlı kısayolları kimlikle çalıştırır.
- Mesaj içeriği diske ve kayıt dosyalarına yazılmaz. Kayıt dosyaları: `%APPDATA%\godbless\logs`, dönüşümlü, en fazla 3 × 5 MB.

---

## 10. Hata durumları

İlke: her modül bağımsız bozulur; hata mesajları sakin (soluk ikon + tek satır + gerekirse "Çöz"), kırmızı kullanılmaz.

| Durum | Davranış |
|---|---|
| Bildirim erişim izni kapalı | Modülde uyarı; "Çöz" Windows gizlilik ayarını açar |
| Bir uygulamanın bildirimleri kapalı / WhatsApp önizlemesi kapalı | Ayarlarda kurulum kontrol listesi (uygulama başına Windows bildirim ayarı); sadece "Yeni mesaj" gelirse bir kez ipucu |
| GPU verisi okunamıyor (NVML yok / sürücü güncelleniyor) | Sadece GPU değerleri "—"; artan aralıklarla yeniden deneme |
| Çalan medya yok | "Çalan bir şey yok"; şeritte küçülür |
| Seçili ekran bağlı değil | Panel gizlenir, tepside bilgi; ekran gelince döner |
| Windows Gezgini yeniden başladı | AppBar kaydı yenilenir |
| Uykudan uyanma | Tüm adaptörler yeniden bağlanır, yerleşim yeniden doğrulanır |
| WebView2 çöktü (`ProcessFailed`) | Arayüz otomatik yeniden yüklenir; durum merkezden ve diskten geri gelir; 1 dk'da 3 çöküşte durur, tepside uyarı |
| Çekirdek çöktü | Kayda yazılır, uygulama kendini bir kez yeniden başlatır |
| Ayar dosyası bozuk | Atomik yazma (geçici dosya + yeniden adlandırma) ve her kayıtta `.bak`; bozuksa son sağlam yedeğe dönülür, kullanıcıya bildirilir |
| Kısayol çakışması | Ayarlarda gösterilir |
| Oyun algılama yanıldı | İstisna listesi + "Otomatik geçişi duraklat" |
| Bilinmeyen bildirim formatı | Genel çözümleyici |

---

## 11. Test ve doğrulama

### 11.1 Faz 1 öncesi açık ölçümler

1. **Kare süreleri (deneme #5):** 2026-10-26'da kullanıcı kararıyla **ölçülmedi**. 3.3'teki 1% low hedefi bir kabul ölçütü değil, takip edilecek bir hedef olarak kalır; oyunda takılma fark edilirse 5.7 ve 3.3 gözden geçirilir.
2. **Oyun içi tık (deneme #6):** Faz 1'in elle test listesinde gerçek panelle doğrulanır (CS2 öndeyken panele tıklama; ön plan cs2 kalmalı).

### 11.2 Faz 1 içinde doğrulanacak riskler

- **İlk gösterim odak çalmamalı:** Windows, bir uygulamanın ilk `ShowWindow` çağrısında başlatan sürecin verdiği gösterim biçimini kullanabiliyor. Başlangıç kaydından, kısayoldan ve Gezgin'den açılışta panelin oyunun odağını çalmadığı test edilir.
- **EcoQoS / düşük önceliğin** WebView2 alt süreçlerinde etkisi ölçülür.

### 11.3 Otomatik testler

- **Vitest (çoğunluk):** çözümleyiciler (girdi: `ui/src/lib/notifications/fixtures/bildirimler.json`), gruplama, yer değiştirme/okundu kuralları (olay dizileri), bekleme eşikleri, 24 sa kuralı, erteleme (sahte zaman), öncelik/anahtar kelime, oyun algılama durum makinesi ve 5 sn bekleme, profil uygulama.
- **xUnit:** köprü şeması ve beyaz liste (bilinmeyen komut reddi), atomik yazma ve yedekten dönüş.
- **Güvenlik:** `<img src=x onerror=…>` içeren mesaj düz metin görünmeli; köprü serbest yol çalıştırma isteğini reddetmeli.

### 11.4 Performans ölçümleri (her faz sonunda)

Betikle: oyun ve normal modda 10'ar dk boştaki CPU, toplam özel bellek, CS2 kare süreleri (panel gizli/görünür). Sonuçlar `docs/olcumler.md`'ye yazılır.

### 11.5 Elle test listesi (her faz sonunda)

Monitör kablosunu çıkarıp takma, Windows Gezgini'ni yeniden başlatma, uyku/uyanma, ekran ölçeğini değiştirme, Görev Yöneticisi'nden WebView2 sürecini sonlandırma, oyun içi tık, YouTube tam ekran (yanlış pozitif yok).

---

## 12. Bilinen sınırlar

- Tıklayınca belirli sohbete gidilemez; uygulama öne gelir.
- Yeniden başlatmadan sonra WhatsApp kart sayacı 1'den başlar.
- Uygulama Windows bildirimi üretmezse (sohbet açıkken, bildirimler kapalıyken) panel de görmez.
- Discord'un kendi sustur durumu görünmez (F2'deki yayında göstergesi mikrofonu Discord'un kullanıp kullanmadığını gösterir).
- Varsayılan ses cihazı değiştirme belgelenmemiş API'ye dayanır (F3).

---

## 13. Karar günlüğü

| Tarih | Karar |
|---|---|
| 2026-10-20 | Değer önerisi "akış değil durum"; seçilenler: gruplama, bekleme süresi, öncelik, oyun senaryosu, erteleme |
| 2026-10-20 | Yerleşim: kenara yapışık tek panel + profiller (yüzen pencereler reddedildi) |
| 2026-10-26 | Performans birinci öncelik; oyun / normal modları |
| 2026-10-26 | Teknoloji: C# çekirdek + WebView2 + Svelte (tasarım güzelliği için RAM'den feragat) |
| 2026-10-26 | Ekran profil başına; panel ana ekrana da alınabilir; kendi kendine asla ekran değiştirmez |
| 2026-10-26 | Faz dağılımı: F1 kabuk + bildirim + medya + saat; F2 sistem + ağ + kartlar + zamanlayıcı + tema editörü; F3 ses + kısayollar |
| 2026-10-26 | Erteleme ve gizli mod Faz 1'de |
| 2026-10-26 | Görsel dil: A (Sakin) varsayılan; iskelet + 8 renk rolü tema sistemi |
| 2026-10-26 | Paketsiz uygulama + 1 sn yoklama (ölçüldü) |
| 2026-10-26 | CPU sıcaklığı kapsam dışı (FACEIT/PawnIO riski); yönetici yetkili yardımcı kaldırıldı |
| 2026-10-26 | Proje adı: godbless |
| 2026-10-26 | Kare süresi ölçümü kullanıcı kararıyla yapılmadı |
| 2026-11-08 | PhoneBox incelemesi: F2'ye yayında göstergesi, Claude Code oturumları, `godbless notify`; "ileride"ye otomasyon kuralları ve ICS takvim; kota ve panelden izin onayı kapsam dışı; PhoneBox kodu MIT notuyla uyarlanabilir |
