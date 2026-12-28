using Godbless.Core.Audio;
using Godbless.Core.Claude;
using Godbless.Core.Monitoring;
using Godbless.Core.Shortcuts;
using Godbless.Core.Notifications;
using Godbless.Core.Shell;

namespace Godbless.Core.Bridge;

// Cekirdek → arayuz olaylari. Kayit adi = tur adinin PascalCase hali + Event.

public sealed record NotificationsAccessEvent(string Status);

public sealed record NotificationsSnapshotEvent(IReadOnlyList<RawNotification> Items);

public sealed record NotificationsTickEvent(IReadOnlyList<RawNotification> Added, IReadOnlyList<uint> Removed);

public sealed record MediaStateEvent(
    string SessionId,
    string App,
    string Title,
    string Artist,
    string Status,
    long? PositionMs,
    long? DurationMs,
    bool IsCurrent);

public sealed record MediaRemovedEvent(string SessionId);

public sealed record MediaArtEvent(string SessionId, string DataUrl);

// Calan parcanin sozleri; arayuz baslik + sanatciyla eslestirir. Metin yalnizca bellekte, diske yazilmaz.
public sealed record LyricsEvent(string Title, string Artist, string Status, IReadOnlyList<Godbless.Core.Media.LyricLine>? Lines, string? Plain);


public sealed record PerfModeEvent(string Mode);


public sealed record DisplayChangedEvent(IReadOnlyList<ScreenInfo> Screens);

public sealed record ShellStatusEvent(bool Visible, string? Reason);

public sealed record ShellDroppedEvent(string ScreenId, string Edge);

public sealed record HotkeyPressedEvent(string Action);

public sealed record HotkeysStatusEvent(bool Hidden, bool NextProfile, bool FocusPanel, bool QuickNote);

public sealed record TrayActionEvent(string Action, string? Id);

public sealed record StoreDataEvent(string Key, string? Json, bool RestoredFromBackup);

public sealed record PowerResumedEvent();

// Cikis basladi: arayuz bekleyen kayitlari hemen gondermeli (inceleme M6).
public sealed record AppExitingEvent();

// --- Faz 2 ---

public sealed record GpuStats(double Load, double? TempC, long VramUsedMb, long VramTotalMb);

public sealed record SystemStatsEvent(
    double? Cpu,
    long RamUsedMb,
    long RamTotalMb,
    GpuStats? Gpu,
    long UptimeSec,
    IReadOnlyList<TopProcess>? Top);

public sealed record NetworkStatsEvent(double? GatewayMs, double? InternetMs, double? InternetAvgMs, double InternetLoss, double? DownBps, double? UpBps);

public sealed record PrivacyInUseEvent(IReadOnlyList<string> Microphone, IReadOnlyList<string> Webcam);

public sealed record ClaudeSessionsEvent(IReadOnlyList<ClaudeSession> Items);

public sealed record LocalNotifyEvent(string Title, string Text, string App);

// --- Faz 3 ---

public sealed record AudioStateEvent(
    IReadOnlyList<AudioDevice> Outputs,
    AudioEndpoint? Output,
    AudioEndpoint? Input,
    IReadOnlyList<AudioApp> Apps);

public sealed record ShortcutsListEvent(IReadOnlyList<ShortcutView> Items);

// Ozel arka plan: data URL'ler (kucultulmus ve bulanik); yoksa Image/Blurred null. Luminance 0..1.
public sealed record ThemeBackgroundEvent(string? Image, string? Blurred, double Luminance);

// Baslat menusu uygulamalari (Faz 5): yalnizca ad ve belirtec.
public sealed record StartAppItem(string Token, string Name);

public sealed record ShortcutsStartAppsEvent(IReadOnlyList<StartAppItem> Items);

// --- Faz 4 ---

public sealed record AppIconEvent(string Aumid, string DataUrl);

// ReceivedAt: cekirdegin veriyi aldigi an (Unix ms); arayuz "son guncelleme" icin kullanir.
// Error: "login" (giris yok/suresi dolmus; Claude Code acilinca kendisi yeniler), "network", ya da null.
public sealed record ClaudeUsageEvent(UsageWindow? FiveHour, UsageWindow? SevenDay, long ReceivedAt, string? Error = null);

// Error: "closed" (Antigravity kapali; son degerler durur), "format" (cevap taninmadi) ya da null.
public sealed record AntigravityUsageEvent(bool Installed, IReadOnlyList<AntigravityGroup> Groups, long ReceivedAt, string? Error);

// Claude'un arac cagrisi; Args JSON metnidir. Arayuz "ai.reply" ile cevaplar.
public sealed record AiRequestEvent(int Id, string Tool, string Args);

// "off" | "busy" | "on" | "noCli" | "failed"
public sealed record AiStatusEvent(string Status);

// Muzik uygulamasinin sesinden vurus (0..1 guc) ve 3 sn'lik yumusatilmis seviye (0..1). Ses verisi gonderilmez.
public sealed record MediaBeatEvent(double Strength);

public sealed record MediaLevelEvent(double Level);

// "listening" | "unavailable" | "off"
public sealed record MediaBeatSourceEvent(string Status);

// Status: "idle" (henuz denetlenmedi) | "current" | "checking" | "downloading" | "ready" | "failed" | "unsupported". Next ve Notes (paketin icindeki yenilikler) yalnizca "ready" iken dolu.
public sealed record UpdateStateEvent(string Status, string Current, string? Next, string? Notes = null);

// 40 frekans cubugu (0-100), saniyede ~30. Ses verisi gonderilmez.
public sealed record MediaSpectrumEvent(int[] Bars);

// Fotograf kartindaki gorsellerin kimlikleri (eklenme sirasi); gorsel ayrica istenir (photos.get).
public sealed record PhotosListEvent(IReadOnlyList<string> Ids);

public sealed record PhotosDataEvent(string Id, string DataUrl);

public sealed record PhotosThumbEvent(string Id, string DataUrl);

// Status: "ok" | "loading" | "gone" | "network". Adres arayuze gonderilmez. UpdatedAt: epoch ms.
public sealed record CalendarFeedView(string Id, string Source, string Name, int Color, string Status, long? UpdatedAt);

public sealed record CalendarFeedsEvent(IReadOnlyList<CalendarFeedView> Items);

public sealed record CalendarEventView(string Feed, string Day, string EndDay, string? Start, string? End, string Title, string? Place);

public sealed record CalendarEventsEvent(IReadOnlyList<CalendarEventView> Items);

// Error: null (eklendi) | "address" | "duplicate" | "full" | "gone" | "network" | "content" | "busy"
public sealed record CalendarAddResultEvent(string? Error);
