# godbless Faz 1 Uygulama Planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Hedef:** Yan ekranda kenara yapışan, WhatsApp/Discord bildirimlerini "bekleyenler" kartlarına çeviren, medyayı gösterip kontrol ettiren, oyun algılayıp kendini hafifleten çalışan bir panel (Faz 1).

**Mimari:** İnce bir C# çekirdeği (WinForms + WebView2) Windows'tan veri okur, komut uygular ve JSON dosyalara yazar; ürün mantığının tamamı WebView2 içindeki Svelte/TypeScript arayüzündedir. Saf mantık C#'ta `Godbless.Core` (Windows'a bağımlı olmayan `net10.0`) ve TS'te `ui/src/lib` altında, testlerle; Windows'a dokunan kod ince adaptörlerdedir. İki taraf yalnızca Görev 2'deki köprü sözleşmesiyle konuşur.

**Teknoloji:** C# / .NET 10, WinForms, WebView2 SDK, xUnit · Svelte 5 (runes), TypeScript, Tailwind 4, Vite, Vitest, @testing-library/svelte, ESLint (eslint-plugin-svelte), @fontsource fontları.

**Spec:** [`docs/superpowers/specs/2026-10-26-godbless-design.md`](../specs/2026-10-26-godbless-design.md) — her görev spec'le birlikte okunur.

## Genel kısıtlar

- Dal: `faz-1`. Commit mesajları Türkçe ve **ASCII** (ör. `Bildirim farkini ekle`); **Co-Authored-By satırı yok**; push'u kullanıcı yapar.
- Kod tanımlayıcıları İngilizce; yorumlar ve arayüz metinleri Türkçe.
- `Godbless.Core` ve `Godbless.Tests`: `net10.0` (Windows API'si yok). `Godbless` (uygulama): `net10.0-windows10.0.22621.0`, `WinExe`, `UseWindowsForms`, Per-Monitor v2 DPI.
- WebView2 SDK ≥ `1.0.4314.35`; kurulu Runtime 155.
- Yönetici yetkisi hiçbir yerde gerekmez; kayıt defterinde yalnızca `HKCU`.
- Veri: `%APPDATA%\godbless\data\<anahtar>.json` (+ `.bak`); kayıtlar: `%APPDATA%\godbless\logs\godbless.log` (3 × 5 MB); WebView2 verisi: `%LOCALAPPDATA%\godbless\WebView2`.
- Depo anahtarları (Faz 1): `settings`, `profiles`, `rules`, `snoozes`. Anahtar başına en fazla 1 MB.
- Mesaj içeriği **asla** diske veya kayıt dosyasına yazılmaz. Kayıt satırları yalnızca olay türü, uygulama adı, sayı ve hata türü içerir.
- CSP (yalnızca sürüm derlemesinde, birebir): `default-src 'none'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' data:; font-src 'self'; connect-src 'none'`.
- Svelte'te `{@html}` yasak (`svelte/no-at-html-tags: error`).
- Köprü yalnızca Görev 2'deki mesaj türlerini taşır; serbest dosya yolu veya komut satırı alan komut eklenmez.
- Bildirim yoklaması 1 sn (her iki modda). Animasyon/geçiş oyun modunda yok.
- Performans bütçesi (Görev 18'de ölçülür): oyun modu CPU < %0,5, özel bellek < 200 MB, 1% low farkı < %2; normal mod CPU < %2, bellek < 300 MB.
- Varsayılanlar: şerit yan ekranın (ilk birincil olmayan ekran) **sağ** kenarı, 400 DIP (320–560); bekleme eşikleri 30 dk / 3 sa / 24 sa; akşam ertelemesi 19:00; kısayollar `Ctrl+Alt+H` (gizli mod), `Ctrl+Alt+P` (sıradaki profil), `Ctrl+Alt+G` (paneli öne getir); oyun istisnaları `opera, chrome, msedge, firefox, brave, vlc, mpv, mpc-hc64, explorer`; tema `sakin`.

## Gözden geçirme odağı

Spec'in açıkça söylemediği ama kullanıcıyı en çok etkileyecek beş durum. Her biri sahibi olan göreve test olarak eklendi:

1. **Türkçe büyük/küçük harf:** anahtar kelime `ömer`, mesajdaki `ÖMER`, `Ömer'e`, `@Ömer` ile eşleşmeli; `I/ı/İ/i` dönüşümleri Türkçe kurala göre yapılmalı. → Görev 12.
2. **Bozuk/kısa bildirim:** 0 ya da 1 metin satırı, sadece görünmez karakterlerden oluşan satır, çok uzun metin → çözümleyici hata vermemeli, sohbet adı olarak uygulama adını kullanmalı. → Görev 10.
3. **Uyku / saat sıçraması:** bilgisayar uyurken süresi dolan ertelemeler uyanınca hemen görünmeli; bekleme süresi ve 24 sa sınırı uyanış anındaki saate göre yeniden hesaplanmalı. → Görev 13 (motor), Görev 11 (süpürme), Görev 16 (`power.resumed` üzerine yeniden değerlendirme).
4. **Ertelenmiş sohbete yeni mesaj:** erteleme iptal olur, kart yeni sayaçla hemen döner. → Görev 13.
5. **Panelin ekranı kaybolursa:** panel gizlenir, ana ekrana asla geçmez; ekran dönünce aynı yere döner. → Görev 5.

---

### Task 0 (Görev 0): Faz 1 öncesi doğrulamalar (kullanıcıyla)

Spec 11.1. Bu görev kullanıcı olmadan yapılamaz; sonuç kabul kriterini geçmezse plan burada durur ve spec 3.3/5.7 kullanıcıyla gözden geçirilir.

**Dosyalar:**
- Değiştir: `spike/BULGULAR.md` (#5 ve #6 bölümleri, durum tablosu)
- Sil (sonda): `spike/olcum/`, `spike/olcum-kare.ps1`, `spike/kayitlar/`; `.gitignore`'daki bu üç satır

- [ ] **Adım 1: Sahte paneli ve oyun algılamayı arka planda başlat**

Run: `& "spike\olcum\bin\Debug\net10.0-windows10.0.22621.0\olcum.exe" panel` ve ayrı bir arka plan işinde `... olcum.exe oyun`
Expected: `spike/kayitlar/panel-*.log` içinde `WebView2 surumu` ve ilk `[KAYNAK]` satırı.

- [ ] **Adım 2: Kullanıcı ölçümü yapar**

Kullanıcıya: CS2 açık, sabit nokta; yönetici terminalinde önce `-Mod tam`, sonra görüntü modu değiştirilip `-Mod pencereli` ile `spike/olcum-kare.ps1`. Pencereli ölçümden sonra oyundayken ESC → panele 3 tık. Terminalde `UYARI: onde ... CS2 degil` satırı çıkan kayıt geçersizdir, o tur tekrarlanır.

- [ ] **Adım 3: Kare sürelerini çözümle**

`spike/kayitlar/kare/*.csv` için, `MsBetweenPresents` sütunuyla: ortalama FPS = `1000 / ortalama`, 1% low = `1000 / 99. yüzdelik`. Her mod için gizli ve görünür turların ortalamasını karşılaştır.
Expected (kabul): her iki modda `|1% low(görünür) − 1% low(gizli)| / 1% low(gizli) < 0,02`.

- [ ] **Adım 4: Oyun içi tık doğrulaması**

`panel-*.log` içinde CS2 öndeyken yapılmış `[TIK]` satırları.
Expected: her birinde `ondeki pencere: cs2`.

- [ ] **Adım 5: Bulguları yaz ve denemeyi temizle**

`BULGULAR.md` #5/#6 sonuçlarını ve tabloyu güncelle; ölçüm kodunu, betiği ve ham kayıtları sil; `.gitignore`'dan ilgili üç satırı kaldır.

- [ ] **Adım 6: Commit**

```bash
git add spike/BULGULAR.md .gitignore
git commit -m "Olcum denemesini tamamla: kare sureleri ve oyun ici tik"
```

---

### Task 1 (Görev 1): Çözüm iskeleti, JSON deposu ve dönüşümlü kayıt

**Dosyalar:**
- Oluştur: `godbless.sln`, `Directory.Build.props` (Nullable enable, ImplicitUsings enable, LangVersion latest, TreatWarningsAsErrors true)
- Oluştur: `src/Godbless.Core/Godbless.Core.csproj` (`net10.0`)
- Oluştur: `src/Godbless.Core/Store/JsonStore.cs`, `src/Godbless.Core/Logging/RollingLog.cs`
- Oluştur: `src/Godbless.Tests/Godbless.Tests.csproj` (`net10.0`, xUnit, Core'a referans)
- Test: `src/Godbless.Tests/Store/JsonStoreTests.cs`, `src/Godbless.Tests/Logging/RollingLogTests.cs`

**Arayüzler:**
- Üretir:
  - `public sealed class JsonStore(string rootDirectory, int maxBytes = 1_048_576)`
  - `public static IReadOnlyList<string> JsonStore.AllowedKeys` = `["settings", "profiles", "rules", "snoozes"]`
  - `public StoreReadResult Read(string key)` · `public void Write(string key, string json)` — bilinmeyen anahtar, geçersiz JSON veya boyut aşımında `ArgumentException`
  - `public sealed record StoreReadResult(string? Json, bool RestoredFromBackup)`
  - `public sealed class RollingLog(string directory, long maxBytesPerFile = 5_242_880, int maxFiles = 3)` · `Info(string)`, `Warn(string)`, `Error(string message, Exception? ex = null)` — dosyalar `godbless.log`, `godbless.1.log`, `godbless.2.log`; iş parçacığı güvenli

- [ ] **Adım 1: Başarısız testleri yaz**

```csharp
[Fact] public void Write_then_Read_returns_same_json()        // Read("settings").Json == "{\"a\":1}", RestoredFromBackup == false
[Fact] public void Write_rejects_unknown_key()                // "themes", "../settings", "" → ArgumentException
[Fact] public void Write_rejects_invalid_json()               // "{" → ArgumentException
[Fact] public void Write_rejects_oversize_json()              // maxBytes: 16, 20 baytlık JSON → ArgumentException
[Fact] public void Second_write_keeps_previous_version_in_bak() // settings.json.bak içeriği == ilk JSON
[Fact] public void Read_corrupt_main_falls_back_to_bak()      // settings.json = "{bozuk" → Json == bak içeriği, RestoredFromBackup == true
[Fact] public void Read_missing_returns_null()                // (null, false)
[Fact] public void Read_corrupt_main_and_bak_returns_null()   // (null, false)

[Fact] public void Rotates_when_file_exceeds_max()            // maxBytesPerFile: 200 → godbless.1.log oluşur
[Fact] public void Keeps_at_most_max_files()                  // çok satırdan sonra dizinde tam 3 dosya, godbless.3.log yok
```

Testler geçici dizin (`Path.GetTempPath()` altında `Guid`) kullanır ve sonunda siler.

- [ ] **Adım 2: Testlerin başarısız olduğunu gör**

Run: `dotnet test src/Godbless.Tests`
Expected: FAIL (tipler tanımlı değil)

- [ ] **Adım 3: `JsonStore` ve `RollingLog`'u yaz**

Yazma: JSON'u `JsonDocument.Parse` ile doğrula → `<key>.json.tmp`'ye yaz → hedef varsa `File.Replace(tmp, hedef, <key>.json.bak)`, yoksa `File.Move`. Okuma: ana dosya parse edilemezse `.bak`. Kayıt dönüşümü: yazmadan önce boyut aşılmışsa `.1`→`.2`, ana→`.1`.

- [ ] **Adım 4: Testlerin geçtiğini gör**

Run: `dotnet test src/Godbless.Tests`
Expected: PASS (10 test)

- [ ] **Adım 5: Commit**

```bash
git add godbless.sln Directory.Build.props src/Godbless.Core src/Godbless.Tests
git commit -m "Cozum iskeleti, JSON deposu ve donusumlu kayit ekle"
```

---

### Task 2 (Görev 2): Köprü sözleşmesi ve komut yönlendirici

Bu görev iki tarafın tek ortak dilidir. Spec 4.5'teki tablo aşağıdaki tam liste ile değiştirilir (spec'in genişletilmesi: ekran tanıma, sürükleme, tepsi, kısayol durumu, depo cevabı, erişim durumu ve uyanma olayları).

**Dosyalar:**
- Oluştur: `src/Godbless.Core/Bridge/Commands.cs`, `Events.cs`, `CommandRouter.cs`, `BridgeJson.cs`, `Hotkeys/HotkeyParser.cs`
- Değiştir: `docs/superpowers/specs/2026-10-26-godbless-design.md` (4.5 tabloları)
- Test: `src/Godbless.Tests/Bridge/CommandRouterTests.cs`, `src/Godbless.Tests/Bridge/EventsTests.cs`, `src/Godbless.Tests/Hotkeys/HotkeyParserTests.cs`

**Arayüzler:**
- Üretir:
  - `public interface ICommand { bool IsValid(); }`
  - `public sealed class CommandRouter` · `void Register<T>(string type, Func<T, Task> handler) where T : ICommand` · `Task<RouteResult> RouteAsync(string json)`
  - `public enum RouteResult { Handled, UnknownType, InvalidData, Malformed }`
  - `public static class EventEnvelope` · `static string Serialize<T>(string type, T data)` → `{"type":"…","data":{…}}`
  - `BridgeJson.Options`: `JsonSerializerDefaults.Web` (camelCase) + `UnmappedMemberHandling = Disallow`
  - `public static bool HotkeyParser.TryParse(string text, out Hotkey hotkey)` · `public sealed record Hotkey(HotkeyModifiers Modifiers, int VirtualKey)` · `[Flags] enum HotkeyModifiers { None=0, Alt=1, Control=2, Shift=4, Win=8 }` (Win32 `MOD_*` değerleri)

**Komutlar (arayüz → çekirdek).** Kayıt adı → C# kaydı → geçerlilik:

| Tür | Kayıt | Alanlar ve kurallar |
|---|---|---|
| `ui.ready` | `UiReadyCommand()` | — |
| `app.focus` | `AppFocusCommand(string Aumid)` | 1–256 karakter |
| `media.command` | `MediaCommandCommand(string Action, string SessionId)` | Action ∈ `playPause, next, previous` |
| `shell.apply` | `ShellApplyCommand(string ScreenId, string Layout, string Edge, int Width)` | Layout ∈ `strip, full`; Edge ∈ `left, right`; 320 ≤ Width ≤ 560 |
| `shell.keyboard` | `ShellKeyboardCommand(bool Want)` | — |
| `shell.identify` | `ShellIdentifyCommand()` | — |
| `shell.dragStart` | `ShellDragStartCommand()` | — |
| `perf.setMode` | `PerfSetModeCommand(string Mode)` | ∈ `game, normal` |
| `store.load` | `StoreLoadCommand(string Key)` | ∈ `JsonStore.AllowedKeys` |
| `store.save` | `StoreSaveCommand(string Key, string Json)` | anahtar izinli; Json ≤ 1 MB |
| `hotkeys.set` | `HotkeysSetCommand(string Hidden, string NextProfile, string FocusPanel)` | her biri `HotkeyParser.TryParse` |
| `game.setExceptions` | `GameSetExceptionsCommand(string[] Processes)` | ≤ 100 öğe; her biri `^[A-Za-z0-9._-]{1,64}$` |
| `autostart.set` | `AutostartSetCommand(bool Enabled)` | — |
| `tray.setProfiles` | `TraySetProfilesCommand(TrayProfile[] Items, string ActiveId)` | 1–20 öğe; `TrayProfile(string Id, string Name)`: Id `^[a-z0-9-]{1,32}$`, Name 1–40 karakter; ActiveId öğelerden biri |
| `tray.setHidden` | `TraySetHiddenCommand(bool On)` | — |
| `system.openNotificationSettings` | `OpenNotificationSettingsCommand()` | — (sabit adres `ms-settings:privacy-notifications`; parametre yok) |

Adlandırma: olay kaydı = tür adının PascalCase hali + `Event` (ör. `notifications.tick` → `NotificationsTickEvent`, `power.resumed` → `PowerResumedEvent`).

**Olaylar (çekirdek → arayüz):**

| Tür | Veri |
|---|---|
| `notifications.access` | `{ status: "allowed" \| "denied" \| "unspecified" }` |
| `notifications.snapshot` | `{ items: RawNotification[] }` |
| `notifications.tick` | `{ added: RawNotification[], removed: number[] }` |
| `media.state` | `{ sessionId, app, title, artist, status: "playing" \| "paused" \| "stopped", positionMs: number \| null, durationMs: number \| null, isCurrent: boolean }` |
| `media.removed` | `{ sessionId }` |
| `media.art` | `{ sessionId, dataUrl }` |
| `game.state` | `{ active: boolean, process: string \| null }` |
| `perf.mode` | `{ mode: "game" \| "normal" }` |
| `auto.paused` | `{ paused: boolean }` |
| `display.changed` | `{ screens: Screen[] }` — `Screen = { id, index, name, bounds: Rect, workArea: Rect, primary, scale }`, `Rect = { x, y, width, height }`, `index` soldan sağa 1'den başlar |
| `shell.status` | `{ visible: boolean, reason: "screen-missing" \| null }` |
| `shell.dropped` | `{ screenId, edge: "left" \| "right" }` |
| `hotkey.pressed` | `{ action: "hidden" \| "nextProfile" }` |
| `hotkeys.status` | `{ hidden: boolean, nextProfile: boolean, focusPanel: boolean }` (kayıt başarılı mı) |
| `tray.action` | `{ action: "profile" \| "hidden" \| "settings", id: string \| null }` |
| `store.data` | `{ key, json: string \| null, restoredFromBackup: boolean }` |
| `power.resumed` | `{}` |

`RawNotification = { id: number, aumid: string, app: string, template: string, texts: string[], createdAt: string /* ISO 8601 */ }`.

- [ ] **Adım 1: Başarısız testleri yaz**

```csharp
[Fact] public async Task Route_known_command_invokes_handler_with_typed_data() // app.focus {aumid:"x"} → handler'a Aumid == "x", Handled
[Fact] public async Task Route_unknown_type_is_rejected()        // "shell.run", "process.start" → UnknownType, handler çağrılmaz
[Fact] public async Task Route_extra_field_is_invalid()          // {type:"ui.ready",data:{path:"c:\\x"}} → InvalidData
[Fact] public async Task Route_malformed_json_is_malformed()     // "{" ve "[]" → Malformed
[Theory] [InlineData(319)] [InlineData(561)]
public async Task Shell_apply_width_out_of_range_is_invalid(int w) // → InvalidData
[Fact] public async Task Store_save_unknown_key_is_invalid()     // key "themes" → InvalidData
[Theory] [InlineData("C:\\x.exe")] [InlineData("..\\a")] [InlineData("a b")]
public async Task Game_exceptions_reject_path_like_names(string p) // → InvalidData
[Fact] public void Event_uses_camel_case_envelope()
// EventEnvelope.Serialize("game.state", new GameStateEvent(true, "cs2"))
//   == "{\"type\":\"game.state\",\"data\":{\"active\":true,\"process\":\"cs2\"}}"

[Theory] [InlineData("Ctrl+Alt+H")] [InlineData("alt+ctrl+h")] [InlineData("Ctrl+Shift+F5")] [InlineData("Win+Alt+0")]
public void Parses_valid_hotkeys(string s)  // true; "Ctrl+Alt+H" → Modifiers == Control|Alt, VirtualKey == 0x48
[Theory] [InlineData("H")] [InlineData("Shift+H")] [InlineData("Ctrl+Alt")] [InlineData("Ctrl+Alt+Enter")] [InlineData("Ctrl+Alt+F13")]
public void Rejects_invalid_hotkeys(string s) // false (en az bir Ctrl/Alt/Win; tuş A–Z, 0–9, F1–F12)
```

- [ ] **Adım 2: Testlerin başarısız olduğunu gör**

Run: `dotnet test src/Godbless.Tests --filter "FullyQualifiedName~Bridge|FullyQualifiedName~Hotkey"`
Expected: FAIL

- [ ] **Adım 3: Komut/olay kayıtlarını, yönlendiriciyi ve `HotkeyParser`'ı yaz**

Olay kayıtları yukarıdaki tabloyla birebir alan adlarını taşır (`NotificationsTickEvent`, `MediaStateEvent`, `GameStateEvent`, `DisplayChangedEvent` …). Yönlendirici: zarfı `JsonDocument` ile ayrıştır, `type`'a göre kayıtlı `T`'ye `BridgeJson.Options` ile çevir, `IsValid()` false ise `InvalidData`.

- [ ] **Adım 4: Testlerin geçtiğini gör**

Run: `dotnet test src/Godbless.Tests`
Expected: PASS

- [ ] **Adım 5: Spec 4.5'i bu tablolarla güncelle ve commit**

```bash
git add src/Godbless.Core src/Godbless.Tests docs/superpowers/specs/2026-10-26-godbless-design.md
git commit -m "Kopru sozlesmesini ve komut yonlendiricisini ekle"
```

---

### Task 3 (Görev 3): Arayüz iskeleti ve tipli köprü istemcisi

**Dosyalar:**
- Oluştur: `ui/` (`npm create vite@latest ui -- --template svelte-ts`), `ui/vite.config.ts`, `ui/eslint.config.js`, `ui/src/app.css`
- Oluştur: `ui/src/lib/bridge/types.ts`, `ui/src/lib/bridge/client.ts`, `ui/src/lib/bridge/mock.ts`
- Değiştir: `ui/src/App.svelte` (geçici: "godbless" başlığı + köprü durumu; DEV'de gelen olayları `console.debug`)
- Test: `ui/src/lib/bridge/client.test.ts`

**Arayüzler:**
- Tüketir: Görev 2'deki tüm tür adları ve alanlar.
- Üretir:
  - `types.ts`: `EventMap` (olay türü → veri tipi), `CommandMap` (komut türü → veri tipi), `RawNotification`, `Screen`, `Rect`, `MediaState`
  - `interface Transport { post(json: string): void; subscribe(cb: (json: string) => void): () => void }`
  - `createBridge(transport: Transport): Bridge` · `bridge.on<K extends keyof EventMap>(type: K, h: (d: EventMap[K]) => void): () => void` · `bridge.send<K extends keyof CommandMap>(type: K, d: CommandMap[K]): void`
  - `webviewTransport(): Transport` (`window.chrome.webview`), `mockTransport(): Transport` (DEV'de tarayıcıda örnek olaylar üretir)
  - `export const bridge: Bridge` — WebView2 içindeyse `webviewTransport`, değilse `import.meta.env.DEV` ise `mockTransport`

- [ ] **Adım 1: Projeyi kur**

Vite svelte-ts şablonu; paketler: `tailwindcss @tailwindcss/vite`, `vitest jsdom @testing-library/svelte`, `eslint eslint-plugin-svelte typescript-eslint`, `@fontsource/inter @fontsource/jetbrains-mono @fontsource/space-grotesk @fontsource/instrument-serif`. `package.json` betikleri: `dev`, `build`, `test` (`vitest run`), `lint`, `check` (`svelte-check`). `vite.config.ts`: `base: './'`, `build.outDir: 'dist'`, yalnızca `apply: 'build'` olan bir eklenti `index.html` `<head>`'ine Genel kısıtlardaki CSP'yi `<meta http-equiv="Content-Security-Policy">` olarak ekler. ESLint'te `svelte/no-at-html-tags: 'error'`.

- [ ] **Adım 2: Başarısız testleri yaz**

```ts
test('dispatches events to handlers by type')      // game.state gönderilince yalnızca game.state işleyicisi { active: true, process: 'cs2' } alır
test('unsubscribe stops delivery')
test('send serializes type and data')               // send('app.focus', { aumid: 'x' }) → post('{"type":"app.focus","data":{"aumid":"x"}}')
test('ignores malformed and unknown messages')      // '{', '{"type":"bilinmeyen","data":{}}' → hata fırlatmaz, işleyici çağrılmaz
```

- [ ] **Adım 3: Testlerin başarısız olduğunu gör**

Run: `npm --prefix ui run test -- src/lib/bridge`
Expected: FAIL

- [ ] **Adım 4: `types.ts`, `client.ts`, `mock.ts`'yi yaz**

- [ ] **Adım 5: Testleri, lint'i ve derlemeyi doğrula**

Run: `npm --prefix ui run test`, `npm --prefix ui run lint`, `npm --prefix ui run build`
Expected: PASS; lint hatasız; `ui/dist/index.html` CSP meta'sını birebir içerir (`Select-String -Path ui/dist/index.html -SimpleMatch "connect-src 'none'"` eşleşir).

- [ ] **Adım 6: Commit** (`ui/node_modules` ve `ui/dist` `.gitignore`'a eklenir)

```bash
git add ui .gitignore
git commit -m "Arayuz iskeleti ve tipli kopru istemcisini ekle"
```

---

### Task 4 (Görev 4): Kabuk penceresi ve WebView2 barındırma

**Dosyalar:**
- Oluştur: `src/Godbless/Godbless.csproj`, `src/Godbless/app.manifest` (PerMonitorV2, Windows 10/11 supportedOS), `src/Godbless/Program.cs`, `src/Godbless/AppHost.cs`, `src/Godbless/Shell/ShellForm.cs`, `src/Godbless/Shell/NativeMethods.cs`
- Oluştur: `src/Godbless.Core/Shell/CrashReloadPolicy.cs`
- Test: `src/Godbless.Tests/Shell/CrashReloadPolicyTests.cs`

**Arayüzler:**
- Tüketir: `JsonStore`, `RollingLog` (Görev 1); `CommandRouter`, `EventEnvelope`, `StoreLoadCommand`, `StoreSaveCommand`, `UiReadyCommand`, `StoreDataEvent` (Görev 2).
- Üretir:
  - `public interface IEventSink { void Send<T>(string type, T data); }` — `ShellForm` uygular; UI iş parçacığına `BeginInvoke` ile geçip `PostWebMessageAsJson` çağırır; `ui.ready` gelmeden gönderilenler atılır.
  - `AppHost : ApplicationContext` · `event Action? UiReady` · `CommandRouter Router` · `IEventSink Events` · `RollingLog Log` · `ShellForm Shell` — sonraki görevler adaptörlerini burada bağlar.
  - `public sealed class CrashReloadPolicy(int maxCrashes = 3, TimeSpan? window = null /* 60 sn */)` · `bool ShouldReload(DateTimeOffset now)`
  - `ShellForm.ShowNoActivate()`, `ShellForm.HideWindow()`; geçici yerleşim (Görev 5 değiştirir): ilk birincil olmayan ekranın çalışma alanının sağında 400 px.

- [ ] **Adım 1: `CrashReloadPolicy` için başarısız testleri yaz**

```csharp
[Fact] public void First_two_crashes_reload()               // t, t+10s → true, true
[Fact] public void Third_crash_within_window_stops()        // t, t+10s, t+20s → üçüncüsü false
[Fact] public void Crashes_outside_window_are_forgotten()   // t, t+10s, t+70s → true
```

- [ ] **Adım 2: Başarısız olduğunu gör**

Run: `dotnet test src/Godbless.Tests --filter "FullyQualifiedName~CrashReloadPolicy"`
Expected: FAIL

- [ ] **Adım 3: `CrashReloadPolicy`'yi yaz, testlerin geçtiğini gör**

Run: aynı komut
Expected: PASS

- [ ] **Adım 4: Uygulama projesini ve kabuğu yaz**

- `Program.Main` (`[STAThread]`): `Mutex("Local\\godbless")` ile tek örnek; `SetCurrentProcessExplicitAppUserModelID("godbless.panel")`; ilk `ShowWindow` çağrısını **yalnız mesaj penceresinde** (`HWND_MESSAGE` ebeveynli, görünmez, etkinleşemez) `SW_HIDE` ile tüket — başlatan sürecin gösterim ayarı böylece panele uygulanmaz (spec 11.2); `Application.Run(new AppHost())`.
- `ShellForm`: çerçevesiz; `CreateParams.ExStyle |= WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW`; `ShowWithoutActivation => true`; `WM_MOUSEACTIVATE → MA_NOACTIVATE`; arka plan `#121417`; başlangıçta gizli.
- WebView2: kullanıcı veri klasörü `%LOCALAPPDATA%\godbless\WebView2`; `SetVirtualHostNameToFolderMapping("godbless.local", <exe>\wwwroot, Deny)`; `Navigate("https://godbless.local/index.html")`. `GODBLESS_DEV_URL` ortam değişkeni varsa (yalnızca Debug) oraya gider. Ayarlar: `AreDevToolsEnabled` yalnızca Debug; `AreDefaultContextMenusEnabled = false`; `IsZoomControlEnabled = false`; `IsStatusBarEnabled = false`; Release'te `AreBrowserAcceleratorKeysEnabled = false`. `NavigationStarting`: ana bilgisayar `godbless.local` (veya DEV adresi) değilse iptal + kayıt. `NewWindowRequested`: `Handled = true`. `WebMessageReceived` → `Router.RouteAsync`; `Handled` dışındaki sonuçlar türüyle (içeriksiz) kaydedilir. `ProcessFailed` → `CrashReloadPolicy` true ise `Reload()`, değilse durup `Log.Error`.
- `AppHost`: kayıt ve depo yollarını Genel kısıtlardaki gibi kurar; `ui.ready` → `UiReady` olayı + `ShowNoActivate()` (geçici; Görev 5'te ilk `shell.apply`'a taşınır); `store.load` → `Events.Send("store.data", …)`; `store.save` → `JsonStore.Write`.
- Çekirdek çökmesi: `Application.ThreadException` ve `AppDomain.CurrentDomain.UnhandledException` → `Log.Error`; süreç `--restarted` argümanıyla başlamadıysa kendini bu argümanla bir kez yeniden başlatır ve çıkar (sonsuz döngü yok).
- `Godbless.csproj`: Core'a referans; `<Content Include="..\..\ui\dist\**" LinkBase="wwwroot" CopyToOutputDirectory="PreserveNewest" />`.

- [ ] **Adım 5: Elle doğrula**

Run: `npm --prefix ui run build; dotnet run --project src/Godbless`
Expected:
- Panel yan ekranın sağ kenarında 400 px; geçici "godbless" sayfası görünür.
- Panele tıklayınca öndeki pencere değişmez (ör. Claude önde kalır).
- Release derlemesinde F12 / Ctrl+Shift+I geliştirici aracı açmaz.
- Debug geliştirici araçlarında `location = 'https://example.com'` engellenir ve `godbless.log`'a "gezinti engellendi" satırı düşer.
- Debug konsolunda `chrome.webview.postMessage(JSON.stringify({type:'store.save',data:{key:'settings',json:'{"a":1}'}}))` → `%APPDATA%\godbless\data\settings.json` oluşur.
- İkinci kez çalıştırmak ikinci bir panel açmaz.

- [ ] **Adım 6: Commit**

```bash
git add src/Godbless src/Godbless.Core src/Godbless.Tests godbless.sln
git commit -m "Kabuk penceresini ve WebView2 barindirmayi ekle"
```

---

### Task 5 (Görev 5): Yerleşim — şerit, tam ekran, ekranlar, sürükleme

**Dosyalar:**
- Oluştur: `src/Godbless.Core/Shell/Placement.cs` (`Rect`, `ScreenInfo`, `ShellPlacement`, `PlacementResult`, `PlacementCalculator`)
- Oluştur: `src/Godbless/Shell/ScreenSource.cs`, `AppBar.cs`, `DisplayWatcher.cs`, `IdentifyOverlay.cs`
- Değiştir: `src/Godbless/Shell/ShellForm.cs`, `src/Godbless/AppHost.cs`
- Test: `src/Godbless.Tests/Shell/PlacementCalculatorTests.cs`

**Arayüzler:**
- Tüketir: `ShellApplyCommand`, `ShellKeyboardCommand`, `ShellIdentifyCommand`, `ShellDragStartCommand`, `DisplayChangedEvent`, `ShellStatusEvent`, `ShellDroppedEvent`, `PowerResumedEvent` (Görev 2); `AppHost`, `ShellForm` (Görev 4).
- Üretir:
  - `public sealed record Rect(int X, int Y, int Width, int Height)`
  - `public sealed record ScreenInfo(string Id, int Index, string Name, Rect Bounds, Rect WorkArea, bool Primary, double Scale)`
  - `public enum ShellLayout { Strip, Full }` · `public enum ShellEdge { Left, Right }`
  - `public sealed record ShellPlacement(string ScreenId, ShellLayout Layout, ShellEdge Edge, int WidthDip)`
  - `public sealed record PlacementResult(bool Visible, Rect? Window, string? HiddenReason)`
  - `public static PlacementResult PlacementCalculator.Calculate(ShellPlacement p, IReadOnlyList<ScreenInfo> screens)`
  - `public static (string ScreenId, ShellEdge Edge)? PlacementCalculator.ResolveDrop(Rect window, IReadOnlyList<ScreenInfo> screens)`
  - `ScreenSource.GetScreens(): IReadOnlyList<ScreenInfo>` — `Id` = `EnumDisplayDevices(adapter, 0, EDD_GET_DEVICE_INTERFACE_NAME).DeviceID` (yoksa `Screen.DeviceName`); `Index` soldan sağa 1'den; `Scale` = `GetDpiForMonitor / 96`
  - `AppHost.CurrentScreens` (son liste)

- [ ] **Adım 1: Başarısız testleri yaz**

Yan ekran: `Bounds = (-1920, 357, 1920, 1080)`, `WorkArea` aynı; ana ekran: `(0, 0, 2560, 1440)`, `WorkArea (0, 0, 2560, 1392)`, `Primary = true`.

```csharp
[Fact] public void Strip_right_on_side_screen()       // WidthDip 400, Scale 1.0 → Window == (-400, 357, 400, 1080)
[Fact] public void Strip_width_scales_with_dpi()      // Scale 1.25 → Width == 500
[Fact] public void Strip_left_edge()                  // Edge Left → X == -1920
[Fact] public void Full_uses_work_area()              // ana ekran, Full → Window == (0, 0, 2560, 1392)
[Fact] public void Missing_screen_hides_and_never_moves() // bilinmeyen Id → Visible false, HiddenReason "screen-missing", Window null
[Fact] public void Drop_resolves_screen_and_edge_by_center() // merkez (-1700, 900) → (yan ekran Id, Left); merkez (2400, 700) → (ana ekran Id, Right)
[Fact] public void Drop_outside_all_screens_picks_nearest()
```

- [ ] **Adım 2: Başarısız olduğunu gör**

Run: `dotnet test src/Godbless.Tests --filter "FullyQualifiedName~PlacementCalculator"`
Expected: FAIL

- [ ] **Adım 3: `PlacementCalculator`'ı yaz, testlerin geçtiğini gör**

Expected: PASS

- [ ] **Adım 4: Pencere tarafını yaz**

- Pencere artık `ui.ready`'de değil, **ilk başarılı `shell.apply`'da** `ShowNoActivate()` ile gösterilir (yerleşim bilinmeden ekranda belirmez).
- `shell.apply` → son yerleşimi sakla → `Calculate` → görünürse:
  - **Şerit:** `AppBar` kaydı (`SHAppBarMessage` `ABM_NEW` → `ABM_QUERYPOS` → `ABM_SETPOS`, ekran `Bounds` üzerinden), pencere `HWND_TOPMOST`; `ABN_POSCHANGED` ve `RegisterWindowMessage("TaskbarCreated")` gelince yeniden uygula.
  - **Tam:** varsa AppBar kaydını kaldır (`ABM_REMOVE`), `SetWindowPos(HWND_BOTTOM)`, topmost değil.
  - Görünmezse: AppBar'ı kaldır, gizle, `shell.status { visible: false, reason: "screen-missing" }`.
- `DisplayWatcher`: `SystemEvents.DisplaySettingsChanged` → ekranları yeniden oku, `display.changed` gönder, son yerleşimi yeniden uygula (ekran geri gelirse panel aynı yere döner); `PowerModeChanged` `Resume` → `power.resumed` + yeniden uygula.
- `shell.identify` → her ekranda 3 sn boyunca ortasında büyük `Index` numarası gösteren, odak almayan, topmost bir pencere (`IdentifyOverlay`).
- `shell.dragStart` → AppBar'ı kaldır, `ReleaseCapture` + `SendMessage(WM_NCLBUTTONDOWN, HTCAPTION)`; `WM_EXITSIZEMOVE` → `ResolveDrop` → `shell.dropped`.
- `shell.keyboard { want: true }` → `WS_EX_NOACTIVATE`'i kaldır, `SetForegroundWindow` + WebView2'ye odak; `{ want: false }` → stili geri koy.
- `ui.ready` → `display.changed` gönder.
- Paneli öne getirme metodu (Görev 9 kullanır): `ShellForm.BringToFrontNoActivate()` = `SetWindowPos(HWND_TOP, SWP_NOACTIVATE)`.

- [ ] **Adım 5: Elle doğrula**

Geçici olarak Debug konsolundan `shell.apply` gönderilerek:
- Şerit modunda yan ekranda tarayıcıyı büyütünce panelin bittiği yerde durur.
- `taskkill /f /im explorer.exe; start explorer` sonrasında alan hâlâ ayrılmış.
- Yan ekranın kablosu çıkarılınca panel gizlenir, ana ekranda **görünmez**; takılınca aynı yere döner.
- `shell.identify` her ekranda numara gösterir (yan ekran 1, ana ekran 2).
- Tam modda başka pencere açılınca panel arkada kalır.
- `shell.dragStart` ile panel ana ekranın sağ yarısına bırakılınca `shell.dropped { edge: "right" }` gelir.

- [ ] **Adım 6: Commit**

```bash
git add src
git commit -m "Serit ve tam ekran yerlesimi, ekran izleme ve suruklemeyi ekle"
```

---

### Task 6 (Görev 6): Bildirim kaynağı

**Dosyalar:**
- Oluştur: `src/Godbless.Core/Notifications/RawNotification.cs`, `NotificationDiffer.cs`, `KnownAumids.cs`
- Oluştur: `src/Godbless/Notifications/NotificationSource.cs`
- Değiştir: `src/Godbless/AppHost.cs`
- Test: `src/Godbless.Tests/Notifications/NotificationDifferTests.cs`

**Arayüzler:**
- Üretir:
  - `public sealed record RawNotification(uint Id, string Aumid, string App, string Template, IReadOnlyList<string> Texts, DateTimeOffset CreatedAt)`
  - `public sealed record NotificationTick(IReadOnlyList<RawNotification> Added, IReadOnlyList<uint> Removed)`
  - `public sealed class NotificationDiffer(string ownAumid)` · `NotificationTick? Update(IReadOnlyList<RawNotification> current)` (ilk çağrı `null` döner) · `IReadOnlyList<RawNotification> Snapshot`
  - `public sealed class KnownAumids` · `void Add(string)` · `bool Contains(string)` (iş parçacığı güvenli; Görev 8 ve 9 kullanır)

- [ ] **Adım 1: Başarısız testleri yaz**

```csharp
[Fact] public void First_update_returns_null_and_fills_snapshot()
[Fact] public void Add_and_remove_in_same_update_are_one_tick()  // {1} → {2}: Added == [2], Removed == [1]
[Fact] public void No_change_returns_null()
[Fact] public void Own_notifications_are_filtered()              // Aumid "godbless.panel" ne Snapshot'ta ne Added'da
[Fact] public void Changed_content_with_same_id_is_not_a_change() // ids karşılaştırılır
```

- [ ] **Adım 2: Başarısız olduğunu gör** — Run: `dotnet test src/Godbless.Tests --filter "FullyQualifiedName~NotificationDiffer"` · Expected: FAIL

- [ ] **Adım 3: `NotificationDiffer` ve `KnownAumids`'i yaz, testlerin geçtiğini gör** — Expected: PASS

- [ ] **Adım 4: `NotificationSource`'u yaz ve bağla**

`PeriodicTimer(1 sn)` ile arka plan iş parçacığında `UserNotificationListener.Current.GetNotificationsAsync(NotificationKinds.Toast)`; eşleme: `AppInfo` okunamazsa `App = "Bilinmeyen uygulama"`, `Aumid = ""`; metinler `ToastGeneric` (yoksa ilk) bağlamanın `GetTextElements()`'inden. Her bildirimin `Aumid`'i `KnownAumids`'e eklenir. Açılışta `GetAccessStatus()` → `notifications.access`; `Allowed` değilse yoklama 30 sn'de bir erişimi yeniden dener. `ui.ready` → `notifications.access` + `notifications.snapshot`; sonra her değişiklikte `notifications.tick`. Hata olursa türüyle kaydet, döngüyü durdurma.

- [ ] **Adım 5: Elle doğrula**

Run: `dotnet run --project src/Godbless` (Debug), geliştirici konsolunu aç
Expected: Arkadaştan gelen bir WhatsApp mesajı 1–2 sn içinde `notifications.tick` olarak konsolda; mesaj okununca `removed` içinde. `godbless.log`'da mesaj metni yok.

- [ ] **Adım 6: Commit**

```bash
git add src
git commit -m "Bildirim kaynagini ve fark almayi ekle"
```

---

### Task 7 (Görev 7): Oyun algılama ve performans modu

**Dosyalar:**
- Oluştur: `src/Godbless.Core/Game/GameDetector.cs`, `src/Godbless.Core/Perf/PerfModePolicy.cs`
- Oluştur: `src/Godbless/Game/GameSignalSource.cs`, `src/Godbless/Perf/PerfModeApplier.cs`
- Değiştir: `src/Godbless/AppHost.cs`
- Test: `src/Godbless.Tests/Game/GameDetectorTests.cs`, `src/Godbless.Tests/Perf/PerfModePolicyTests.cs`

Spec notu: spec 11.3 oyun algılama durum makinesini Vitest altında sayıyor; performans garantisi C#'ta olduğu için (spec 4.1) makine C#'ta, testleri xUnit'te. Arayüz yalnızca `game.state`'e göre profil değiştirir (Görev 14).

**Arayüzler:**
- Üretir:
  - `public enum QunsState { NotPresent = 1, Busy = 2, RunningD3DFullScreen = 3, PresentationMode = 4, AcceptsNotifications = 5, QuietTime = 6, App = 7 }`
  - `public sealed record GameSignal(QunsState Quns, string? ForegroundProcess, bool CoversMonitor, bool OnPrimary, DateTimeOffset At)`
  - `public sealed record GameState(bool Active, string? Process)`
  - `public sealed class GameDetector(IEnumerable<string> exceptions, TimeSpan exitDelay /* 5 sn */)` · `GameState Update(GameSignal s, Func<string, bool> isProcessAlive)` · `void SetExceptions(IEnumerable<string>)`
  - `public enum PerfMode { Normal, Game }` · `public sealed record PerfSettings(bool BelowNormalPriority, bool EcoQoS, bool LowMemoryTarget, bool SendTimeline)`
  - `public sealed class PerfModePolicy` · `PerfMode Requested`, `bool GameActive`, `bool AutoPaused` (ayarlanabilir) · `PerfMode Effective` · `static PerfSettings For(PerfMode)`
  - `AppHost.Perf` (`PerfModePolicy`), `AppHost.PerfChanged` olayı (Görev 8 zaman çizelgesini buna göre keser)

Kurallar: Giriş = `RunningD3DFullScreen` ve `OnPrimary`, **veya** `Busy` ve `CoversMonitor` ve `OnPrimary` ve süreç istisnada değil (büyük/küçük harf duyarsız, `.exe`siz). Girişte süreç adı saklanır. Çıkış = durum `Busy`/`RunningD3DFullScreen` dışında **kesintisiz 5 sn** kalırsa veya saklanan süreç artık yaşamıyorsa (anında). `Effective = (GameActive && !AutoPaused) ? Game : Requested`. `For(Game) = (true, true, true, false)`, `For(Normal) = (false, false, false, true)`.

- [ ] **Adım 1: Başarısız testleri yaz**

```csharp
[Fact] public void Exclusive_fullscreen_on_primary_enters()          // RunningD3DFullScreen, "cs2", OnPrimary → Active, Process "cs2"
[Fact] public void Borderless_covering_primary_enters()              // Busy, covers, primary, "cs2" → Active
[Fact] public void Fullscreen_browser_is_excepted()                  // Busy, covers, primary, "opera" → not Active
[Fact] public void Desktop_with_accepts_does_not_enter()             // AcceptsNotifications, "explorer", covers → not Active
[Fact] public void Game_on_side_screen_does_not_enter()              // Busy, covers, OnPrimary false → not Active
[Fact] public void Busy_alt_tab_keeps_active()                       // aktifken Busy + öndeki "claude" → Active kalır
[Fact] public void Exits_after_five_seconds_of_accepts()             // t..t+4.9s Accepts → Active; t+5s → not Active
[Fact] public void Short_accepts_flicker_does_not_exit()             // 3 sn Accepts sonra Busy → Active
[Fact] public void Process_exit_exits_immediately()                  // isProcessAlive("cs2") false → not Active
[Fact] public void Effective_is_game_while_game_active()
[Fact] public void Auto_paused_keeps_requested_mode()
[Fact] public void Requested_game_stays_game_after_game_ends()
```

- [ ] **Adım 2: Başarısız olduğunu gör** — Run: `dotnet test src/Godbless.Tests --filter "FullyQualifiedName~Game|FullyQualifiedName~Perf"` · Expected: FAIL

- [ ] **Adım 3: `GameDetector` ve `PerfModePolicy`'yi yaz, testlerin geçtiğini gör** — Expected: PASS

- [ ] **Adım 4: Sinyal kaynağını ve uygulayıcıyı yaz, bağla**

`GameSignalSource` (1 sn): `SHQueryUserNotificationState`, `GetForegroundWindow` → süreç adı, `GetWindowRect` + `MonitorFromWindow`/`GetMonitorInfo` (`rcMonitor` tam kaplama, `MONITORINFOF_PRIMARY`). Durum değişince `game.state`; `PerfModePolicy.GameActive` güncellenir. `PerfModeApplier`: `Effective` değişince kendi süreci ve `CoreWebView2Environment.GetProcessInfos()` süreçlerine öncelik (`BelowNormal`/`Normal`) ve EcoQoS (`SetProcessInformation(ProcessPowerThrottling)`, `EXECUTION_SPEED` maskesi), `CoreWebView2.MemoryUsageTargetLevel` (`Low`/`Normal`); `perf.mode` gönderir; WebView2 yeniden yüklenince yeniden uygular. Komutlar: `perf.setMode` → `Requested`; `game.setExceptions` → `GameDetector.SetExceptions`. `ui.ready` → `game.state`, `perf.mode`, `auto.paused`.

- [ ] **Adım 5: Elle doğrula**

Expected: CS2 tam ekran açılınca 1–2 sn içinde `game.state { active: true }` ve `perf.mode game`; Görev Yöneticisi'nde godbless ve msedgewebview2 süreçlerinde verimlilik modu yaprağı ve "Normalin altında" öncelik. CS2 kapanınca anında `normal`. Opera'da tam ekran YouTube oyun sayılmaz.

- [ ] **Adım 6: Commit**

```bash
git add src
git commit -m "Oyun algilama ve performans modunu ekle"
```

---

### Task 8 (Görev 8): Medya

**Dosyalar:**
- Oluştur: `src/Godbless.Core/Media/MediaStatusMapper.cs`
- Oluştur: `src/Godbless/Media/MediaAdapter.cs`, `src/Godbless/Media/MediaArt.cs`
- Değiştir: `src/Godbless/AppHost.cs`
- Test: `src/Godbless.Tests/Media/MediaStatusMapperTests.cs`

**Arayüzler:**
- Tüketir: `MediaStateEvent`, `MediaRemovedEvent`, `MediaArtEvent`, `MediaCommandCommand` (Görev 2); `KnownAumids` (Görev 6); `AppHost.PerfChanged`, `PerfSettings.SendTimeline` (Görev 7).
- Üretir: `public static string MediaStatusMapper.Map(int playbackStatus)` — 4 → `"playing"`, 5 → `"paused"`, diğerleri → `"stopped"`.

- [ ] **Adım 1: Başarısız testi yaz**

```csharp
[Theory] [InlineData(4, "playing")] [InlineData(5, "paused")] [InlineData(0, "stopped")] [InlineData(2, "stopped")] [InlineData(3, "stopped")]
public void Maps_playback_status(int status, string expected)
```

- [ ] **Adım 2: Başarısız olduğunu gör, `MediaStatusMapper`'ı yaz, geçtiğini gör**

Run: `dotnet test src/Godbless.Tests --filter "FullyQualifiedName~MediaStatusMapper"` · Expected: önce FAIL, sonra PASS

- [ ] **Adım 3: `MediaAdapter`'ı yaz ve bağla**

Ek (2026-11-08, spec 7.1 — PhoneBox `MediaMonitor.cs`'ten uyarlanır, MIT notu `THIRD-PARTY-NOTICES.md`'ye): kapak gelmediyse parça başına en fazla 8 deneme (Spotify geç verir); çalma konumu `LastUpdatedTime`'dan geçen süre eklenerek hesaplanır, yıl ≤ 2000 ise hesaplanmaz; oturum yokken `playPause` medya tuşu (`VK_MEDIA_PLAY_PAUSE`) gönderir; `RequestAsync` sonucu hata verirse yönetici bir sonraki olayda yeniden istenir.

`GlobalSystemMediaTransportControlsSessionManager.RequestAsync()`; `SessionsChanged`, `CurrentSessionChanged`, oturum başına `MediaPropertiesChanged`, `PlaybackInfoChanged`, `TimelinePropertiesChanged` (yalnızca `SendTimeline` true iken gönderilir). `sessionId` = `SourceAppUserModelId` (ayrıca `KnownAumids`'e eklenir); `app` = `AppInfo` görünen adı, okunamazsa `sessionId`. Parça değişince kapak `MediaArt.ToDataUrl(stream)`: en uzun kenar 128 px PNG, 200 KB'ı aşarsa gönderilmez. `media.command` → `TryTogglePlayPauseAsync` / `TrySkipNextAsync` / `TrySkipPreviousAsync` (eşleşen oturum yoksa kayıt + yok say). `ui.ready` → tüm oturumların `media.state`'i ve kapakları.

- [ ] **Adım 4: Elle doğrula**

Expected: Spotify'da şarkı değişince 1 sn içinde `media.state` ve `media.art`; Debug konsolundan `media.command playPause` Spotify'ı durdurur; tarayıcıda YouTube açılınca ikinci oturum gelir, `isCurrent` değişir.

- [ ] **Adım 5: Commit**

```bash
git add src
git commit -m "Medya oturumlarini ve komutlarini ekle"
```

---

### Task 9 (Görev 9): Uygulamayı öne getirme, kısayollar, tepsi, Windows ile başlama

**Dosyalar:**
- Oluştur: `src/Godbless.Core/Launch/AumidValidator.cs`
- Oluştur: `src/Godbless/Launch/AppLauncher.cs`, `src/Godbless/Hotkeys/HotkeyService.cs`, `src/Godbless/Tray/TrayMenu.cs`, `src/Godbless/Startup/AutoStart.cs`, `src/Godbless/Assets/godbless.ico`, `tools/make-icon.ps1`
- Değiştir: `src/Godbless/AppHost.cs`
- Test: `src/Godbless.Tests/Launch/AumidValidatorTests.cs`

**Arayüzler:**
- Tüketir: `KnownAumids` (Görev 6); `HotkeyParser` (Görev 2); `PerfModePolicy.AutoPaused` (Görev 7); `ShellForm.BringToFrontNoActivate()` (Görev 5); `AppFocusCommand`, `HotkeysSetCommand`, `AutostartSetCommand`, `TraySetProfilesCommand`, `TraySetHiddenCommand`, `OpenNotificationSettingsCommand`, `HotkeyPressedEvent`, `HotkeysStatusEvent`, `TrayActionEvent`, `AutoPausedEvent`, `ShellStatusEvent` (Görev 2).
- Üretir: `public static bool AumidValidator.IsAllowed(string aumid, KnownAumids known)` — `^[A-Za-z0-9._!\-]{1,256}$` **ve** `known.Contains(aumid)`.

- [ ] **Adım 1: Başarısız testleri yaz**

```csharp
[Fact] public void Known_whatsapp_aumid_is_allowed()  // "5319275A.WhatsAppDesktop_cv1g1gvanyjgm!App" (known) → true
[Fact] public void Valid_but_unknown_is_rejected()    // "com.squirrel.Discord.Discord" (bilinmiyor) → false
[Theory] [InlineData("a & calc")] [InlineData("..\\x")] [InlineData("")] [InlineData("shell:AppsFolder\\x")]
public void Injection_like_values_are_rejected(string s) // known'a eklenmiş olsa bile → false
```

- [ ] **Adım 2: Başarısız olduğunu gör, `AumidValidator`'ı yaz, geçtiğini gör**

Run: `dotnet test src/Godbless.Tests --filter "FullyQualifiedName~AumidValidator"` · Expected: önce FAIL, sonra PASS

- [ ] **Adım 3: Adaptörleri yaz ve bağla**

- `app.focus` → `IsAllowed` ise `explorer.exe "shell:AppsFolder\<aumid>"` (`UseShellExecute = false`); değilse kayıt + yok say.
- `HotkeyService`: `RegisterHotKey(shell.Handle, id, mods | MOD_NOREPEAT, vk)`; `WM_HOTKEY` → `hidden`/`nextProfile` için `hotkey.pressed`, `focusPanel` için `BringToFrontNoActivate()`. `hotkeys.set` → tümünü kaldırıp yeniden kaydet, `hotkeys.status` gönder.
- `TrayMenu` (`NotifyIcon`, ikon `godbless.ico`): profil öğeleri (seçili olan işaretli) → `tray.action profile`; ayırıcı; "Gizli mod" (işaret `tray.setHidden`'dan) → `tray.action hidden`; "Otomatik geçişi duraklat" (C#'ta tutulur) → `AutoPaused` + `auto.paused`; "Paneli öne getir"; "Ayarlar" → `tray.action settings`; ayırıcı; "Çıkış". İpucu metni `godbless`; `shell.status` görünmezse `godbless · Panel gizli: ekran bağlı değil`. WebView2 çöküş sınırı aşılırsa ipucu `godbless · Arayüz durdu, yeniden başlatın`.
- `AutoStart`: `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` değeri `godbless` = `"<exe yolu>"`; `autostart.set` ekler/siler.
- `system.openNotificationSettings` → `Process.Start(new ProcessStartInfo("ms-settings:privacy-notifications") { UseShellExecute = true })`.
- `tools/make-icon.ps1`: System.Drawing ile 16/32/48 px; `#1D2025` yuvarlak kare üzerinde `#7AA2F7` küçük "g".

- [ ] **Adım 4: Elle doğrula**

Expected: WhatsApp bildirimi varken Debug konsolundan `app.focus` → WhatsApp öne gelir; bilinmeyen aumid yok sayılır ve kaydedilir. `Ctrl+Alt+H` konsolda `hotkey.pressed hidden`. Tepsi menüsü öğeleri çalışır. `autostart.set true` → kayıt defteri değeri oluşur, `false` → silinir.

- [ ] **Adım 5: Commit**

```bash
git add src tools
git commit -m "Uygulamayi one getirme, kisayollar, tepsi ve otomatik baslatmayi ekle"
```

---

### Task 10 (Görev 10): Bildirim çözümleyicileri

**Dosyalar:**
- Taşı: `spike/ornekler/bildirimler.json` → `ui/src/lib/notifications/fixtures/bildirimler.json` (`git mv`); `spike/BULGULAR.md` ve spec'teki bağlantıları güncelle
- Oluştur: `ui/src/lib/notifications/parse.ts`
- Test: `ui/src/lib/notifications/parse.test.ts`

**Arayüzler:**
- Tüketir: `RawNotification` (Görev 3).
- Üretir:
  - `type AppKind = 'whatsapp' | 'discord' | 'other'` · `appKind(aumid: string): AppKind` (WhatsApp: `5319275A.WhatsAppDesktop` ile başlar; Discord: `com.squirrel.Discord.Discord`)
  - `type Parsed = { conversation: string; sender: string; text: string; isGroup: boolean; isReply: boolean; mentions: string[] }`
  - `parseNotification(n: RawNotification): Parsed`
  - `stripBidi(s: string): string` — U+200E, U+200F, U+202A–U+202E, U+2066–U+2069'u siler

Kurallar spec 6.2'deki tablodur. WhatsApp yanıt önekleri: `Size yanıt verdi: `, `replied to you: `. Discord sunucu biçimi: `⁨gönderen⁩ (⁨#kanal⁩, ⁨Sunucu⁩)` → `conversation = "Sunucu #kanal"`, `sender = "gönderen"`. Etiket: `⁨@…⁩` parçaları `mentions`'a. Çıktılar `stripBidi`'den geçmiş olur.

- [ ] **Adım 1: Başarısız testleri yaz**

```ts
test.each(fixtures.ornekler)('$ad matches its beklenen', (ornek) => {
  // parseNotification({ id: 1, aumid: ornek.aumid, app: ornek.uygulama, template: ornek.sablon, texts: ornek.metinler, createdAt })
  // conversation, sender, text, isGroup, isReply (varsa) ornek.beklenen ile eşit; etiket varsa mentions içerir
})
test('outputs contain no bidi control characters')     // hiçbir örnekte /[\u200e\u2066-\u2069]/ yok
test('english reply prefix is recognized')             // "Group X", "replied to you: Person B\u200e: hi" → sender "Person B", text "hi", isReply
test('empty texts fall back to app name')              // texts [] → conversation == app, text == ''          (Gözden geçirme 2)
test('single text line becomes the conversation')      // texts ["Ahmet"] → conversation "Ahmet", text ''     (Gözden geçirme 2)
test('invisible-only line does not throw')             // texts ["\u2068\u2069", "x"] → conversation == app    (Gözden geçirme 2)
test('unknown app uses generic rule')                  // aumid "x.y", texts ["Başlık","a","b"] → conversation "Başlık", text "a b"
test('very long text is kept intact for display layer') // 10 000 karakter → hata yok, text.length 10 000
```

- [ ] **Adım 2: Başarısız olduğunu gör** — Run: `npm --prefix ui run test -- src/lib/notifications/parse` · Expected: FAIL

- [ ] **Adım 3: `parse.ts`'yi yaz** — örnekler JSON'daki `\u200e` vb. kaçışlarla gelir; testler bu dosyayı `import` eder.

- [ ] **Adım 4: Geçtiğini gör** — Expected: PASS

- [ ] **Adım 5: Commit**

```bash
git add ui spike docs
git commit -m "Bildirim cozumleyicilerini ekle"
```

---

### Task 11 (Görev 11): Bekleyenler panosu (gruplama, sayaç, düşme)

**Dosyalar:**
- Oluştur: `ui/src/lib/notifications/board.ts`, `ui/src/lib/notifications/time.ts`
- Test: `ui/src/lib/notifications/board.test.ts`, `ui/src/lib/notifications/time.test.ts`

**Arayüzler:**
- Tüketir: `parseNotification`, `appKind` (Görev 10); `RawNotification` (Görev 3).
- Üretir:
  - `type Thresholds = { warnMs: number; oldMs: number; ttlMs: number }` · `DEFAULT_THRESHOLDS = { warnMs: 30*60_000, oldMs: 3*3_600_000, ttlMs: 24*3_600_000 }`
  - `cardKey(app: string, conversation: string): string`
  - `type Card = { key; app; aumid; conversation; lastSender; lastText; count; firstAt: number; lastAt: number; ids: number[]; mentioned: boolean }`
  - `type Board = { cards: Map<string, Card>; idToKey: Map<number, string>; dismissedIds: Set<number> }`
  - `createBoard(): Board`
  - `applySnapshot(b: Board, items: RawNotification[], match: (text: string) => boolean): Board`
  - `applyTick(b: Board, tick: { added: RawNotification[]; removed: number[] }, now: number, match: (text: string) => boolean): Board`
  - `dismiss(b: Board, key: string): Board` (kartın id'leri `dismissedIds`'e; aynı id'ler snapshot'ta tekrar gelirse kart kurulmaz)
  - `sweep(b: Board, now: number, t: Thresholds): Board` (ttl aşanlar düşer)
  - `type WaitLevel = 'fresh' | 'waiting' | 'old'` · `waitLevel(card: Card, now: number, t: Thresholds): WaitLevel`
  - `formatWaiting(ms: number): string` → `< 60 sn` "şimdi", `< 60 dk` "{m} dk", aksi "{h} sa"

Kurallar spec 6.3: sayaç `added`'dan; aynı turda kart için ekleme + silme → kart kalır; ekleme olmadan kartın tüm id'leri silindiyse → kart düşer; kısmi silmede (Discord) kalan id'ler varken kart kalır ama sayaç değişmez. `firstAt` = kartın ilk bildiriminin `createdAt`'i; `lastAt` = son eklenenin. `match` true dönen metin `mentioned = true` yapar (kart düşene kadar kalır).

- [ ] **Adım 1: Başarısız testleri yaz**

```ts
// Olay dizileri fixtures/bildirimler.json → olay_dizileri'nden; "t" saniye cinsinden now'a çevrilir
test('whatsapp replacement keeps card and increments count')    // t=6'da count 2; t=20'de kart yok
test('discord accumulation and read drops only that card')      // t=20 özel kart count 2; t=30 özel kart yok, sunucu kartı var; t=39 hiç kart yok
test('snapshot builds cards with counts per conversation')
test('dismiss removes card and snapshot does not resurrect it')
test('new message after dismiss creates a fresh card')
test('wait levels follow thresholds')                         // 29 dk fresh, 30 dk waiting, 3 sa old
test('sweep drops cards older than ttl')                       // 24 sa + 1 ms → düşer
test('sweep after a big clock jump uses the new now')          // now 2 gün ileri → kartlar düşer, hata yok  (Gözden geçirme 3)
test('keyword match marks card as mentioned')
test('formatWaiting')                                          // 30_000 "şimdi", 12*60_000 "12 dk", 2*3_600_000 "2 sa"
```

- [ ] **Adım 2: Başarısız olduğunu gör** — Run: `npm --prefix ui run test -- src/lib/notifications/board src/lib/notifications/time` · Expected: FAIL
- [ ] **Adım 3: `board.ts` ve `time.ts`'yi yaz** (saf fonksiyonlar; `Board` değiştirilmeden yenisi döner)
- [ ] **Adım 4: Geçtiğini gör** — Expected: PASS
- [ ] **Adım 5: Commit**

```bash
git add ui
git commit -m "Bekleyenler panosunu ekle: gruplama, sayac ve dusme kurallari"
```

---

### Task 12 (Görev 12): Öncelik kuralları, anahtar kelime ve sıralama

**Dosyalar:**
- Oluştur: `ui/src/lib/notifications/rules.ts`
- Test: `ui/src/lib/notifications/rules.test.ts`

**Arayüzler:**
- Tüketir: `Card`, `cardKey`, `waitLevel`, `Thresholds` (Görev 11); `stripBidi` (Görev 10).
- Üretir:
  - `type Priority = 'important' | 'normal' | 'silent'`
  - `type Rules = { byKey: Record<string, Priority>; keywords: string[] }` · `DEFAULT_RULES = { byKey: {}, keywords: [] }`
  - `setPriority(r: Rules, key: string, p: Priority): Rules` (`normal` kuralı siler)
  - `keywordMatcher(keywords: string[]): (text: string) => boolean` — `toLocaleLowerCase('tr-TR')` + `stripBidi`, alt dize eşleşmesi; boş kelimeler yok sayılır
  - `priorityOf(c: Card, r: Rules): Priority` — `mentioned` ise `important`, değilse kural, yoksa `normal`
  - `type BoardView = { important: Card[]; normal: Card[]; old: Card[]; silent: { conversations: number; messages: number } }`
  - `buildView(cards: Card[], r: Rules, now: number, t: Thresholds): BoardView` — `old` yalnızca normal kartlardan `waitLevel === 'old'` olanlar; her listede `lastAt` azalan

- [ ] **Adım 1: Başarısız testleri yaz**

```ts
test('turkish case-insensitive keyword match')   // 'ömer' ~ 'ÖMER', "Ömer'e", '@Ömer'; 'ılık' ~ 'ILIK'; 'iyi' ~ 'İYİ'   (Gözden geçirme 1)
test('keyword match ignores bidi marks')         // '\u2068@Ömer\u2069 selam' eşleşir                   (Gözden geçirme 1)
test('empty keywords never match')
test('mentioned card is important regardless of rule') // kural silent olsa bile
test('silent cards are summarized not listed')   // 3 silent kart, toplam 27 mesaj → silent { conversations: 3, messages: 27 }
test('important first then recency')
test('old section holds only normal cards older than 3h')
test('setPriority normal removes rule')
```

- [ ] **Adım 2: Başarısız olduğunu gör** — Run: `npm --prefix ui run test -- src/lib/notifications/rules` · Expected: FAIL
- [ ] **Adım 3: `rules.ts`'yi yaz**
- [ ] **Adım 4: Geçtiğini gör** — Expected: PASS
- [ ] **Adım 5: Commit**

```bash
git add ui
git commit -m "Oncelik kurallari, anahtar kelime ve siralamayi ekle"
```

---

### Task 13 (Görev 13): Hatırlatma motoru ve erteleme

**Dosyalar:**
- Oluştur: `ui/src/lib/reminders/reminders.ts`
- Test: `ui/src/lib/reminders/reminders.test.ts`

**Arayüzler:**
- Tüketir: `cardKey` (Görev 11).
- Üretir:
  - `type Snooze = { key: string; app: string; conversation: string; until: number }` (metin yok)
  - `type SnoozeChoice = '15m' | '1h' | 'evening' | { at: string /* "HH:MM" */ }`
  - `snoozeUntil(choice: SnoozeChoice, now: Date, eveningHour = 19): number` — `evening`: bugün `eveningHour:00`, geçtiyse yarın; `{ at }`: bugün o saat, geçtiyse yarın
  - `type Reminders = { pending: Snooze[]; due: Snooze[] }`
  - `addSnooze(r, s): Reminders` (aynı key varsa değiştirir) · `cancel(r, key): Reminders` · `tick(r, now): Reminders` (süresi dolanları `due`'ya taşır) · `acknowledge(r, key): Reminders` (due'dan çıkarır) · `nextAt(r): number | null`
  - `isSnoozed(r, key): boolean`

- [ ] **Adım 1: Başarısız testleri yaz**

```ts
test('15m and 1h durations')
test('evening is today 19:00 before seven')        // 2026-10-26 14:00 → 2026-10-26 19:00
test('evening rolls to tomorrow after seven')      // 19:30 → ertesi gün 19:00
test('custom time earlier than now rolls to tomorrow') // now 22:00, at "08:30" → yarın 08:30
test('tick moves overdue snoozes to due')
test('overdue after sleep are all due at once')    // 3 erteleme, now 10 saat ileri → hepsi due      (Gözden geçirme 3)
test('re-snoozing same key replaces it')
test('cancel removes pending snooze')              // yeni mesaj gelince UI cancel çağırır          (Gözden geçirme 4)
test('nextAt returns the earliest pending')
test('snooze objects carry no message text')       // Object.keys(snooze) == ['key','app','conversation','until']
```

- [ ] **Adım 2: Başarısız olduğunu gör** — Run: `npm --prefix ui run test -- src/lib/reminders` · Expected: FAIL
- [ ] **Adım 3: `reminders.ts`'yi yaz**
- [ ] **Adım 4: Geçtiğini gör** — Expected: PASS
- [ ] **Adım 5: Commit**

```bash
git add ui
git commit -m "Hatirlatma motorunu ve ertelemeyi ekle"
```

---

### Task 14 (Görev 14): Profiller, ayar modeli ve kalıcılık

**Dosyalar:**
- Oluştur: `ui/src/lib/profiles/profiles.ts`, `ui/src/lib/settings/settings.ts`, `ui/src/lib/settings/persist.ts`
- Test: `ui/src/lib/profiles/profiles.test.ts`, `ui/src/lib/settings/persist.test.ts`

**Arayüzler:**
- Tüketir: `Screen` (Görev 3); `bridge` (`store.load`, `store.save`, `store.data`, `shell.apply`, `perf.setMode`, `tray.setProfiles`); `DEFAULT_THRESHOLDS` (Görev 11); `DEFAULT_RULES` (Görev 12).
- Üretir:
  - `type ModuleId = 'clock' | 'notifications' | 'media'` · `type ModuleSize = 's' | 'm' | 'l'`
  - `type Profile = { id: string; name: string; perfMode: 'game' | 'normal'; layout: 'strip' | 'full'; screenId: string | null; edge: 'left' | 'right'; width: number; modules: { id: ModuleId; size: ModuleSize }[] }`
  - `type ProfilesState = { activeId: string; gameProfileId: string; previousId: string | null; items: Profile[] }`
  - `defaultProfiles(screens: Screen[]): ProfilesState` — ekran = ilk `primary: false` ekran (yoksa birincil); `oyun`: strip, game, right, 400, modüller `clock s, notifications l, media s`; `calisma`: full, normal, right, 400, modüller `notifications l, media m, clock m`; `activeId: 'calisma'`, `gameProfileId: 'oyun'`
  - `nextProfile(s): ProfilesState` · `selectProfile(s, id): ProfilesState`
  - `onGameState(s, active: boolean): ProfilesState` — `active` ve aktif profil oyun değilse `previousId = activeId`, `activeId = gameProfileId`; `!active` ve aktif hâlâ oyun profili ve `previousId` varsa geri döner
  - `toShellApply(p: Profile): CommandMap['shell.apply'] | null` (`screenId` null ise null)
  - `type Settings = { version: 1; skeleton: SkeletonId; keywords: string[]; thresholds: Thresholds; eveningHour: number; gameExceptions: string[]; hotkeys: { hidden: string; nextProfile: string; focusPanel: string }; autostart: boolean; firstRunDone: boolean }` · `DEFAULT_SETTINGS` (Genel kısıtlardaki değerler; `autostart: false` — kayıt defterine ancak ilk açılışta kullanıcı onaylayınca yazılır; `firstRunDone: false`)
  - `createPersist(bridge, debounceMs = 500)`: `load<K extends StoreKey>(key): Promise<{ value; restoredFromBackup }>` (JSON parse hatasında `null`), `save(key, value)` (500 ms debounce, aynı anahtarda son değer kazanır)

- [ ] **Adım 1: Başarısız testleri yaz**

```ts
test('default profiles target the first non-primary screen')  // ekranlar: ana (primary) + yan → oyun.screenId == yan.id, edge 'right', width 400
test('default profiles fall back to primary when single screen')
test('nextProfile cycles in order')
test('game start switches to game profile and remembers previous')
test('game end restores previous profile')
test('game end does not override a manual switch made during the game') // oyun sırasında elle 'calisma' seçildiyse dönüşte değişmez
test('toShellApply is null without screen')
test('persist debounces saves per key')                      // 3 hızlı save → 500 ms sonra tek store.save, son değerle
test('persist load returns null on corrupt json and passes backup flag')
```

- [ ] **Adım 2: Başarısız olduğunu gör** — Run: `npm --prefix ui run test -- src/lib/profiles src/lib/settings` · Expected: FAIL
- [ ] **Adım 3: Modülleri yaz** (`SkeletonId` için Görev 15 dosyasından tip içe aktarılır; Görev 15 önce yapılmadıysa `type SkeletonId = 'sakin' | 'kokpit' | 'sicak'` geçici olarak `settings.ts`'de tanımlanır ve Görev 15'te taşınır)
- [ ] **Adım 4: Geçtiğini gör** — Expected: PASS
- [ ] **Adım 5: Commit**

```bash
git add ui
git commit -m "Profiller, ayar modeli ve kaliciligi ekle"
```

---

### Task 15 (Görev 15): Tema altyapısı ve fontlar

**Dosyalar:**
- Oluştur: `ui/src/lib/theme/skeletons.ts`, `ui/src/lib/theme/contrast.ts`, `ui/src/lib/theme/fonts.ts`
- Değiştir: `ui/src/app.css` (token kullanımı, `.game-mode` kuralı)
- Test: `ui/src/lib/theme/skeletons.test.ts`

**Arayüzler:**
- Üretir:
  - `type SkeletonId = 'sakin' | 'kokpit' | 'sicak'`
  - `const TOKENS = ['--bg','--card','--text','--muted','--important','--warn','--ok','--accent','--font-text','--font-num','--font-clock','--radius','--border-width','--clock-size','--label-spacing'] as const`
  - `SKELETONS: Record<SkeletonId, Record<(typeof TOKENS)[number], string>>` — renkler, fontlar, köşe ve kart stili spec 8.3 tablosundan birebir (Sakin: köşe 10px, çerçeve 0; Kokpit: 3px, 1px; Sıcak: 16px, 0)
  - `applySkeleton(root: HTMLElement, id: SkeletonId): void`
  - `contrastRatio(fg: string, bg: string): number` (WCAG göreli parlaklık)
  - `fonts.ts`: `@fontsource/inter` 400/500/600, `@fontsource/jetbrains-mono` 400/500, `@fontsource/space-grotesk` 400/500, `@fontsource/instrument-serif` 400 içe aktarımları
- `app.css`: `.game-mode *, .game-mode *::before, .game-mode *::after { transition: none !important; animation: none !important; }`; tüm sayılar `font-variant-numeric: tabular-nums`; gövde ≥ 13px.

- [ ] **Adım 1: Başarısız testleri yaz**

```ts
test('every skeleton defines every token')
test('skeleton colors match spec 8.3')                 // ör. SKELETONS.sakin['--bg'] == '#121417', kokpit '--accent' == '#4FD1E8'
test.each(['sakin','kokpit','sicak'])('%s meets contrast floors on card', (id) => {
  // text/card ≥ 4.5; muted, important, warn / card ≥ 3
})
test('contrastRatio of black on white is 21')
```

- [ ] **Adım 2: Başarısız olduğunu gör** — Run: `npm --prefix ui run test -- src/lib/theme` · Expected: FAIL
- [ ] **Adım 3: Modülleri ve CSS'i yaz** (bir iskelet eşiği tutturamazsa renk değil test başarısız kalır ve kullanıcıya sorulur; spec değerleri sessizce değiştirilmez)
- [ ] **Adım 4: Geçtiğini gör** — Expected: PASS
- [ ] **Adım 5: Commit**

```bash
git add ui
git commit -m "Tema altyapisini, hazir iskeletleri ve fontlari ekle"
```

---

### Task 16 (Görev 16): Panel ve modüller

**Dosyalar:**
- Oluştur: `ui/src/lib/state/app.svelte.ts` (tüm durumu köprüye bağlayan rune deposu)
- Oluştur: `ui/src/components/Panel.svelte`, `NotificationsModule.svelte`, `NotificationCard.svelte`, `CardMenu.svelte` (öncelik + erteleme), `MediaModule.svelte`, `ClockModule.svelte`, `ProfileSwitcher.svelte`
- Değiştir: `ui/src/App.svelte`
- Test: `ui/src/components/NotificationCard.test.ts`, `ui/src/components/NotificationsModule.test.ts`, `ui/src/lib/state/app.test.ts`

**Arayüzler:**
- Tüketir: Görev 10–15'in tüm üretimleri; `bridge`.
- Üretir: `createAppState(bridge, persist, clock = () => Date.now())` — rune'larla `board`, `rules`, `reminders`, `profiles`, `settings`, `media`, `screens`, `perfMode`, `hidden`, `ready` alanları; eylemler `openCard(key)`, `dismissCard(key)`, `setPriority(key, p)`, `snooze(key, choice)`, `toggleHidden()` (ayrıca `tray.setHidden` gönderir), `selectProfile(id)` (ayrıca `shell.apply`, `perf.setMode`, `tray.setProfiles`).

Davranış (spec 5–7):
- Açılış sırası: (1) köprü kurulur kurulmaz `ui.ready` gönderilir; çekirdek `display.changed`, `notifications.access`, `notifications.snapshot`, medya, `game.state`, `perf.mode`, `auto.paused` olaylarını yollar. (2) Aynı anda `store.load` ×4. (3) Hem ekran listesi hem dört `store.data` gelince: eksik anahtarlar için `DEFAULT_SETTINGS` / `defaultProfiles(screens)` / `DEFAULT_RULES` / boş ertelemeler; ardından `shell.apply`, `perf.setMode`, `hotkeys.set`, `game.setExceptions`, `autostart.set`, `tray.setProfiles`, `tray.setHidden`. Herhangi bir `store.data` `restoredFromBackup: true` gelirse panelin üstünde sakin bir satır: "Ayarlar yedekten geri yüklendi".
- Olaylar: `notifications.tick` → `applyTick` (eşleştirici `keywordMatcher(settings.keywords)`), yeni mesaj gelen ertelenmiş kart için `cancel` (Gözden geçirme 4); `game.state` → `onGameState` → değiştiyse `shell.apply` + `perf.setMode`; `perf.mode` → kök öğede `.game-mode`; `hotkey.pressed`/`tray.action` → ilgili eylem; `shell.dropped` → aktif profilin `screenId`/`edge`'i; `power.resumed` → `sweep` + `tick(reminders, now)` (Gözden geçirme 3); `media.*` → oturum haritası.
- Zamanlayıcılar: dakikada bir (dakika sınırına hizalı) `sweep` + saat; ertelemeler için `nextAt`'e kurulan tek `setTimeout`.
- `NotificationCard`: sohbet adı, soluk uygulama ikonu, sayaç (`· 4`), önizleme (`hidden` ise `•••`; grupta `Gönderen: mesaj`), bekleme (`formatWaiting`, `waiting` seviyesinde `--warn`), önemli kartta `--important` sol kenar çizgisi. Tık → `app.focus` (aumid boşsa gönderilmez) + `dismissCard`. Sağ tık → `CardMenu`: "Önemli yap", "Sessize al", "Normale döndür", "Ertele ▸ 15 dk / 1 saat / Akşam (19:00) / Özel saat…", "Kapat". Hatırlatma kartı: "{sohbet} · {uygulama} · ertelenmişti" + "Hatırlatma" etiketi.
- `NotificationsModule`: sıra önemli → normal → "Eski" başlıklı bölüm → "Sessiz: N sohbet · M mesaj" satırı. Şerit görünümünde boyuta göre en fazla `s: 2, m: 4, l: 8` normal kart + "+k daha"; **önemli kartlar sınırsız**. Uzun metin 2 satıra kırpılır (`line-clamp`).
- `MediaModule`: şerit: "Parça · Sanatçı" + oynat/duraklat; tam: 96 px kapak, başlık, sanatçı, uygulama, ilerleme çubuğu (yalnızca normal modda saniyede bir yerel ilerletme), önceki/sonraki; birden çok oturumda küçük seçici. Başlığa tık → `app.focus(sessionId)`. Oturum yoksa "Çalan bir şey yok".
- `ClockModule`: `SS:DD` (tr-TR), tam görünümde "Pazartesi, 26 Ekim".
- `Panel`: aktif profile göre şerit (dikey yığın) veya tam (12 sütunlu ızgara; `s` 3, `m` 4, `l` 6 sütun; `grid-auto-flow: dense`); köşede `ProfileSwitcher`.

- [ ] **Adım 1: Başarısız bileşen ve durum testlerini yaz**

```ts
test('message text is rendered as plain text')       // texts ['Ali', '<img src=x onerror=alert(1)>'] → kartta metin aynen görünür, container.querySelector('img') == null
test('hidden mode masks previews but keeps names and counts')
test('click sends app.focus and dismisses the card')  // bridge mock'unda {type:'app.focus',data:{aumid}} ve kart yok
test('strip view caps normal cards but never important ones') // 3 önemli + 10 normal, boyut s → 3 önemli + 2 normal + "+8 daha"
test('silent summary line text')                      // "Sessiz: 3 sohbet · 27 mesaj"
test('new message cancels snooze and card returns')   // (Gözden geçirme 4)
test('power.resumed re-evaluates due snoozes')        // saat 10 sa ileri + power.resumed → hatırlatma kartı görünür (Gözden geçirme 3)
test('game.state switches profile and sends shell.apply and perf.setMode')
test('perf.mode game sets game-mode class on root')
```

- [ ] **Adım 2: Başarısız olduğunu gör** — Run: `npm --prefix ui run test -- src/components src/lib/state` · Expected: FAIL
- [ ] **Adım 3: Durum deposunu ve bileşenleri yaz**
- [ ] **Adım 4: Geçtiğini gör; lint ve tip denetimi** — Run: `npm --prefix ui run test`, `npm --prefix ui run lint`, `npm --prefix ui run check` · Expected: PASS, hatasız
- [ ] **Adım 5: Elle doğrula** — `npm --prefix ui run build; dotnet run --project src/Godbless`: gerçek WhatsApp/Discord mesajları kartlara dönüşür, okununca düşer; Spotify modülü çalışır; CS2 açılınca panel Oyun profiline (şerit) geçer, kapanınca döner.
- [ ] **Adım 6: Commit**

```bash
git add ui
git commit -m "Panel, bildirim, medya ve saat modullerini ekle"
```

---

### Task 17 (Görev 17): Ayarlar, ilk açılış ve düzenleme modu

**Dosyalar:**
- Oluştur: `ui/src/components/Settings.svelte`, `ProfileEditor.svelte`, `FirstRun.svelte`, `EditMode.svelte`
- Değiştir: `ui/src/lib/state/app.svelte.ts`, `ui/src/components/Panel.svelte`
- Test: `ui/src/components/Settings.test.ts`

**Arayüzler:**
- Tüketir: `createAppState` (Görev 16); `HotkeyParser` kurallarının TS karşılığı (aşağıda); `SKELETONS` (Görev 15).
- Üretir: `isValidHotkey(text: string): boolean` (`ui/src/lib/settings/hotkey.ts`; C# `HotkeyParser` ile aynı kurallar).

Davranış:
- Ayarlar paneli içinde kaydırılabilir görünüm olarak açılır (tepsi "Ayarlar", köşedeki düğme). Herhangi bir metin alanı odaklanınca `shell.keyboard { want: true }`, odak çıkınca `{ want: false }`.
- **Profiller:** liste; ekle (aktif profilin kopyası), yeniden adlandır, sil (son profil silinemez), oyun profili seçimi; alanlar: mod, şerit/tam, ekran seçici ("Ekran {index} · {width}×{height}" + "Ekranları tanı" → `shell.identify`), kenar, genişlik (320–560 kaydırıcı).
- **Tema:** üç iskelet kartı; seçim anında `applySkeleton`.
- **Bildirimler:** anahtar kelimeler (virgülle), bekleme eşikleri (dk/sa), akşam saati.
- **Oyun:** istisna listesi (satır başına süreç; geçersiz satır işaretlenir, `game.setExceptions`'a yalnız geçerliler gider).
- **Kısayollar:** üç alan; `isValidHotkey` başarısızsa alan uyarısı; `hotkeys.status`'ta `false` gelirse "Bu kısayolu başka bir program kullanıyor".
- **Windows ile başla** anahtarı → `autostart.set`.
- **Kurulum kontrol listesi:** `notifications.access` `allowed` değilse uyarı + "Çöz" düğmesi → `system.openNotificationSettings`; WhatsApp'tan metni yalnızca "Yeni mesaj" ya da "New message" olan bir bildirim gelirse bir kez "WhatsApp'ta önizleme kapalı görünüyor" ipucu.
- **İlk açılış** (`firstRunDone === false`): anahtar kelime sorusu (yer tutucu "Ömer, @Ömer"), ekran kontrolü, "Windows açılınca başlat" onay kutusu (işaretli gelir; `autostart` yalnızca kullanıcı bitir dediğinde kaydedilir ve `autostart.set` gönderilir); bitince `firstRunDone = true`.
- **Düzenleme modu** (yalnızca normal mod): modül sürükle-bırak sıralama, boyut düğmesi (S→M→L), panel tutamacı → `shell.dragStart`.

- [ ] **Adım 1: Başarısız testleri yaz**

```ts
test('isValidHotkey mirrors C# rules')               // Görev 2'deki geçerli/geçersiz örneklerin aynısı
test('invalid exception lines are not sent')         // ["cs2", "C:\\x.exe"] → game.setExceptions { processes: ['cs2'] }
test('focusing a text field requests keyboard and blur releases it')
test('last profile cannot be deleted')
test('first run asks keywords once')                 // kaydettikten sonra firstRunDone true ve tekrar görünmez
test('autostart is written only after first run is finished') // ilk açılış bitmeden autostart.set gönderilmez; bitince işaretliyse { enabled: true }
test('fix button opens notification settings')       // access 'denied' → "Çöz" tıklanınca system.openNotificationSettings
test('edit mode is unavailable in game mode')
```

- [ ] **Adım 2: Başarısız olduğunu gör** — Run: `npm --prefix ui run test -- src/components/Settings src/lib/settings` · Expected: FAIL
- [ ] **Adım 3: Bileşenleri yaz**
- [ ] **Adım 4: Geçtiğini gör; lint ve tip denetimi** — Expected: PASS
- [ ] **Adım 5: Elle doğrula** — ekran seçici + "Ekranları tanı"; paneli ana ekrana sürükleyip bırakınca profil güncellenir ve yeniden başlatmada aynı ekranda açılır; tema değişimi anında; kısayol çakışması uyarısı.
- [ ] **Adım 6: Commit**

```bash
git add ui
git commit -m "Ayarlar, ilk acilis ve duzenleme modunu ekle"
```

---

### Task 18 (Görev 18): Bütünleştirme, ölçüm ve teslim

**Dosyalar:**
- Oluştur: `build.ps1`, `README.md`, `tools/olcum.ps1`, `docs/olcumler.md`
- Değiştir: `spike/BULGULAR.md` (yalnızca bağlantılar gerekiyorsa)

- [ ] **Adım 1: `build.ps1`**

Sırayla: `npm --prefix ui ci`, `npm --prefix ui run lint`, `npm --prefix ui run test`, `npm --prefix ui run build`, `dotnet test`, `dotnet publish src/Godbless -c Release -r win-x64 --self-contained false -o publish`. Herhangi bir adım başarısızsa çıkış kodu ≠ 0.
Run: `./build.ps1` · Expected: tüm adımlar geçer, `publish/godbless.exe` ve `publish/wwwroot/index.html` var.

- [ ] **Adım 2: (kaldırıldı — kullanıcı 2026-10-26'da kare süresi ölçümünden vazgeçti; Debug ölçüm anahtarı yazılmaz)**

- [ ] **Adım 3: `tools/olcum.ps1` ile performans ölçümü**

Betik godbless ve onun WebView2 alt süreçlerinin CPU'sunu (12 iş parçacığı toplamı) ve özel belleğini 10 dk boyunca 10 sn aralıkla ölçer, ortalama/medyan/en yüksek değeri yazar.
Expected (kabul, Genel kısıtlar): oyun modu CPU < %0,5, bellek < 200 MB; normal mod CPU < %2, bellek < 300 MB. Sonuçlar tarih ve sürümle `docs/olcumler.md`'ye.

- [ ] **Adım 4: İlk gösterim odak testi (spec 11.2)**

Üç açılış yolu: oturum açılışında `Run` kaydı, masaüstü kısayolu, Gezgin'de çift tık — her birinde başka bir pencere öndeyken.
Expected: Öndeki pencere değişmez; panel odak almadan görünür.

- [ ] **Adım 5: Elle test listesi (spec 11.5)**

Monitör kablosu çıkar/tak, Gezgin'i yeniden başlat, uyku/uyanma (bekleyen erteleme varken), ekran ölçeğini değiştir, Görev Yöneticisi'nden msedgewebview2'yi sonlandır (arayüz geri gelir; 1 dk'da 3 kez sonlandırınca durur ve tepsi ipucu değişir), CS2 içinden panele tık, tam ekran YouTube (oyun sayılmaz).
Expected: hepsi spec 10'daki davranış; sonuçlar `docs/olcumler.md`'ye "Elle testler" başlığıyla.

- [ ] **Adım 6: `README.md`**

Türkçe: ne olduğu, gereksinimler (.NET 10 SDK, Node 24, WebView2 Runtime), `./build.ps1`, geliştirme (`npm --prefix ui run dev` + `GODBLESS_DEV_URL=http://localhost:5173` ile Debug çalıştırma), veri/kayıt klasörleri, bilinen sınırlar (spec 12).

- [ ] **Adım 7: Commit** (`publish/` `.gitignore`'a eklenir)

```bash
git add build.ps1 README.md tools docs src .gitignore
git commit -m "Faz 1 butunlestirme, olcum betigi ve README ekle"
```
