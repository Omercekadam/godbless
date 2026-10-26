using System.Runtime.InteropServices;
using Godbless.Core.Bridge;
using Godbless.Core.Logging;
using Godbless.Core.Shell;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace Godbless.Shell;

// Paneli tasiyan cercevesiz pencere: tiklaninca odak almaz, gorev cubugunda gorunmez, icinde WebView2.
internal sealed class ShellForm : Form, IEventSink
{
    private const string Host = "godbless.local";

    private readonly RollingLog _log;
    private readonly CommandRouter _router;
    private readonly CrashReloadPolicy _crashes = new();
    private WebView2 _web;
    private bool _uiReady;

    public ShellForm(RollingLog log, CommandRouter router)
    {
        _log = log;
        _router = router;
        Text = "godbless";
        FormBorderStyle = FormBorderStyle.None;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(0x12, 0x14, 0x17);
        _web = CreateWebView();
        Controls.Add(_web);
        ApplyTemporaryPlacement();
    }

    // Arayuz durdu (cokme siniri asildi); tepsi ipucu bunu dinler.
    public event Action? UiStopped;

    // WebView2 hazir ya da yeniden kuruldu; surec onceligi gibi ayarlar yeniden uygulanir.
    public event Action? WebViewReady;

    public CoreWebView2Environment? WebViewEnvironment { get; private set; }

    public CoreWebView2? Core => _web.CoreWebView2;

    protected override bool ShowWithoutActivation => true;

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            cp.ExStyle |= NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW;
            return cp;
        }
    }

    public async Task InitializeAsync()
    {
        _ = Handle; // pencere gizliyken de tutamac olussun
        try
        {
            var dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "godbless", "WebView2");
            WebViewEnvironment ??= await CoreWebView2Environment.CreateAsync(null, dataFolder);
            await _web.EnsureCoreWebView2Async(WebViewEnvironment);
            Configure(_web.CoreWebView2);
            _web.CoreWebView2.Navigate(StartUrl());
            WebViewReady?.Invoke();
        }
        catch (Exception ex) when (ex is WebView2RuntimeNotFoundException or COMException or InvalidOperationException)
        {
            _log.Error("WebView2 baslatilamadi", ex);
            UiStopped?.Invoke();
        }
    }

    public void MarkUiReady() => _uiReady = true;

    public void Send<T>(string type, T data)
    {
        var json = EventEnvelope.Serialize(type, data);
        if (InvokeRequired) BeginInvoke(() => Post(json));
        else Post(json);
    }

    public void ShowNoActivate()
    {
        if (!Visible) Visible = true; // ShowWithoutActivation sayesinde SW_SHOWNOACTIVATE
    }

    public void HideWindow()
    {
        if (Visible) Visible = false;
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_MOUSEACTIVATE)
        {
            m.Result = NativeMethods.MA_NOACTIVATE;
            return;
        }
        base.WndProc(ref m);
    }

    private void Post(string json)
    {
        if (!_uiReady || _web.CoreWebView2 is null) return;
        _web.CoreWebView2.PostWebMessageAsString(json);
    }

    private WebView2 CreateWebView() => new()
    {
        Dock = DockStyle.Fill,
        DefaultBackgroundColor = Color.FromArgb(0x12, 0x14, 0x17),
    };

    private void Configure(CoreWebView2 core)
    {
        var settings = core.Settings;
#if DEBUG
        settings.AreDevToolsEnabled = true;
#else
        settings.AreDevToolsEnabled = false;
        settings.AreBrowserAcceleratorKeysEnabled = false;
#endif
        settings.AreDefaultContextMenusEnabled = false;
        settings.IsZoomControlEnabled = false;
        settings.IsStatusBarEnabled = false;
        settings.IsGeneralAutofillEnabled = false;
        settings.IsPasswordAutosaveEnabled = false;

        core.SetVirtualHostNameToFolderMapping(Host, Path.Combine(AppContext.BaseDirectory, "wwwroot"), CoreWebView2HostResourceAccessKind.Deny);
        core.NavigationStarting += (_, e) =>
        {
            if (IsAllowed(e.Uri)) return;
            e.Cancel = true;
            _log.Warn("Gezinti engellendi");
        };
        core.NewWindowRequested += (_, e) => e.Handled = true;
        core.WebMessageReceived += OnWebMessage;
        core.ProcessFailed += OnProcessFailed;
    }

    private async void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        string json;
        try
        {
            json = e.TryGetWebMessageAsString();
        }
        catch (ArgumentException)
        {
            _log.Warn("Kopru: metin olmayan mesaj reddedildi");
            return;
        }

        try
        {
            var result = await _router.RouteAsync(json);
            if (result != RouteResult.Handled) _log.Warn($"Kopru: komut reddedildi ({result})");
        }
        catch (Exception ex)
        {
            _log.Error("Kopru: komut islenirken hata", ex);
        }
    }

    private async void OnProcessFailed(object? sender, CoreWebView2ProcessFailedEventArgs e)
    {
        _log.Error($"WebView2 sureci coktu ({e.ProcessFailedKind})");
        _uiReady = false;
        if (!_crashes.ShouldReload(DateTimeOffset.Now))
        {
            _log.Error("WebView2 cokme siniri asildi; arayuz durduruldu");
            UiStopped?.Invoke();
            return;
        }

        if (e.ProcessFailedKind == CoreWebView2ProcessFailedKind.BrowserProcessExited)
        {
            // Tarayici sureci gitti: denetim ve ortam yeniden kurulur.
            Controls.Remove(_web);
            _web.Dispose();
            WebViewEnvironment = null;
            _web = CreateWebView();
            Controls.Add(_web);
            await InitializeAsync();
        }
        else
        {
            _web.CoreWebView2?.Reload();
        }
    }

    private static string StartUrl()
    {
#if DEBUG
        var dev = Environment.GetEnvironmentVariable("GODBLESS_DEV_URL");
        if (!string.IsNullOrWhiteSpace(dev)) return dev;
#endif
        return $"https://{Host}/index.html";
    }

    private static bool IsAllowed(string uri)
    {
        if (!Uri.TryCreate(uri, UriKind.Absolute, out var parsed)) return false;
        if (parsed.Scheme == Uri.UriSchemeHttps && parsed.Host == Host) return true;
#if DEBUG
        var dev = Environment.GetEnvironmentVariable("GODBLESS_DEV_URL");
        if (!string.IsNullOrWhiteSpace(dev) && Uri.TryCreate(dev, UriKind.Absolute, out var devUri))
            return parsed.GetLeftPart(UriPartial.Authority) == devUri.GetLeftPart(UriPartial.Authority);
#endif
        return false;
    }

    // Gecici yerlesim (Gorev 5 degistirir): ilk birincil olmayan ekranin calisma alaninin saginda 400 px.
    private void ApplyTemporaryPlacement()
    {
        var screen = Screen.AllScreens.FirstOrDefault(s => !s.Primary) ?? Screen.PrimaryScreen!;
        var area = screen.WorkingArea;
        const int width = 400;
        Bounds = new Rectangle(area.Right - width, area.Top, width, area.Height);
    }
}
