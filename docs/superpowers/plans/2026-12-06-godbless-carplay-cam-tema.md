# CarPlay ve Cam Temaları Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** İki yeni tema (CarPlay, Cam), uygulama içinden seçilen özel arka plan ve CarPlay tarzı kısayol simgeleri (özel PNG/JPG simge dahil).

**Architecture:**
- Görüntü işleme iki katmanlı:
  - Saf hesaplar `Godbless.Core/Imaging`'de: boyut sığdırma, BGRA kutu bulanıklığı, ortalama parlaklık, dosya kuralları. Testli, net10.0.
  - GDI+ çözme ve kodlama ince bir katman olarak uygulamada (`Godbless/Imaging`).
- Arka plan ve simgeler arayüze data URL olarak gider (CSP `img-src data:` zaten izinli). Arayüz yol görmez.
- Cam efekti, önceden bulanıklaştırılmış kopyayla taklit edilir (`background-attachment: fixed`). `backdrop-filter` kullanılmaz.

**Tech Stack:** C# .NET 10 WinForms (System.Drawing), Svelte 5 + TypeScript, Vitest, xUnit, @fontsource/inter.

**Spec:** `docs/superpowers/specs/2026-12-06-godbless-carplay-cam-tema-design.md`

## Global Constraints

- Köprü komutları yol almaz; dosyalar yalnızca çekirdeğin açtığı Windows dosya seçicisiyle gelir (spec 9).
- Orijinal dosya yolu saklanmaz ve günlüğe yazılmaz.
- Arka plan: jpg/jpeg/png/bmp, en fazla 30 MB.
  - Kayıt: `data\background.jpg` (uzun kenar ≤ 2560, kalite 85).
  - Bulanık kopya: `data\background-blur.jpg` (1/8 boyut).
- Simge: png/jpg/jpeg, en fazla 5 MB. Kayıt: `data\shortcut-icons\<id>.png`, 128×128 içine sığdırılır, saydamlık korunur.
- `backgroundDim` 0–70, varsayılan 35. `backgroundOn` varsayılan true.
- İskelet kimlikleri `carplay` ve `cam`. Ortak değerler:
  - `--radius: 22px`, `--border-width: 0px`, `--clock-size: 52px`.
  - Font Inter; rakam ve saat 700.
- Renkler:

  | Rol | CarPlay | Cam |
  |---|---|---|
  | bg | `#000000` | `#0B0D12` |
  | card | `#1C1C1E` | `#FFFFFF` (cam katmanında %10) |
  | text | `#FFFFFF` | `#FFFFFF` |
  | muted | `#8E8E93` | `#C7CBD1` |
  | important | `#FF453A` | `#FF453A` |
  | warn | `#FFD60A` | `#FFD60A` |
  | ok | `#30D158` | `#30D158` |
  | accent | `#0A84FF` | `#64D2FF` |

- Simge önceliği: özel simge, sonra uygulama logosu, sonra sembol.
- Yazım kuralları:
  - Kod tanımlayıcıları İngilizce; yorumlar ASCII Türkçe; arayüz metni Türkçe.
  - Commit mesajı ASCII Türkçe, imza satırı yok, push yok.
  - `{@html}` yok.
  - Testte genel tuş basışı yok.

## Review Focus

1. **Seçici iptal edildiğinde ya da dosya bozuksa** (yanlış uzantılı, kesik JPEG) mevcut arka plan veya simge değişmemeli ve uygulama çökmemeli. Test: Task 2'deki `Decode_failure_keeps_previous_background`.
2. **Çok uzun ya da çok dar görsel** (ör. 10000×50): sığdırma hiçbir kenarı 0 yapmamalı. Test: Task 1'deki `Fit_never_returns_zero_side`.
3. **Kısayol silindiğinde** simge dosyası da silinmeli. Gruba eklenen üye, kaynağın simgesini kopyalamaz. Test: Task 3'teki `Removing_shortcut_deletes_icon_file`.
4. **Eski ayar dosyasında** `backgroundDim` yoksa ya da aralık dışındaysa 35'e ya da sınıra düşmeli. Test: Task 4'teki `background_settings_are_clamped`.
5. **Arka plan kaldırılınca** cam kartlar düz `color-mix` zemine dönmeli, boş `url()` kalmamalı. Test: Task 5'teki `cam_cards_fall_back_without_background`.

---

### Task 1: Saf görüntü hesapları (Core)

**Files:**
- Create: `src/Godbless.Core/Imaging/ImageMath.cs`
- Test: `src/Godbless.Tests/Imaging/ImageMathTests.cs`

**Interfaces:**
- Produces:
  - `static (int W, int H) ImageMath.Fit(int w, int h, int maxLongSide)`: oranı korur, büyütmez, kenar ≥ 1.
  - `static void ImageMath.BoxBlur(byte[] bgra, int w, int h, int radius)`: yerinde, iki geçişli (yatay ve dikey), kenarlarda kırpar.
  - `static double ImageMath.AverageLuminance(byte[] bgra)`: 0..1, sRGB ağırlıkları 0.2126/0.7152/0.0722.
  - `static bool ImageRules.IsBackgroundFile(string path, long bytes)` ve `IsIconFile(string path, long bytes)`: uzantı ve boyut sınırları (Global Constraints).

- [ ] **Step 1: Testleri yaz.**
  - `Fit_keeps_ratio_and_never_upscales`: `Fit(5120,2880,2560)==(2560,1440)` ve `Fit(800,600,2560)==(800,600)`.
  - `Fit_never_returns_zero_side`: `Fit(10000,50,2560)==(2560,1)`.
  - `BoxBlur_spreads_single_white_pixel`: 5×5 siyah, ortası beyaz, r=1. Sonra merkez < 255, komşu > 0, köşe (0,0) == 0.
  - `AverageLuminance_of_black_and_white`: 0 ve 1.
  - `Rules_accept_only_allowed_types_and_sizes`:
    - `IsBackgroundFile("a.webp",1)` false; `("a.JPG",30*1024*1024)` true; `("a.jpg",30*1024*1024+1)` false.
    - `IsIconFile("a.png",5*1024*1024+1)` false.
- [ ] **Step 2:** `dotnet test src/Godbless.Tests --filter ImageMath` çalıştır. Beklenen: derleme hatası (tip yok).
- [ ] **Step 3:** `ImageMath` ve `ImageRules`'u yaz.
- [ ] **Step 4:** Aynı komutu çalıştır. Beklenen: PASS.
- [ ] **Step 5:** Commit: `Gorsel hesaplari: sigdirma, bulaniklik, parlaklik`.

### Task 2: Arka plan servisi (uygulama) ve köprü

**Files:**
- Create: `src/Godbless/Imaging/GdiImage.cs`
  - `static (byte[] Bgra, int W, int H)? Decode(string path, int maxLongSide)`
  - `static byte[] EncodeJpeg(byte[] bgra, int w, int h, int quality)`
  - `static byte[] EncodePng(byte[] bgra, int w, int h)`
  - `Decode`, `Image.FromStream` ile çözer, `Fit` ile küçültür (HighQualityBicubic). Hata olursa null döner.
- Create: `src/Godbless/Theme/BackgroundService.cs`
- Modify:
  - `src/Godbless.Core/Bridge/Commands.cs`: `ThemePickBackgroundCommand()`, `ThemeClearBackgroundCommand()` (argümansız, `IsValid()=>true`).
  - `src/Godbless.Core/Bridge/Events.cs`: `ThemeBackgroundEvent(string? Image, string? Blurred, double Luminance)`.
  - `src/Godbless/AppHost.cs`: kayıt; `UiReady`'de gönder.
- Test: `src/Godbless.Tests/Imaging/BackgroundFilesTests.cs` (yalnızca Core'daki `BackgroundFiles` için).

**Interfaces:**
- Consumes: Task 1.
- Produces:
  - Olay `"theme.background"`: `{image, blurred, luminance}`. Arka plan yoksa `image` null.
  - Saf yardımcı `Godbless.Core/Imaging/BackgroundFiles.cs`: `const string Image="background.jpg", Blurred="background-blur.jpg"` ve `static string ToDataUrl(byte[] jpeg)`.
- **Servisin davranışı:**
  - `Pick()`: STA'da (dosya seçici arayüz iş parçacığında) dosyayı seçtirir.
  - Çözme ve işleme `Task.Run`'da yapılır:
    1. Önce `.tmp` dosyalarına yazar, sonra `File.Move(overwrite:true)` ile yerine koyar.
    2. Bulanık kopya: 1/8 boyuta küçültür, `BoxBlur` r=6 iki kez uygular.
    3. Olayı gönderir.
  - Çözme başarısızsa eski dosyalara dokunmaz ve `Warn("Arka plan gorseli okunamadi")` yazar.
  - `Clear()` iki dosyayı siler ve null olay gönderir.

- [ ] **Step 1: Testleri yaz.**
  - `Data_url_has_jpeg_prefix`.
  - `Background_commands_take_no_arguments`: JSON `{"path":"C:/x"}` ile `CommandRouter` çözmesi reddedilir. Mevcut `UnmappedMemberHandling.Disallow` testi örüntüsünü kullan.
  - `Decode_failure_keeps_previous_background`: servis mantığı `BackgroundStore` olarak Core'a alınır: `Replace(byte[] image, byte[] blurred)` ve `Remove()`, `JsonStore`'a benzer şekilde atomik yazar. Test, bozuk girişte `Replace` çağrılmadığını değil, `Replace` yarıda istisna atarsa eski dosyaların kaldığını doğrular. Yazma sırası: önce iki `.tmp` dosyası, sonra iki taşıma.
- [ ] **Step 2:** Testleri çalıştır. Beklenen: FAIL.
- [ ] **Step 3:** `BackgroundFiles`, `BackgroundStore`, `GdiImage`, `BackgroundService` ve komut/olay kayıtlarını yaz.
- [ ] **Step 4:** `dotnet test src/Godbless.Tests` ve `dotnet build src/Godbless` çalıştır. Beklenen: PASS, 0 uyarı.
- [ ] **Step 5:** Commit: `Ozel arka plan: secme, kucultme, bulanik kopya`.

### Task 3: Kısayol özel simgesi (çekirdek)

**Files:**
- Modify:
  - `src/Godbless.Core/Shortcuts/Shortcuts.cs`: `ShortcutView`'a `string? Icon = null` eklenir.
  - `src/Godbless/Shortcuts/ShortcutService.cs`
  - `src/Godbless.Core/Bridge/Commands.cs`: `ShortcutsPickIconCommand(string Id)` ve `ShortcutsClearIconCommand(string Id)`, ikisi de `ShortcutIdCommand.IdPattern`.
  - `src/Godbless/AppHost.cs`
  - `src/Godbless/Icons/AppIconService.cs`: `Request(string aumid, bool allowShortcut)`. Ek izin kaynağı: `Func<string,bool> isShortcutApp` (kayıtlı `startApp` hedefleri).
- Create: `src/Godbless.Core/Shortcuts/ShortcutIcons.cs`
  - `static string FileName(string id)`: `"<id>.png"`; id `^k[0-9]{1,6}$` değilse `ArgumentException`.
  - `static IEnumerable<string> Orphans(IEnumerable<string> files, IEnumerable<string> ids)`
- Test: `src/Godbless.Tests/Shortcuts/ShortcutIconsTests.cs`

**Interfaces:**
- Consumes: Task 1 (`ImageRules.IsIconFile`, `Fit`), Task 2 (`GdiImage`, `BackgroundFiles.ToDataUrl` örüntüsü, PNG data URL için `ToPngDataUrl`).
- Produces:
  - `shortcuts.list` öğelerinde `icon: string | null` (özel simge data URL'si).
  - `startApp` kısayolları için `app.icon` olayı. Mevcut olay, AUMID olarak kısayolun hedefini taşır. Arayüze hedef zaten gitmediği için `ShortcutView`'a `appIcon` yerine `iconKey` eklenir: `startApp` ise `"app:" + sıra`. Çekirdek `app.icon` olayını `"shortcut:<id>"` anahtarıyla gönderir.
    - Karar: `AppIconEvent.Aumid` alanına `"shortcut:k5"` yazılır.
    - `AppIconCommand` yalnız AUMID kabul eder. Kısayol simgesi istemek için yeni bir komut gerekmez: çekirdek, `SendList` sırasında `startApp` simgelerini kendisi okuyup gönderir (önbellekli).
- **Silme:** kısayol silinince `<id>.png` silinir. Açılışta `Orphans` ile listede olmayan simge dosyaları temizlenir.

- [ ] **Step 1: Testleri yaz.**
  - `Icon_file_name_only_for_valid_ids`: `FileName("k12")=="k12.png"`; `FileName("../x")` ArgumentException fırlatır.
  - `Orphans_are_files_without_shortcut`: dosyalar `k1.png,k2.png,notes.txt`, kimlikler `k1`. Sonuç `k2.png`; `notes.txt` dokunulmaz.
  - `Removing_shortcut_deletes_icon_file`: Core'a alınan `ShortcutIconStore(dir)` ile `Save(id, bytes)`, `Delete(id)` ve `Exists`.
  - `Icon_commands_accept_ids_only`.
- [ ] **Step 2:** Testleri çalıştır. Beklenen: FAIL.
- [ ] **Step 3:** Kodu yaz.
  - `PickIcon(id)`: seçici açılır, `Decode(path,128)` çalıştırılır, kare tuval gerekmez (oran korunur), PNG yazılır, `Changed()` çağrılır.
  - `SendList`, simgeleri data URL olarak ekler. Dosya okuma önbellekli olur: `id → (mtime, dataUrl)`.
- [ ] **Step 4:** `dotnet test` ve `dotnet build` çalıştır. Beklenen: PASS.
- [ ] **Step 5:** Commit: `Kisayol ozel simgesi ve Baslat menusu logolari`.

### Task 4: İskeletler ve ayarlar (arayüz)

**Files:**
- Modify:
  - `ui/src/lib/theme/types.ts`: `SkeletonId` sonuna `'carplay' | 'cam'` eklenir.
  - `ui/src/lib/theme/skeletons.ts`: iki kayıt (Global Constraints değerleri). `TOKENS`'a `'--weight-num'` eklenir (sakin/kokpit/sicak `500`, carplay/cam `700`).
  - `ui/src/lib/theme/fonts.ts`: `@fontsource/inter/700.css`.
  - `ui/src/lib/theme/custom.ts` ve `ui/src/lib/settings/settings.ts`: `SKELETON_IDS` listeleri tek bir `SKELETON_IDS` dışa aktarımına (types.ts) bağlanır.
  - `ui/src/lib/settings/settings.ts`: `backgroundDim: number` (0–70, varsayılan 35, tamsayıya yuvarla) ve `backgroundOn: boolean` (varsayılan true).
  - `ui/src/components/Settings.svelte`: `THEMES` listesine `{id:'carplay',name:'CarPlay'}`, `{id:'cam',name:'Cam'}`.
  - Modül CSS'lerinde rakam `font-weight` değeri `var(--weight-num)` olur (SystemModule, NetworkModule, ClockModule, TimerModule, ClaudeUsageModule; `font-family: var(--font-num)` geçen her yer).
- Test: `ui/src/lib/theme/skeletons.test.ts`, `ui/src/lib/state/sanitize.test.ts` (ya da settings testi).

**Interfaces:**
- Produces: `SKELETON_IDS: readonly SkeletonId[]` (types.ts) ve `Settings.backgroundDim`, `Settings.backgroundOn`.

- [ ] **Step 1: Testleri yaz.**
  - `new_skeletons_define_every_token`: carplay ve cam için her `TOKEN` boş değil.
  - `carplay_contrast_meets_minimums`: `contrastWarnings(colorsOf('carplay')).low` boş.
  - `background_settings_are_clamped`:
    - `withDefaults({backgroundDim: 90}).backgroundDim==70`; `-5` için 0; alan yoksa 35.
    - `withDefaults({skeleton:'cam'}).skeleton=='cam'`.
- [ ] **Step 2:** `npx vitest run src/lib/theme src/lib/state` çalıştır. Beklenen: FAIL.
- [ ] **Step 3:** Değişiklikleri yap.
- [ ] **Step 4:** `npx vitest run`, `npx eslint .` ve `npm run check` çalıştır. Beklenen: hepsi temiz.
- [ ] **Step 5:** Commit: `CarPlay ve Cam iskeletleri, arka plan ayarlari`.

### Task 5: Arka plan katmanı ve cam kartlar (arayüz)

**Files:**
- Modify:
  - `ui/src/lib/bridge/types.ts`:
    - Olay `'theme.background': { image: string | null; blurred: string | null; luminance: number }`.
    - Komutlar `'theme.pickBackground'`, `'theme.clearBackground'`: `Record<string, never>`.
  - `ui/src/lib/state/app.svelte.ts`:
    - `state.background`, `themeApi.pickBackground/clearBackground`.
    - `applyTheme` içinde `root` üzerine `data-skeleton` özniteliği.
    - Arka plan varken ve açıkken `--bg-image: url("<image>")`, `--bg-blur: url("<blurred>")`, `--bg-dim: <0..0.7>`. Yoksa bu değişkenler kaldırılır.
  - `ui/src/components/Panel.svelte`: en altta `<div class="backdrop">` (`position:fixed; inset:0; background: var(--bg-image) center/cover; z-index:0`) ve karartma katmanı (`::after`, `rgba(0,0,0,var(--bg-dim))`).
  - Ortak CSS (`ui/src/app.css` ya da `Panel.svelte` `:global`): `[data-skeleton='cam'] .module` zemini `linear-gradient(color-mix(in srgb,var(--card) 10%,transparent)), var(--bg-blur) center/cover fixed`. `--bg-blur` yoksa yalnızca `color-mix(in srgb,var(--card) 10%, var(--bg))`. Üst kenarda `box-shadow: inset 0 1px 0 rgb(255 255 255 / 0.14)`. Metinde `text-shadow: 0 1px 2px rgb(0 0 0 / 0.4)`.
  - `ui/src/components/ThemeEditor.svelte` (ya da Settings Tema bölümü): "Arka plan görseli seç…", "Kaldır", "Göster" onay kutusu, karartma kaydırıcısı (0–70).
  - `ui/src/lib/bridge/mock.ts`: örnek olay.
- Test: `ui/src/lib/state/tema.test.ts`

**Interfaces:**
- Consumes: Task 2 olayı, Task 4 ayarları.

- [ ] **Step 1: Testleri yaz.**
  - `background_event_sets_css_variables`: olay geldikten sonra `document.documentElement.style.getPropertyValue('--bg-image')` görseli içerir; `--bg-dim` `0.35`.
  - `hiding_background_removes_variables`: `backgroundOn=false` ise `--bg-image` boş olur.
  - `cam_cards_fall_back_without_background`: `image:null` olayıyla `--bg-blur` boş ve `data-skeleton` `cam`.
  - `pick_button_sends_argumentless_command`.
- [ ] **Step 2:** Testleri çalıştır. Beklenen: FAIL.
- [ ] **Step 3:** Kodu yaz.
- [ ] **Step 4:** `npx vitest run`, `npx eslint .` ve `npm run check` çalıştır. Beklenen: temiz.
- [ ] **Step 5:** Commit: `Arka plan katmani ve cam kartlar`.

### Task 6: CarPlay tarzı kısayol simgeleri (arayüz)

**Files:**
- Modify:
  - `ui/src/lib/bridge/types.ts`: `ShortcutView`'a `icon: string | null`; komutlar `'shortcuts.pickIcon': {id}` ve `'shortcuts.clearIcon': {id}`.
  - `ui/src/lib/state/app.svelte.ts`: `shortcutsApi.pickIcon/clearIcon`. `app.icon` olayında `shortcut:` önekli anahtarlar `state.icons`'a da yazılır.
  - `ui/src/components/ShortcutsModule.svelte`:
    - `data-skeleton` carplay ya da cam ise `.key.tile` görünümü: 56 px yuvarlak kare (`border-radius: 14px`) simge, altında ad.
    - Simge seçimi: `s.icon ?? app.state.icons['shortcut:'+s.id] ?? sembol`.
    - Diğer temalarda varsa 20 px simge.
  - `ui/src/components/ShortcutsEditor.svelte`: her satırda "Simge…" ve simge varsa "Simgeyi kaldır".
- Test: `ui/src/lib/state/faz3.test.ts`

**Interfaces:**
- Consumes: Task 3 (`icon` alanı, `shortcut:<id>` olay anahtarı), Task 5 (`data-skeleton`).

- [ ] **Step 1: Testleri yaz.**
  - `custom_icon_wins_over_app_logo`: `icon` ve `shortcut:k1` logosu birlikte geldiğinde `img.src` özel simgedir.
  - `icon_buttons_send_id_only`: "Simge…" tıklanınca `{id:'k1'}` gönderilir.
- [ ] **Step 2:** Testleri çalıştır. Beklenen: FAIL.
- [ ] **Step 3:** Kodu yaz.
- [ ] **Step 4:** Tüm UI denetimlerini çalıştır. Beklenen: temiz.
- [ ] **Step 5:** Commit: `CarPlay tarzi kisayol simgeleri`.

### Task 7: Doğrulama, ölçüm, belgeler

**Files:**
- Modify: `README.md` (Kullanım: temalar, arka plan, simgeler) ve `docs/faz-4-kararlar.md` (ek bölüm: kararlar, ölçüm, elle testler).

- [ ] **Step 1:** `build.ps1`'i çalıştır (kullanıcının paneli kapalı). Beklenen: `Tamam: publish\godbless.exe hazir.`
- [ ] **Step 2:** Yalıtılmış Debug örneğini CDP ile denetle:
  - Cam ve CarPlay temalarına geç.
  - Örnek bir arka planı çekirdek üzerinden değil, CDP ile `theme.background` olayı yayarak ver. Dosya seçici elle test listesine yazılır.
  - İki temanın ekran görüntüsünü al ve kullanıcıya gönder.
- [ ] **Step 3:** Oyun modunda, arka plan açıkken ve kapalıyken, 60 sn CPU ve bellek ölçümünü `docs/olcumler.md` yöntemiyle yap. Bütçe: oyun modu bellek artışı ≤ 25 MB. Aşarsa oyun modunda yalnızca `--bg-blur` kullanılır.
- [ ] **Step 4:** Belgeleri güncelle. Commit ve `main`'e birleştir. Kullanıcının panelini `explorer.exe` ile yeniden aç.
