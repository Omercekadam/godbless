# Söz halesi ve moda göre ekran kartı — Uygulama planı

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Söz kartının çevresinde kapak renklerinde, çalan müzik uygulamasının vuruşuyla atan bir hale; WebView2 çalışma modunda ekran kartıyla, oyun modunda ekran kartısız.

**Architecture:** Çekirdek, söz hedefi olan medya oturumunun sürecini Windows süreç-loopback ile dinler, saf bir dedektörle vuruş ve seviye çıkarıp köprüden yollar. Arayüz kapaktan iki renk çıkarır, haleyi bir kez çizer ve vuruşta yalnızca opaklık/ölçek oynatır. Mod değişince çekirdek arayüze kayıtları boşalttırır, tarayıcıyı yeni argümanla yeniden kurar.

**Tech Stack:** C# .NET 10 WinForms + WebView2, Core Audio COM (NuGet'siz), xUnit; Svelte 5 + TS, Vitest.

**Spec:** `docs/superpowers/specs/2026-12-06-godbless-soz-halesi-design.md`

## Global Constraints

- Kod tanımlayıcıları İngilizce, yorumlar ASCII Türkçe, arayüz metni Türkçe; `{@html}` yok.
- Ses COM arabirimleri NuGet'siz, `src/Godbless/Audio/AudioInterop.cs` tarzında (vtable sırası korunur).
- Ses verisi diske, günlüğe, ağa gitmez; günlükte süreç/şarkı adı yok.
- Köprü komutları serbest yol ya da süreç kimliği almaz.
- Testlerde medya oynatılmaz, sistem ses ayarına dokunulmaz, genel tuş basışı gönderilmez.
- Commit mesajları ASCII Türkçe, imza satırı yok; push yok.
- Oyun modunda `--disable-gpu`, normal modda GPU açık; `WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS` hepsini ezer.

## Review Focus

1. Hızlı art arda iki mod değişimi (yeniden kurulum sürerken) → son istenen mod uygulanır, çökme/çift ortam yok. (Görev 2: `ModeSwitchQueue` testi.)
2. Spotify kapanıp yeniden açılırsa → yakalama durur, yeni süreçle en geç 5 sn'de yeniden kurulur, günlük dolmaz. (Görev 4: `CaptureRetryPolicy` testi.)
3. Müzik duraklatılmışken başka uygulama (Discord/oyun) ses çıkarır → hale atmaz. (Görev 4: duraklatılınca abonelik kapanır testi; Görev 7 elle.)
4. Kaydedilmemiş not/ayar varken oyun modu açılır → kayıp yok. (Görev 2: `FlushGate` testi; Görev 3 elle.)
5. Kapaksız ya da gri kapaklı şarkı → tema vurgu rengi. (Görev 5 testi.)

---

### Task 1: Vuruş ve seviye dedektörü (Core)

**Files:**
- Create: `src/Godbless.Core/Media/BeatDetector.cs`
- Test: `src/Godbless.Tests/Media/BeatDetectorTests.cs`

**Interfaces:**
- Produces: `public sealed class BeatDetector(int sampleRate)` with `void Process(ReadOnlySpan<float> mono)`, `event Action<double>? Beat` (güç 0–1), `event Action<double>? Level` (0–1, en fazla 4/sn, yalnızca >0,05 değişimde), `void Reset()`.

- [ ] **Step 1: Write failing tests** (`BeatDetectorTests`), sentetik sinyal 48 kHz:
  - `Finds_120_bpm_bass_pulses`: 8 sn, her 500 ms'de 60 Hz sinüs darbesi (80 ms, genlik 0,8) + 0,01 gürültü → ilk 1,5 sn sonrası vuruş sayısı 12–14, ardışık vuruş aralıkları 500 ms ± 25 ms.
  - `Silence_gives_no_beats`: 5 sn sıfır → 0 vuruş.
  - `Steady_tone_gives_no_beats`: 5 sn sürekli 60 Hz → ilk 1,5 sn sonrası 0 vuruş.
  - `Refractory_blocks_beats_within_250_ms`: 100 ms aralıklı darbeler → vuruş aralıklarının hepsi ≥ 250 ms.
  - `Level_rises_from_quiet_to_loud`: 10 sn genlik 0,1 sonra 10 sn genlik 0,8 → son yayımlanan seviye > ilk yüksek bölüm öncesindeki seviye + 0,3; saniyede en fazla 4 Level olayı.
  - `Strength_is_between_0_and_1`.
- [ ] **Step 2: Run** `dotnet test src/Godbless.Tests --filter BeatDetectorTests` → FAIL (tip yok).
- [ ] **Step 3: Implement.** Sabitler: alçak geçiren tek kutup `a = exp(-2π·150/sr)`; pencere 1024 örnek; ortalama ~1,3 sn (≈ `sr*1.3/1024` pencere, halka tampon); vuruş: `e > 1.4·avg && e > SilenceFloor(1e-5) && sinceLast ≥ 250 ms`; güç `clamp((e/avg − 1.4)/(3 − 1.4), 0, 1)`; seviye: tüm bant RMS, ~3 sn kayan ortalama, son ~30 sn tepeye bölünür (tepe yavaşça söner), 250 ms'de bir değerlendirilir, 0,05 eşiği.
- [ ] **Step 4: Run tests** → PASS.
- [ ] **Step 5: Commit** `Vurus ve seviye dedektoru`.

### Task 2: Mod geçişi için saf parçalar (Core)

**Files:**
- Create: `src/Godbless.Core/Perf/GpuPolicy.cs`, `src/Godbless.Core/Shell/FlushGate.cs`
- Test: `src/Godbless.Tests/Perf/GpuPolicyTests.cs`, `src/Godbless.Tests/Shell/FlushGateTests.cs`

**Interfaces:**
- Produces:
  - `public static class GpuPolicy { string BrowserArgs(PerfMode mode); PerfMode? ReadModeFile(string? text); string ModeFileText(PerfMode mode); const string ModeFileName = "perf-mode.txt"; }` — oyun: `"--disable-gpu"`, normal: `""`; dosya metni `normal`|`game`, başka her şey `null`.
  - `public sealed class FlushGate(Action askUi)` — `void Request(bool uiReady, Action then)`, `void UiDone()`, `void TimedOut()`, `bool Pending`. Tekrar kullanılabilir (ExitHandshake gibi tek seferlik değil); bekleyen istek varken gelen yeni `Request` yalnızca `then`'i değiştirir.
  - `public sealed class ModeSwitchQueue` — `bool TryStart(PerfMode target)` (geçiş yoksa başlar, true), `PerfMode? Finish()` (bekleyen ve şu anki uygulanandan farklı son hedefi döndürür ya da null), `bool Busy`.
- [ ] **Step 1: Tests:**
  - `GpuPolicy`: `BrowserArgs(Game)=="--disable-gpu"`, `BrowserArgs(Normal)==""`; `ReadModeFile("game\n")==Game`, `ReadModeFile("x")==null`, `ReadModeFile(null)==null`.
  - `FlushGate`: UI hazır değilse `then` hemen; hazırsa `askUi` bir kez, `UiDone` sonrası `then` bir kez; `TimedOut` sonrası `then` bir kez, ardından gelen `UiDone` tekrar çağırmaz; bitmiş kapı yeniden `Request` edilebilir.
  - `ModeSwitchQueue` (Review Focus 1): Busy iken `TryStart(Game)`, `TryStart(Normal)`, `TryStart(Game)` → false; `Finish()` son hedefi (Game) döndürür; son hedef uygulanmış modla aynıysa null.
- [ ] **Step 2: Run** → FAIL.
- [ ] **Step 3: Implement** the three types.
- [ ] **Step 4: Run** `dotnet test src/Godbless.Tests` → PASS.
- [ ] **Step 5: Commit** `Mod gecisi icin GPU politikasi ve bosaltma kapisi`.

### Task 3: Moda göre tarayıcıyı yeniden kurma (App)

**Files:**
- Modify: `src/Godbless/Shell/ShellForm.cs` (`InitializeAsync`, yeni `RecreateAsync`), `src/Godbless/AppHost.cs` (`ApplyPerfIfChanged`, `app.exitReady` yönlendirmesi, başlangıç modu)
- Modify: `README.md` (GPU paragrafı), `docs/faz-4-kararlar.md` (ek)

**Interfaces:**
- Consumes: `GpuPolicy`, `FlushGate`, `ModeSwitchQueue` (Görev 2).
- Produces: `ShellForm.InitializeAsync(string browserArgs)`, `Task ShellForm.RecreateAsync(string browserArgs)` (denetimi atar, eski ortamın `BrowserProcessExited` olayını en fazla 5 sn bekler, yeni ortam kurar; `WebViewReady` yeniden tetiklenir); `event Action? ShellForm.WebViewReady` her kurulumda.
- [ ] **Step 1:** `InitializeAsync` argümanı parametre alsın; başlangıçta `GpuPolicy.ReadModeFile(data/perf-mode.txt) ?? Normal` ile hem `Perf.Requested` hem argüman belirlensin.
- [ ] **Step 2:** `RecreateAsync`: `OnProcessFailed`'daki Recreate kodu buraya taşınır ve ortak kullanılır; kasıtlı yeniden kurulum `_failures`'a bildirilmez. `ProcessInfosChanged` aboneliği `WebViewReady` içinde yeni ortama bağlanır (AppHost'taki mevcut abonelik buna taşınır).
- [ ] **Step 3:** `ApplyPerfIfChanged`: mod değişince ayarlar uygulanır (bugünkü gibi), dosyaya yazılır (`.tmp` + taşıma), sonra `ModeSwitchQueue.TryStart` → `FlushGate.Request(Shell.IsUiReady, then: RecreateAsync(BrowserArgs(mode)))`; bitince `Finish()` farklı mod döndürürse onu uygula. `app.exitReady` komutu çıkış bekleniyorsa `ExitHandshake`'e, değilse `FlushGate.UiDone`'a gider. Zaman aşımı `FlushGate.Timeout = 1,5 sn` (mevcut `_exitTimer` deseni).
- [ ] **Step 4:** Build: `dotnet build src/Godbless/Godbless.csproj` → 0 hata; `dotnet test src/Godbless.Tests` → PASS.
- [ ] **Step 5: Elle doğrula** (Debug, CDP 9229 ile; ortam değişkeni GPU argümanını ezdiği için ölçümde `--disable-gpu` yalnızca oyun modu denemesinde eklenir): oyun modunu aç/kapat → günlükte "Arayuz yeniden kuruluyor (gpu acik|kapali)"; `msedgewebview2.exe --type=gpu-process` normal modda var, oyun modunda yok (`Get-CimInstance Win32_Process` komut satırı). Not yazıp 0,5 sn içinde oyun modu → yeniden açılışta not duruyor (Review Focus 4).
- [ ] **Step 6:** README ve kararlar belgesi güncellenir. Commit `Moda gore ekran karti: gecisde arayuz yeniden kurulur`.

### Task 4: Süreç-loopback yakalama ve köprü (App + Core)

**Files:**
- Create: `src/Godbless.Core/Media/MediaProcess.cs`, `src/Godbless/Audio/LoopbackInterop.cs`, `src/Godbless/Audio/BeatCapture.cs`
- Modify: `src/Godbless.Core/Bridge/Commands.cs` (`BeatSubscribeCommand(bool On)`), `src/Godbless.Core/Bridge/Events.cs` (`MediaBeatEvent(double Strength)`, `MediaLevelEvent(double Level)`, `MediaBeatSourceEvent(string Status)`), `src/Godbless/Media/LyricsService.cs` (`event Action<MediaTrack?>? TargetChanged`, `MediaTrack? Target`), `src/Godbless/AppHost.cs`
- Test: `src/Godbless.Tests/Media/MediaProcessTests.cs`, `src/Godbless.Tests/Bridge/CommandRouterTests.cs`

**Interfaces:**
- Consumes: `BeatDetector` (Görev 1), `MediaTrack` (Lyrics.cs).
- Produces:
  - `public static class MediaProcess { (string? ExeName, string? PackageFamily) Parse(string aumid); int? PickRoot(IReadOnlyList<(int Pid, int ParentPid)> sameName); }` — `"Spotify.exe"` → exe `Spotify`; `"SpotifyAB.SpotifyMusic_zpdnekdrzrea0!Spotify"` → paket `SpotifyAB.SpotifyMusic_zpdnekdrzrea0`; geçersiz/yol içeren (`\`, `/`, `..`) → ikisi de null. `PickRoot`: ebeveyni listede olmayan ilk süreç.
  - `public sealed class CaptureRetryPolicy { bool ShouldRetry(DateTimeOffset now); void Failed(DateTimeOffset now); void Succeeded(); }` (MediaProcess.cs içinde; en fazla 5 sn'de bir, ardışık başarısızlıkta günlük yalnızca ilkinde).
  - `internal sealed class BeatCapture(IEventSink events, RollingLog log) : IDisposable` — `void SetWanted(bool on)`, `void SetTarget(MediaTrack? track)`; yalnızca `wanted && track?.Playing == true` iken yakalar; `media.beat`, `media.level`, `media.beatSource` gönderir.
  - Köprü: komut `beat.subscribe {on}`; olaylar `media.beat {strength}`, `media.level {level}`, `media.beatSource {status: 'listening'|'unavailable'|'off'}`.
- [ ] **Step 1: Tests:** `MediaProcessTests` (yukarıdaki ayrıştırma ve `PickRoot` örnekleri; `CaptureRetryPolicy`: başarısızlıktan 4 sn sonra false, 5 sn sonra true — Review Focus 2); `CommandRouterTests`: `beat.subscribe` `{"on":true}` Handled, fazladan alan InvalidData.
- [ ] **Step 2: Run** → FAIL.
- [ ] **Step 3: Implement** `MediaProcess`, `CaptureRetryPolicy`, komut/olay kayıtları.
- [ ] **Step 4: Implement** `LoopbackInterop.cs`: `ActivateAudioInterfaceAsync` (mmdevapi.dll), `AUDIOCLIENT_ACTIVATION_PARAMS`/`AUDIOCLIENT_PROCESS_LOOPBACK_PARAMS` (`PROCESS_LOOPBACK_MODE_INCLUDE_TARGET_PROCESS_TREE`), `VIRTUAL_AUDIO_DEVICE_PROCESS_LOOPBACK = "VAD\\Process_Loopback"`, `IActivateAudioInterfaceAsyncOperation`, `IActivateAudioInterfaceCompletionHandler` (+`IAgileObject`), `IAudioClient` (Initialize, GetBufferSize, Start, Stop, GetService, SetEventHandle), `IAudioCaptureClient` (GetBuffer, ReleaseBuffer, GetNextPacketSize). Biçim: 48 kHz, 2 kanal, float32 (`WAVE_FORMAT_IEEE_FLOAT`), `AUDCLNT_STREAMFLAGS_LOOPBACK | EVENTCALLBACK`, 20 ms tampon.
- [ ] **Step 5: Implement** `BeatCapture`: tek arka plan iş parçacığı (MTA), olay tutamacını bekler, paketleri mono'ya indirip `BeatDetector.Process`'e verir; süreç bulunamaz/etkinleşmezse `media.beatSource unavailable`; kapanınca COM bırakılır, `off`. `AppHost`: `beat.subscribe` → `SetWanted`; `LyricsService.TargetChanged` → `SetTarget`; `Dispose`'a eklenir. Hedef duraklayınca (`Playing=false`) yakalama durur (Review Focus 3).
- [ ] **Step 6: Run** build + tests → PASS. Elle: Spotify çalarken Debug + CDP ile `media.beat` olaylarını say (`window` üzerinde geçici dinleyici değil, `bridge.on` yerine DevTools konsolunda `chrome.webview` mesajlarını say) → saniyede ~1–3; Spotify'ı duraklat → olay yok, `beatSource off`.
- [ ] **Step 7: Commit** `Muzik uygulamasinin sesinden vurus yakalama`.

### Task 5: Kapaktan iki renk (UI)

**Files:**
- Create: `ui/src/lib/media/colors.ts`, `ui/src/lib/media/colors.test.ts`

**Interfaces:**
- Produces: `export type Rgb = [number, number, number]`; `export function dominantPair(pixels: Uint8ClampedArray, fallback: [Rgb, Rgb]): [Rgb, Rgb]` (RGBA 32×32); `export async function coverColors(dataUrl: string | undefined, fallback: [Rgb, Rgb]): Promise<[Rgb, Rgb]>` (canvas ile 32×32'ye çizer, `dominantPair`'i çağırır; hata/kapaksız → fallback).
- [ ] **Step 1: Tests:** yarısı kırmızı yarısı mavi → biri kırmızıya biri maviye yakın (ton farkı > 60°); tamamen gri ya da siyah → fallback (Review Focus 5); tek renk → ikinci renk aynı tonun daha açık/koyusu değil fallback'in ikincisi; sonuç doygunluğu ≥ 0,45, parlaklığı 0,45–0,85 aralığına kıstırılmış.
- [ ] **Step 2: Run** `npx vitest run src/lib/media/colors.test.ts` → FAIL.
- [ ] **Step 3: Implement** (12 ton kovası, s<0,25 ya da l∉[0,12;0,92] pikseller atlanır, en kalabalık iki kova arasında ≥ 2 kova mesafe).
- [ ] **Step 4: Run** → PASS. **Step 5: Commit** `Kapaktan iki baskin renk`.

### Task 6: Hale, ayar ve abonelik (UI)

**Files:**
- Modify: `ui/src/lib/bridge/types.ts`, `ui/src/lib/settings/settings.ts` (`lyricsGlow: boolean`, varsayılan true), `ui/src/lib/state/app.svelte.ts`, `ui/src/components/Panel.svelte`, `ui/src/components/Settings.svelte`, `ui/src/lib/bridge/mock.ts`
- Create: `ui/src/components/LyricsHalo.svelte`, `ui/src/lib/state/halo.test.ts`

**Interfaces:**
- Consumes: Görev 4 olayları/komutu, Görev 5 `coverColors`, `pickSession` (lyrics.ts).
- Produces: `state.beat: { source: 'listening'|'unavailable'|'off'; level: number; seq: number; strength: number }`; `LyricsHalo` props `{ app: AppState; compact: boolean }` — Panel, `data-module="lyrics"` yuvasının içinde, yuvanın arkasına (yuva dışına taşan) çizer.
- [ ] **Step 1: Tests (`halo.test.ts`):**
  - Söz modülü görünür + `lyricsGlow` açık → `beat.subscribe {on:true}`; ayar kapatılınca `{on:false}`; modül kaldırılınca `{on:false}`.
  - `media.beat {strength:0.8}` → `LyricsHalo` parıltı öğesinde `animate` bir kez çağrılır (setup.ts'deki sahte `animate`'i `vi.spyOn` ile izle); 3 vuruş → 3 çağrı; vuruşlar arasında çağrı yok.
  - `media.level {level:0.9}` → parıltının taban opaklığı > level 0,1'dekinden.
  - `media.beatSource {status:'unavailable'}` ve şarkı çalıyor → öğede `breathe` sınıfı; `listening` → yok.
  - `lyricsGlow:false` → hale öğesi render edilmez.
  - Ayar `sanitize`: eksik `lyricsGlow` → true.
- [ ] **Step 2: Run** → FAIL.
- [ ] **Step 3: Implement** `LyricsHalo.svelte`: iki katman (`.ring` 2 px kenar, `.glow` blur 16 px / compact 10 px, `will-change: transform, opacity`), renkler CSS değişkeni `--c1/--c2` (0,8 sn geçiş), vuruşta `glow.animate([{opacity: peak, transform:'scale(1.03)'},{opacity: base, transform:'scale(1)'}], {duration: 400, easing:'cubic-bezier(.2,.7,.3,1)'})`, `peak = base + 0.4·strength`, `base = 0.25 + 0.35·level`; `breathe` sınıfı 2,5 sn CSS animasyonu yalnızca `unavailable` + çalıyor; `prefers-reduced-motion` → animasyon yok. Panel: lyrics yuvası `position: relative; isolation: isolate`; halenin taşması için yuva ve sütun `overflow: visible` (yuvanın kendi içerik kaydırması iç kapta kalır). Ayarlar → Tema bölümüne "Söz kartında ışık" onay kutusu. Mock: `media.beatSource listening` ve 500 ms'de bir `media.beat`.
- [ ] **Step 4: Run** `npx vitest run`, `npx svelte-check --tsconfig ./tsconfig.app.json`, `npx eslint .` → hepsi temiz.
- [ ] **Step 5: Görsel kontrol:** `godbless-ui` önizlemesi `?tema=cam` (pane görünürken), tam ve şerit düzende ekran görüntüsü; parıltı komşu kartların yazısını kapatmıyor.
- [ ] **Step 6: Commit** `Soz kartinda muzige atan hale`.

### Task 7: Ölçüm, belgeler, birleştirme

**Files:**
- Modify: `docs/faz-4-kararlar.md`, `README.md`

- [ ] **Step 1:** `build.ps1` (panel kapalı) → UI ve C# testleri geçer, publish hazır.
- [ ] **Step 2: Ölç** (Debug, şarkı çalarken, `olc.ps1 -Seconds 40`): normal mod tam düzen hale açık (kabul: ≤ ~%2,0); oyun modu şerit hale açık ve kapalı (kabul: fark ≤ ~%1). Aşarsa spec gereği oyun modunda nefese düşür ve yeniden ölç.
- [ ] **Step 3: Elle:** Spotify duraklatılmışken bir YouTube/Discord sesi → hale atmıyor (Review Focus 3).
- [ ] **Step 4:** Ölçümler ve kararlar belgeye; README'ye hale ve GPU anlatımı. Commit `Soz halesi olcumleri ve belgeler`.
- [ ] **Step 5:** main'e `--no-ff` birleştir, dalı sil, paneli `explorer.exe publish\godbless.exe` ile yeniden aç. Push yok.
