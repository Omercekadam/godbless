using System.Collections.Concurrent;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Godbless.Audio;
using Godbless.Core.Bridge;
using Godbless.Core.Imaging;
using Godbless.Core.Logging;
using Godbless.Core.Shortcuts;
using Shortcut = Godbless.Core.Shortcuts.Shortcut;
using Godbless.Core.Store;
using Godbless.Icons;
using Godbless.Imaging;
using Godbless.Shell;

namespace Godbless.Shortcuts;

// Kisayol paneli (Faz 3). Kayitlar cekirdege ozel dosyada (data\shortcuts.json); kopruden yazilamaz.
// Yol gerektiren kisayollar yalnizca burada acilan Windows dosya seciciyle eklenir; arguman yoktur (spec 9).
internal sealed class ShortcutService
{
    private const string Key = "shortcuts";
    private const string SeedKey = "shortcutsSeed";
    private const int SeedVersion = 1;
    private readonly Lock _lock = new();
    private readonly ConcurrentDictionary<string, string?> _exeOf = new(StringComparer.OrdinalIgnoreCase);
    private List<StartMenu.App> _startApps = [];
    private readonly ShortcutIconStore _iconStore;
    private readonly AppIconService _appIcons;
    private readonly Dictionary<string, (DateTime Stamp, string Url)> _iconUrls = [];
    private readonly JsonStore _store;
    private readonly IEventSink _events;
    private readonly RollingLog _log;
    private readonly AudioService _audio;
    private readonly IWin32Window _owner;
    private readonly ShortcutList _list;

    public ShortcutService(string dataDir, IEventSink events, RollingLog log, AudioService audio, IWin32Window owner, AppIconService appIcons)
    {
        _iconStore = new ShortcutIconStore(Path.Combine(dataDir, ShortcutIcons.Folder));
        _appIcons = appIcons;
        _store = new JsonStore(dataDir, keys: [Key, SeedKey]);
        _events = events;
        _log = log;
        _audio = audio;
        _owner = owner;
        StoreReadResult read;
        try
        {
            read = _store.Read(Key);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.Error("Kisayollar okunamadi", ex);
            read = new StoreReadResult(null, false);
        }
        if (read.RestoredFromBackup) log.Warn("Kisayollar yedekten geri yuklendi");
        _list = ShortcutList.FromJson(read.Json);
        // Bos/okunamayan liste temizlige girmez: bozuk dosya yuzunden butun simgeler silinmesin (son inceleme).
        if (ShortcutIcons.ShouldCleanup(readOk: _list.Items.Count > 0, read.Json)) _iconStore.Cleanup(_list.Items.Select(s => s.Id));
        if (ReadSeedVersion() < SeedVersion) Sta(SeedPresets);
    }

    public void SendList()
    {
        ShortcutView[] items;
        List<(string Id, string Target)> apps;
        lock (_lock)
        {
            items = [.. _list.Items.Select(s => ShortcutRules.View(s, IconUrl(s.Id)))];
            apps = [.. _list.Items.Where(s => s.Kind == ShortcutKind.StartApp).Select(s => (s.Id, s.Target))];
        }
        _events.Send("shortcuts.list", new ShortcutsListEvent(items));
        foreach (var (id, target) in apps) _appIcons.RequestFor("shortcut:" + id, target);
    }

    // --- ozel simge (tema plani Task 3) ---

    public void PickIcon(string id)
    {
        lock (_lock)
            if (_list.Find(id) is null) return;
        var path = PickFile("Simge seç", "Simgeler|*.png;*.jpg;*.jpeg");
        if (path is null) return;
        _ = Task.Run(() =>
        {
            try
            {
                if (!ImageRules.IsIconFile(path, new FileInfo(path).Length) || GdiImage.Decode(path, ShortcutIcons.Size) is not { } img)
                {
                    _log.Warn("Kisayol simgesi okunamadi (tur, boyut ya da bozuk dosya)");
                    return;
                }
                lock (_lock)
                {
                    if (_list.Find(id) is null) return; // bu arada silindi
                    _iconStore.Save(id, GdiImage.EncodePng(img.Bgra, img.W, img.H));
                }
                SendList();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                _log.Error("Kisayol simgesi kaydedilemedi", ex);
            }
        });
    }

    public void ClearIcon(string id)
    {
        lock (_lock) _iconStore.Delete(id);
        SendList();
    }

    // Kilit altinda cagrilir; dosya degismedikce data URL yeniden uretilmez.
    private string? IconUrl(string id)
    {
        var path = Path.Combine(_iconStore.Directory, ShortcutIcons.FileName(id));
        if (!File.Exists(path))
        {
            _iconUrls.Remove(id);
            return null;
        }
        var stamp = File.GetLastWriteTimeUtc(path);
        if (_iconUrls.TryGetValue(id, out var c) && c.Stamp == stamp) return c.Url;
        if (_iconStore.Read(id) is not { } png) return null;
        var url = BackgroundFiles.ToPngDataUrl(png);
        _iconUrls[id] = (stamp, url);
        return url;
    }

    // --- Faz 5: Baslat menusu, gruplar, hazir kisayollar ---

    public void SendStartApps() => Sta(() =>
    {
        var apps = SafeList();
        lock (_lock) _startApps = apps;
        _events.Send("shortcuts.startApps", new ShortcutsStartAppsEvent([.. apps.Select((a, i) => new StartAppItem($"s{i}", a.Name))]));
    });

    public void AddStartApp(string token)
    {
        lock (_lock)
        {
            if (!int.TryParse(token.AsSpan(1), out var i) || i < 0 || i >= _startApps.Count) return;
            var app = _startApps[i];
            if (_list.AddStartApp(app.Name, app.AppId) is null) return;
        }
        Changed();
    }

    public void AddGroup(string name, IEnumerable<string> ids)
    {
        lock (_lock)
            if (_list.AddGroup(name, ids) is null) return;
        Changed();
    }

    // Ilk acilista bir kez: makinede bulunan uygulamalarla hazir kisayollar (ShortcutPresets).
    private void SeedPresets()
    {
        var apps = SafeList();
        lock (_lock)
        {
            if (ReadSeedVersion() >= SeedVersion) return;
            ShortcutPresets.Apply(_list, apps);
            try
            {
                _store.Write(SeedKey, SeedVersion.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
            {
                _log.Error("Kisayol tohumu yazilamadi", ex);
                return;
            }
        }
        Changed();
    }

    private int ReadSeedVersion()
    {
        try
        {
            return int.TryParse(_store.Read(SeedKey).Json, out var v) ? v : 0;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return SeedVersion; // okunamiyorsa yeniden tohumlama (cift kayit) riskine girme
        }
    }

    private List<StartMenu.App> SafeList()
    {
        try
        {
            return StartMenu.List();
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            _log.Warn($"Baslat menusu okunamadi: {ex.GetType().Name}");
            return [];
        }
    }

    // Kabuk COM'u STA ister; arayuz is parcacigi bekletilmez.
    private void Sta(Action action)
    {
        var thread = new Thread(() =>
        {
            try
            {
                action();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                _log.Error("Kisayol islemi basarisiz", ex);
            }
        }) { IsBackground = true, Name = "godbless-kisayol" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    public void Pick(string kind)
    {
        var parsed = ShortcutRules.ParseKind(kind);
        string? path = parsed switch
        {
            ShortcutKind.Folder => PickFolder(),
            ShortcutKind.App => PickFile("Uygulama seç", "Uygulamalar ve kısayollar|*.exe;*.lnk;*.url;*.appref-ms"),
            ShortcutKind.Script => PickFile("Betik seç", "Betikler|*.ps1;*.bat;*.cmd"),
            _ => null,
        };
        if (path is null || parsed is null) return;
        lock (_lock)
        {
            if (_list.Add(parsed.Value, path) is null)
            {
                _log.Warn("Kisayol eklenemedi (sinir ya da gecersiz secim)");
                return;
            }
        }
        Changed();
    }

    public void AddSite(string name, string url)
    {
        lock (_lock)
            if (_list.Add(ShortcutKind.Site, url, name) is null) return;
        Changed();
    }

    public void AddAction(string action)
    {
        lock (_lock)
            if (_list.Add(ShortcutKind.Action, action) is null) return;
        Changed();
    }

    public void Rename(string id, string name)
    {
        lock (_lock)
            if (!_list.Rename(id, name)) return;
        Changed();
    }

    public void Remove(string id)
    {
        lock (_lock)
        {
            if (!_list.Remove(id)) return;
            _iconStore.Delete(id);
        }
        Changed();
    }

    public void Move(string id, int index)
    {
        lock (_lock)
            if (!_list.Move(id, index)) return;
        Changed();
    }

    public void Run(string id)
    {
        Shortcut? s;
        lock (_lock) s = _list.Find(id);
        if (s is null) return;
        // Pencere arama ve Baslat menusu COM'u STA ister; tiklama aninda arayuz bekletilmez.
        Sta(() =>
        {
            if (s.Kind == ShortcutKind.Group)
            {
                foreach (var m in s.Items ?? []) RunOne(m);
            }
            else RunOne(s);
        });
    }

    private void RunOne(Shortcut s)
    {
        try
        {
            switch (s.Kind)
            {
                case ShortcutKind.Site:
                    Start(new ProcessStartInfo(s.Target) { UseShellExecute = true });
                    break;
                case ShortcutKind.App:
                    // Aciksa one getir (Faz 5); .lnk hedefi cozulur.
                    var exe = s.Target.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? s.Target
                        : s.Target.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase) ? _exeOf.GetOrAdd(s.Target, WindowActivator.ResolveLink)
                        : null;
                    if (Focus(null, exe)) return;
                    Start(new ProcessStartInfo(s.Target) { UseShellExecute = true });
                    break;
                case ShortcutKind.StartApp:
                    if (Focus(s.Target, _exeOf.GetOrAdd(s.Target, TargetPathSafe))) return;
                    Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { $"shell:AppsFolder\\{s.Target}" }, UseShellExecute = false });
                    break;
                case ShortcutKind.Folder:
                    if (!Directory.Exists(s.Target)) { _log.Warn("Kisayol klasoru yok"); return; }
                    Start(new ProcessStartInfo("explorer.exe") { ArgumentList = { s.Target }, UseShellExecute = false });
                    break;
                case ShortcutKind.Script:
                    RunScript(s.Target);
                    break;
                case ShortcutKind.Action:
                    RunAction(s.Target);
                    break;
            }
        }
        catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or FileNotFoundException)
        {
            _log.Error("Kisayol calistirilamadi", ex); // yol kayda yazilmaz; tur ve hata yeter
        }
    }

    private static bool Focus(string? appId, string? exe)
    {
        var hwnd = WindowActivator.Find(appId, exe);
        return hwnd != IntPtr.Zero && WindowActivator.Activate(hwnd);
    }

    private string? TargetPathSafe(string appId)
    {
        try
        {
            return StartMenu.TargetPath(appId);
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException)
        {
            _log.Warn($"Uygulama hedefi okunamadi: {ex.GetType().Name}");
            return null;
        }
    }

    private void RunScript(string path)
    {
        if (!File.Exists(path)) { _log.Warn("Kisayol betigi yok"); return; }
        var dir = Path.GetDirectoryName(path)!;
        var psi = Path.GetExtension(path).Equals(".ps1", StringComparison.OrdinalIgnoreCase)
            ? new ProcessStartInfo("powershell.exe") { ArgumentList = { "-NoProfile", "-File", path } }
            : new ProcessStartInfo("cmd.exe") { ArgumentList = { "/c", path } };
        psi.UseShellExecute = false;
        psi.WorkingDirectory = dir;
        Start(psi);
    }

    private void RunAction(string action)
    {
        switch (action)
        {
            case "lock":
                LockWorkStation();
                break;
            case "screenOff":
                // Tum ekranlari kapatir; fare/klavye hareketiyle geri gelir.
                PostMessage(new IntPtr(0xFFFF), 0x0112 /* WM_SYSCOMMAND */, new IntPtr(0xF170 /* SC_MONITORPOWER */), new IntPtr(2));
                break;
            case "muteMic":
                _audio.ToggleMute("input");
                break;
            case "muteOutput":
                _audio.ToggleMute("output");
                break;
        }
    }

    private static void Start(ProcessStartInfo psi) => Process.Start(psi)?.Dispose();

    private string? PickFile(string title, string filter)
    {
        using var dialog = new OpenFileDialog
        {
            Title = title,
            Filter = filter,
            CheckFileExists = true,
            DereferenceLinks = false, // .lnk kendisi kaydedilsin
            Multiselect = false,
        };
        return dialog.ShowDialog(_owner) == DialogResult.OK ? dialog.FileName : null;
    }

    private string? PickFolder()
    {
        using var dialog = new FolderBrowserDialog { Description = "Klasör seç", UseDescriptionForTitle = true };
        return dialog.ShowDialog(_owner) == DialogResult.OK ? dialog.SelectedPath : null;
    }

    private void Changed()
    {
        try
        {
            string json;
            lock (_lock) json = _list.ToJson();
            _store.Write(Key, json);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ArgumentException)
        {
            _log.Error("Kisayollar yazilamadi", ex);
        }
        SendList();
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool LockWorkStation();

    [DllImport("user32.dll")]
    private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
}
