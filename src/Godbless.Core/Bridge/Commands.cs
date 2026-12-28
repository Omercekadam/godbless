using System.Text;
using System.Text.RegularExpressions;
using Godbless.Core.Hotkeys;
using Godbless.Core.Imaging;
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
    public const int MaxBytes = JsonStore.MaxFileBytes;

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
public sealed record MonitorSetCommand(bool System, bool Top, bool Network, bool Privacy, bool Claude, bool ClaudeUsage, bool Antigravity) : ICommand
{
    public bool IsValid() => true;
}

// Claude baglantisi (v1.5): boru acik mi, Claude Code'a kayit ve bir arac cagrisinin cevabi.
public sealed record AiListenCommand(bool On) : ICommand
{
    public bool IsValid() => true;
}

public sealed record AiRegisterCommand(bool On) : ICommand
{
    public bool IsValid() => true;
}

public sealed record AiReplyCommand(int Id, bool Ok, string Text) : ICommand
{
    public bool IsValid() => Id > 0;
}

// Sarki sozleri modulu gorunurken cekirdek calan parcanin sozlerini arar (LRCLIB).
public sealed record LyricsSubscribeCommand(bool On) : ICommand
{
    public bool IsValid() => true;
}

// --- Faz 3: ses ---

public sealed record AudioSubscribeCommand(bool On) : ICommand
{
    public bool IsValid() => true;
}

// Cihaz kimligi cekirdekte o anki listeyle de karsilastirilir.
public sealed record AudioSetDefaultCommand(string DeviceId) : ICommand
{
    public bool IsValid() => DeviceId.Length is >= 1 and <= 512;
}

public sealed partial record AudioSetVolumeCommand(string Target, string? AppId, double Volume) : ICommand
{
    public bool IsValid() => Target is "output" or "input" or "app" && double.IsFinite(Volume) && Volume is >= 0 and <= 1 && AppIdOk(Target, AppId);

    internal static bool AppIdOk(string target, string? appId) =>
        target == "app" ? appId is not null && Pid().IsMatch(appId) : appId is null;

    [GeneratedRegex("^[0-9]{1,10}$")]
    private static partial Regex Pid();
}

public sealed record AudioSetMuteCommand(string Target, string? AppId, bool Muted) : ICommand
{
    public bool IsValid() => Target is "output" or "input" or "app" && AudioSetVolumeCommand.AppIdOk(Target, AppId);
}

// --- Faz 3: kisayollar (yalnizca kimlik, yol yok; spec 9) ---

public sealed partial record ShortcutIdCommand(string Id) : ICommand
{
    public bool IsValid() => IdPattern().IsMatch(Id);

    [GeneratedRegex("^k[0-9]{1,6}$")]
    internal static partial Regex IdPattern();
}

// Uygulama/klasor/betik: cekirdek Windows dosya seciciyi acar; yol arayuzden gelmez.
public sealed record ShortcutsPickCommand(string Kind) : ICommand
{
    public bool IsValid() => Kind is "app" or "folder" or "script";
}

public sealed record ShortcutsAddSiteCommand(string Name, string Url) : ICommand
{
    public bool IsValid() => Name.Length <= Shortcuts.ShortcutRules.MaxName && Shortcuts.ShortcutRules.IsValidUrl(Url, out _);
}

public sealed record ShortcutsAddActionCommand(string Action) : ICommand
{
    public bool IsValid() => Shortcuts.ShortcutRules.Actions.Contains(Action);
}

public sealed record ShortcutsRenameCommand(string Id, string Name) : ICommand
{
    public bool IsValid() => ShortcutIdCommand.IdPattern().IsMatch(Id) && Name.Trim().Length is >= 1 and <= Shortcuts.ShortcutRules.MaxName;
}

public sealed record ShortcutsMoveCommand(string Id, int Index) : ICommand
{
    public bool IsValid() => ShortcutIdCommand.IdPattern().IsMatch(Id) && Index is >= 0 and < Shortcuts.ShortcutRules.MaxItems;
}

// --- Faz 5: grup ve Baslat menusu kisayollari ---

// Grup: yalnizca var olan kisayol kimlikleri; cekirdek kopyalar.
public sealed record ShortcutsAddGroupCommand(string Name, string[] Ids) : ICommand
{
    public bool IsValid() =>
        Name.Trim().Length is >= 1 and <= Shortcuts.ShortcutRules.MaxName
        && Ids.Length is >= 1 and <= Shortcuts.ShortcutRules.MaxGroup
        && Ids.All(i => ShortcutIdCommand.IdPattern().IsMatch(i));
}

// Baslat menusu listesi istenir; cekirdek tarar ve "s<n>" belirtecleriyle gonderir (kabuk adi arayuze gitmez).
public sealed record ShortcutsStartAppsCommand() : ICommand
{
    public bool IsValid() => true;
}

public sealed partial record ShortcutsAddStartAppCommand(string Token) : ICommand
{
    public bool IsValid() => TokenPattern().IsMatch(Token);

    [GeneratedRegex("^s[0-9]{1,4}$")]
    private static partial Regex TokenPattern();
}

// Kisayol ozel simgesi: yalnizca kimlik; dosyayi cekirdek Windows seciciyle sectirir.
public sealed record ShortcutsPickIconCommand(string Id) : ICommand
{
    public bool IsValid() => ShortcutIdCommand.IdPattern().IsMatch(Id);
}

public sealed record ShortcutsClearIconCommand(string Id) : ICommand
{
    public bool IsValid() => ShortcutIdCommand.IdPattern().IsMatch(Id);
}

// --- Tema: ozel arka plan (argumansiz; dosyayi cekirdek Windows seciciyle sectirir) ---

public sealed record ThemePickBackgroundCommand() : ICommand
{
    public bool IsValid() => true;
}

public sealed record ThemeClearBackgroundCommand() : ICommand
{
    public bool IsValid() => true;
}

// --- Faz 4 ---

// Bildirim kartindaki uygulama logosu; AUMID cekirdekte bilinen listeyle de dogrulanir.
public sealed record AppIconCommand(string Aumid) : ICommand
{
    public bool IsValid() => Aumid.Length is >= 1 and <= 256;
}

// Sistem kartina tiklaninca Gorev Yoneticisi (sabit program, parametre yok).
public sealed record OpenTaskManagerCommand() : ICommand
{
    public bool IsValid() => true;
}

// Soz karti isigi: arayuz vurus akisini ister/birakir. Hangi surecin dinlenecegini cekirdek secer (pid alinmaz).
public sealed record BeatSubscribeCommand(bool On) : ICommand
{
    public bool IsValid() => true;
}

// --- Guncelleme: argumansiz; surum ve adres arayuzden alinmaz ---

public sealed record UpdateCheckCommand() : ICommand
{
    public bool IsValid() => true;
}

public sealed record UpdateApplyCommand() : ICommand
{
    public bool IsValid() => true;
}

public sealed record UpdateSetAutoCommand(bool On) : ICommand
{
    public bool IsValid() => true;
}

// Ses spektrumu: arayuz cubuk akisini ister/birakir; dinlenecek sureci cekirdek secer.
public sealed record SpectrumSubscribeCommand(bool On) : ICommand
{
    public bool IsValid() => true;
}

// --- Fotograf karti: dosya yalnizca Windows seciciyle eklenir, arayuz yalnizca kimlik gonderir ---

public sealed record PhotosPickCommand() : ICommand
{
    public bool IsValid() => true;
}

public sealed record PhotosGetCommand(string Id) : ICommand
{
    public bool IsValid() => PhotoStore.IsId(Id);
}

// Duzenleme penceresindeki kucuk onizleme.
public sealed record PhotosThumbCommand(string Id) : ICommand
{
    public bool IsValid() => PhotoStore.IsId(Id);
}

public sealed record PhotosRemoveCommand(string Id) : ICommand
{
    public bool IsValid() => PhotoStore.IsId(Id);
}

// --- v1.4: Google / Apple / Outlook takvimi ---

// Kullanicinin yapistirdigi adres: yalnizca bilinen takvim servisleri (CalendarAddress) kabul edilir.
public sealed record CalendarAddCommand(string Url) : ICommand
{
    public bool IsValid() => Url.Length <= Calendar.CalendarAddress.MaxLength;
}

public sealed record CalendarIdCommand(string Id) : ICommand
{
    public bool IsValid() => Calendar.CalendarFeeds.IsId(Id);
}

public sealed record CalendarRefreshCommand() : ICommand
{
    public bool IsValid() => true;
}

// Servisin sabit adresli ayar sayfasini tarayicida acar.
public sealed record CalendarOpenSiteCommand(string Source) : ICommand
{
    public bool IsValid() => Source is "google" or "apple";
}

// Hava kartinda tiklanan gunun sayfasini tarayicida acar (Day: 1 = bugun).
public sealed record WeatherOpenDayCommand(double Lat, double Lon, int Day) : ICommand
{
    public bool IsValid() => Weather.WeatherPage.IsValid(Lat, Lon, Day);
}
