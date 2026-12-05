using System.Text;
using System.Text.RegularExpressions;
using Godbless.Core.Hotkeys;
using Godbless.Core.Store;

namespace Godbless.Core.Bridge;

// Arayuz → cekirdek komutlari. Tur adlari plan Gorev 2 tablosundadir; serbest dosya yolu ya da komut satiri alan komut yoktur.

public sealed record UiReadyCommand() : ICommand
{
    public bool IsValid() => true;
}

// "app.exiting" cevabi: arayuz bekleyen kayitlari gonderdi (inceleme M6).
public sealed record AppExitReadyCommand() : ICommand
{
    public bool IsValid() => true;
}

public sealed record AppFocusCommand(string Aumid) : ICommand
{
    public bool IsValid() => Aumid.Length is >= 1 and <= 256;
}

public sealed record MediaCommandCommand(string Action, string SessionId) : ICommand
{
    public bool IsValid() => Action is "playPause" or "next" or "previous" && SessionId.Length is >= 1 and <= 256;
}

public sealed record ShellApplyCommand(string ScreenId, string Layout, string Edge, int Width) : ICommand
{
    public bool IsValid() =>
        ScreenId.Length is >= 1 and <= 512
        && Layout is "strip" or "full"
        && Edge is "left" or "right"
        && Width is >= 320 and <= 560;
}

public sealed record ShellKeyboardCommand(bool Want) : ICommand
{
    public bool IsValid() => true;
}

public sealed record ShellIdentifyCommand() : ICommand
{
    public bool IsValid() => true;
}

public sealed record ShellDragStartCommand() : ICommand
{
    public bool IsValid() => true;
}

public sealed record PerfSetModeCommand(string Mode) : ICommand
{
    public bool IsValid() => Mode is "game" or "normal";
}

public sealed record StoreLoadCommand(string Key) : ICommand
{
    public bool IsValid() => JsonStore.AllowedKeys.Contains(Key);
}

public sealed record StoreSaveCommand(string Key, string Json) : ICommand
{
    public const int MaxBytes = 1_048_576;

    public bool IsValid() => JsonStore.AllowedKeys.Contains(Key) && Encoding.UTF8.GetByteCount(Json) <= MaxBytes;
}

public sealed record HotkeysSetCommand(string Hidden, string NextProfile, string FocusPanel, string QuickNote) : ICommand
{
    public bool IsValid() =>
        HotkeyParser.TryParse(Hidden, out _)
        && HotkeyParser.TryParse(NextProfile, out _)
        && HotkeyParser.TryParse(FocusPanel, out _)
        && HotkeyParser.TryParse(QuickNote, out _);
}

public sealed partial record GameSetExceptionsCommand(string[] Processes) : ICommand
{
    public bool IsValid() => Processes.Length <= 100 && Processes.All(p => ProcessName().IsMatch(p));

    [GeneratedRegex("^[A-Za-z0-9._-]{1,64}$")]
    private static partial Regex ProcessName();
}

public sealed record AutostartSetCommand(bool Enabled) : ICommand
{
    public bool IsValid() => true;
}

public sealed partial record TrayProfile(string Id, string Name)
{
    public bool IsValid() => ProfileId().IsMatch(Id) && Name.Length is >= 1 and <= 40;

    [GeneratedRegex("^[a-z0-9-]{1,32}$")]
    private static partial Regex ProfileId();
}

public sealed record TraySetProfilesCommand(TrayProfile[] Items, string ActiveId) : ICommand
{
    public bool IsValid() =>
        Items.Length is >= 1 and <= 20
        && Items.All(i => i.IsValid())
        && Items.Any(i => i.Id == ActiveId);
}

public sealed record TraySetHiddenCommand(bool On) : ICommand
{
    public bool IsValid() => true;
}

public sealed record OpenNotificationSettingsCommand() : ICommand
{
    public bool IsValid() => true;
}

// Hangi izleyicilerin calisacagi: arayuz yalnizca gorunen modullerin verisini ister (performans butcesi, spec 3.3).
public sealed record MonitorSetCommand(bool System, bool Top, bool Network, bool Privacy, bool Claude) : ICommand
{
    public bool IsValid() => true;
}
