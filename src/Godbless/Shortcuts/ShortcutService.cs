using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Godbless.Audio;
using Godbless.Core.Bridge;
using Godbless.Core.Logging;
using Godbless.Core.Shortcuts;
using Godbless.Core.Store;
using Godbless.Shell;

namespace Godbless.Shortcuts;

// Kisayol paneli (Faz 3). Kayitlar cekirdege ozel dosyada (data\shortcuts.json); kopruden yazilamaz.
// Yol gerektiren kisayollar yalnizca burada acilan Windows dosya seciciyle eklenir; arguman yoktur (spec 9).
internal sealed class ShortcutService
{
    private const string Key = "shortcuts";
    private readonly JsonStore _store;
    private readonly IEventSink _events;
    private readonly RollingLog _log;
    private readonly AudioService _audio;
    private readonly IWin32Window _owner;
    private readonly ShortcutList _list;

    public ShortcutService(string dataDir, IEventSink events, RollingLog log, AudioService audio, IWin32Window owner)
    {
        _store = new JsonStore(dataDir, keys: [Key]);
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
    }

    public void SendList() =>
        _events.Send("shortcuts.list", new ShortcutsListEvent([.. _list.Items.Select(ShortcutRules.View)]));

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
        if (_list.Add(parsed.Value, path) is null)
        {
            _log.Warn("Kisayol eklenemedi (sinir ya da gecersiz secim)");
            return;
        }
        Changed();
    }

    public void AddSite(string name, string url)
    {
        if (_list.Add(ShortcutKind.Site, url, name) is not null) Changed();
    }

    public void AddAction(string action)
    {
        if (_list.Add(ShortcutKind.Action, action) is not null) Changed();
    }

    public void Rename(string id, string name)
    {
        if (_list.Rename(id, name)) Changed();
    }

    public void Remove(string id)
    {
        if (_list.Remove(id)) Changed();
    }

    public void Move(string id, int index)
    {
        if (_list.Move(id, index)) Changed();
    }

    public void Run(string id)
    {
        var s = _list.Find(id);
        if (s is null) return;
        try
        {
            switch (s.Kind)
            {
                case ShortcutKind.Site:
                case ShortcutKind.App:
                    Start(new ProcessStartInfo(s.Target) { UseShellExecute = true });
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
            _store.Write(Key, _list.ToJson());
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
