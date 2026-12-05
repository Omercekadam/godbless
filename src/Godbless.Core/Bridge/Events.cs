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

public sealed record GameStateEvent(bool Active, string? Process);

public sealed record PerfModeEvent(string Mode);

public sealed record AutoPausedEvent(bool Paused);

public sealed record DisplayChangedEvent(IReadOnlyList<ScreenInfo> Screens);

public sealed record ShellStatusEvent(bool Visible, string? Reason);

public sealed record ShellDroppedEvent(string ScreenId, string Edge);

public sealed record HotkeyPressedEvent(string Action);

public sealed record HotkeysStatusEvent(bool Hidden, bool NextProfile, bool FocusPanel);

public sealed record TrayActionEvent(string Action, string? Id);

public sealed record StoreDataEvent(string Key, string? Json, bool RestoredFromBackup);

public sealed record PowerResumedEvent();

// Cikis basladi: arayuz bekleyen kayitlari hemen gondermeli (inceleme M6).
public sealed record AppExitingEvent();
