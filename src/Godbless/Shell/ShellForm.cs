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
    private const int WS_EX_APPWINDOW = 0x00040000;

    private readonly RollingLog _log;
    private readonly CommandRouter _router;
    private readonly ProcessFailurePolicy _failures = new();
    private readonly int _appBarCallback = NativeMethods.RegisterWindowMessage("godbless.appbar");
    private readonly int _taskbarCreated = NativeMethods.RegisterWindowMessage("TaskbarCreated");
    private readonly AppBar _appBar;
    private WebView2 _web;
    private bool _uiReady;
    private bool _keyboardMode;
    private ShellLayout? _layout;
    private DateTime _lastForegroundWarn = DateTime.MinValue;
    private System.Windows.Forms.Timer? _dragTimer;

    public ShellForm(RollingLog log, CommandRouter router)
    {
        _log = log;
        _router = router;
        Text = "godbless";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        BackColor = Color.FromArgb(0x12, 0x14, 0x17);
        _web = CreateWebView();
        Controls.Add(_web);
        _appBar = new AppBar(Handle, _appBarCallback);
    }

    // Windows yerlesimi degistirdi (AppBar konumu, Gezgin yeniden basladi, DPI): son yerlesim yeniden uygulanmali.
    public event Action? PlacementInvalidated;

    // Arayuz durdu (cokme siniri asildi); tepsi ipucu bunu dinler.
    public event Action? UiStopped;

    // WebView2 hazir ya da yeniden kuruldu; surec onceligi gibi ayarlar yeniden uygulanir.
    public event Action? WebViewReady;

    // Kullanici pencereyi kapatmak istedi (Alt+F4, WM_CLOSE): uygulama butunuyle ve duzgunce kapanir.
    public event Action? CloseRequested;

    public CoreWebView2Environment? WebViewEnvironment { get; private set; }

    public CoreWebView2? Core => _web.CoreWebView2;

    protected override bool ShowWithoutActivation => true;

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        // Yalnizca pencereyi kapatmak sureci tepside askida birakirdi; kapatmayi uygulama cikisina cevir.
        // Alt+F4 (SC_CLOSE) UserClosing, Gorev Yoneticisi / dogrudan WM_CLOSE TaskManagerClosing olarak gelir.
        // Windows kapanisi gibi diger nedenler engellenmez.
        if (e.CloseReason is CloseReason.UserClosing or CloseReason.TaskManagerClosing && CloseRequested is { } close)
        {
            e.Cancel = true;
            BeginInvoke(close);
            return;
        }
        base.OnFormClosing(e);
    }

    protected override CreateParams CreateParams
    {
        get
        {
            var cp = base.CreateParams;
            // Gorev cubugu ve Alt+Tab'dan saklamak icin TOOLWINDOW (APPWINDOW olmadan) kullanilir; ShowInTaskbar=false
            // kullanilmaz, cunku WinForms o zaman pencereyi gizli bir sahibe baglar ve sahipli pencere TOPMOST'ta
            // tutunamiyordu (serit en ustte kalmiyordu, 2026-11-24).
            cp.ExStyle |= NativeMethods.WS_EX_NOACTIVATE | NativeMethods.WS_EX_TOOLWINDOW;
            cp.ExStyle &= ~WS_EX_APPWINDOW;
            return cp;
        }
    }

    public async Task InitializeAsync(string browserArgs)
    {
        _ = Handle; // pencere gizliyken de tutamac olussun
        _browserArgs = browserArgs;
        try
        {
            var dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "godbless", "WebView2");
            // Moda gore (GpuPolicy): oyun modunda --disable-gpu (panel oyunla ekran kartini paylasmaz), calisma
            // modunda ekran karti acik. WEBVIEW2_ADDITIONAL_BROWSER_ARGUMENTS ortam degiskeni bunu ezer.
            var options = new CoreWebView2EnvironmentOptions { AdditionalBrowserArguments = browserArgs };
            WebViewEnvironment ??= await CoreWebView2Environment.CreateAsync(null, dataFolder, options);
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

    private string _browserArgs = "";

    // Kasitli yeniden kurulum (mod degisimi): denetim atilir, eski tarayici sureci kapanana kadar beklenir
    // (ayni veri klasorunde farkli argumanli ikinci ortam kurulamaz), sonra yeni argumanla kurulur.
    // Cokme sayacina (ProcessFailurePolicy) yazilmaz.
    public async Task RecreateAsync(string browserArgs)
    {
        _uiReady = false;
        var env = WebViewEnvironment;
        var exited = new TaskCompletionSource();
        if (env is not null) env.BrowserProcessExited += (_, _) => exited.TrySetResult();
        Controls.Remove(_web);
        _web.Dispose();
        WebViewEnvironment = null;
        if (env is not null && await Task.WhenAny(exited.Task, Task.Delay(5000)) != exited.Task)
            _log.Warn("Eski tarayici sureci 5 sn icinde kapanmadi; yine de yeniden kuruluyor");
        _web = CreateWebView();
        Controls.Add(_web);
        await InitializeAsync(browserArgs);
    }

    public void MarkUiReady() => _uiReady = true;

    public bool IsUiReady => _uiReady;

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

    // Seritte AppBar + en ustte (ekrani kaplayan tam ekran pencere varsa onun arkasinda); tamda AppBar yok ve en
    // ustte sabit degil; gorunmezse AppBar birakilir ve gizlenir.
    public void ApplyPlacement(PlacementResult result, ShellPlacement placement)
    {
        if (!result.Visible || result.Window is null)
        {
            _layout = null;
            _appBar.Remove();
            HideWindow();
            return;
        }

        var previous = _layout;
        _layout = placement.Layout;
        const uint keep = NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE;
        if (placement.Layout == ShellLayout.Strip)
        {
            var rect = _appBar.SetPosition(placement.Edge, result.Window);
            ShowNoActivate();
            NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST, rect.X, rect.Y, rect.Width, rect.Height, NativeMethods.SWP_NOACTIVATE);
            // Gosterim sirasindaki gecikmeli mesajlar z-sirasini bozabilir; kuyruktan sonra sira bir kez daha
            // degerlendirilir (en ustte mi, tam ekran pencere varsa arkasinda mi).
            BeginInvoke(() => ApplyZOrderPolicy());
        }
        else
        {
            _appBar.Remove();
            var rect = result.Window;
            ShowNoActivate();
            // HWND_NOTOPMOST zaten en ustte olmayan pencerenin sirasini degistirmez; seritten gelindiyse en ustten indirir.
            NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_NOTOPMOST, rect.X, rect.Y, rect.Width, rect.Height, NativeMethods.SWP_NOACTIVATE);
            if (previous != ShellLayout.Full)
            {
                // Tama gecildigi anda panel bir kez one gelir, yoksa diger pencerelerin arkasinda kaybolmus gibi
                // gorunuyordu (kullanici istegi 2026-11-25). Ekrani kaplayan tam ekran pencere varsa onun arkasinda kalir.
                var cover = FullscreenDetector.Find(ScreenBounds(), Handle);
                NativeMethods.SetWindowPos(Handle, cover != IntPtr.Zero ? cover : NativeMethods.HWND_TOP, 0, 0, 0, 0, keep);
            }
        }
    }

    // Seridin pencere sirasini ZOrderPolicy'ye gore duzeltir: en ustte degilse en uste alir; ekrani kaplayan tam
    // ekran pencere varsa onun arkasina gecer. Uygulanan eylemi dondurur (kayit icin).
    public ZOrderAction ApplyZOrderPolicy()
    {
        if (_layout is not { } layout || _dragTimer is not null) return ZOrderAction.None;
        var isTopmost = (NativeMethods.GetWindowLong(Handle, NativeMethods.GWL_EXSTYLE) & NativeMethods.WS_EX_TOPMOST) != 0;
        var cover = layout == ShellLayout.Strip && Visible ? FullscreenDetector.Find(ScreenBounds(), Handle) : IntPtr.Zero;
        var action = ZOrderPolicy.Decide(layout, Visible, isTopmost, cover != IntPtr.Zero);
        const uint keep = NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE;
        if (action == ZOrderAction.Raise)
        {
            NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0, keep);
        }
        else if (action == ZOrderAction.Lower)
        {
            NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_NOTOPMOST, 0, 0, 0, 0, keep);
            NativeMethods.SetWindowPos(Handle, cover, 0, 0, 0, 0, keep); // tam ekran pencerenin hemen altina
        }
        return action;
    }

    private Rect ScreenBounds()
    {
        var b = Screen.FromHandle(Handle).Bounds;
        return new Rect(b.X, b.Y, b.Width, b.Height);
    }

    // Tam modda arkada kalan paneli odak almadan diger pencerelerin ustune cikarir.
    public void BringToFrontNoActivate() =>
        NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOP, 0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);

    // Yerlesim degismeden once (ozellikle tam moda gecerken) AppBar birakilir ki calisma alani dogru okunsun.
    public void ReleaseAppBar() => _appBar.Remove();

    // Klavye gereken alan odaklandi: pencere gecici olarak etkinlesebilir hale gelir.
    public void SetKeyboardMode(bool want)
    {
        if (_keyboardMode == want) return;
        _keyboardMode = want;
        var style = NativeMethods.GetWindowLong(Handle, NativeMethods.GWL_EXSTYLE);
        style = want ? style & ~NativeMethods.WS_EX_NOACTIVATE : style | NativeMethods.WS_EX_NOACTIVATE;
        NativeMethods.SetWindowLong(Handle, NativeMethods.GWL_EXSTYLE, style);
        if (!want) return;
        if (!BringToForeground())
        {
            // Odak zorlanmaz: zorlamak odak/blur dongusu kuruyordu (saniyede ~70 kez, 2026-11-25).
            // Pencere artik etkinlesebilir; kullanicinin bir sonraki tiklamasi onu one alir (MA_ACTIVATE).
            if (DateTime.UtcNow - _lastForegroundWarn > TimeSpan.FromSeconds(30))
            {
                _lastForegroundWarn = DateTime.UtcNow;
                _log.Warn("Klavye: pencere one alinamadi");
            }
            return;
        }
        // _web.Focus() cagrilmaz: pencere etkinlesince odak zaten WebView2'ye gecer; ayrica cagirmak odagi kap
        // pencereye cekip sayfadaki metin alanina blur gonderiyordu (klavye modu hemen kapaniyordu, 2026-11-25).
    }

    // Windows on plan kilidi yalnizca son girdiyi alan surece izin verir; metin alanina yapilan tiklama WebView2
    // surecine gittigi icin godbless sayilmaz. Sifir hareketli sahte bir fare girdisi gonderip sonra one aliriz
    // (PowerToys'un da kullandigi yol; imlec kipirdamaz, oyuna etkisi yok).
    private bool BringToForeground()
    {
        if (NativeMethods.GetForegroundWindow() == Handle) return true;
        // Not: etkinlesmede WebView2 odagi sayfanin ilk ogesine tasiyabiliyor; alan arayuzde geri odaklanir
        // (ui/src/lib/actions/keyboard.ts).
        NativeMethods.INPUT[] dummy = [new NativeMethods.INPUT { Type = 0 }];
        NativeMethods.SendInput(1, dummy, Marshal.SizeOf<NativeMethods.INPUT>());
        return NativeMethods.SetForegroundWindow(Handle);
    }

    // Paneli fare imlecini izleyerek tasir; sol tus birakilinca son konumu bildirir.
    // (WebView2 icerigi baska bir surecte oldugu icin sistemin tasima dongusu yerine imleci kendimiz izliyoruz.)
    public void StartDrag(Action<Rect> onDrop)
    {
        if (_dragTimer is not null) return;
        _appBar.Remove();
        NativeMethods.GetCursorPos(out var start);
        var offsetX = start.X - Bounds.X;
        var offsetY = start.Y - Bounds.Y;
        NativeMethods.SetWindowPos(Handle, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);

        var primary = NativeMethods.PrimaryButtonKey();
        _dragTimer = new System.Windows.Forms.Timer { Interval = 15 };
        _dragTimer.Tick += (_, _) =>
        {
            NativeMethods.GetCursorPos(out var p);
            NativeMethods.SetWindowPos(Handle, IntPtr.Zero, p.X - offsetX, p.Y - offsetY, 0, 0,
                NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE | 0x0004 /* SWP_NOZORDER */);
            if ((NativeMethods.GetAsyncKeyState(primary) & 0x8000) != 0) return;

            _dragTimer!.Dispose();
            _dragTimer = null;
            onDrop(new Rect(Bounds.X, Bounds.Y, Bounds.Width, Bounds.Height));
        };
        _dragTimer.Start();
    }

    protected override void OnDpiChanged(DpiChangedEventArgs e)
    {
        base.OnDpiChanged(e);
        PlacementInvalidated?.Invoke();
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == NativeMethods.WM_MOUSEACTIVATE)
        {
            m.Result = _keyboardMode ? NativeMethods.MA_ACTIVATE : NativeMethods.MA_NOACTIVATE;
            return;
        }
        if (m.Msg == _appBarCallback && m.WParam == NativeMethods.ABN_POSCHANGED)
        {
            PlacementInvalidated?.Invoke();
            return;
        }
        if (m.Msg == _taskbarCreated)
        {
            _appBar.Forget();
            PlacementInvalidated?.Invoke();
        }
        base.WndProc(ref m);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _appBar.Remove();
        base.Dispose(disposing);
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
        _failures.NoteAlive(); // arayuz mesaj gonderebiliyor: suren bir takilma varsa bitti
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
        var kind = e.ProcessFailedKind switch
        {
            CoreWebView2ProcessFailedKind.BrowserProcessExited => FailureKind.BrowserExited,
            CoreWebView2ProcessFailedKind.RenderProcessExited => FailureKind.RenderExited,
            CoreWebView2ProcessFailedKind.RenderProcessUnresponsive => FailureKind.RenderUnresponsive,
            _ => FailureKind.Other,
        };
        var action = _failures.Decide(kind, DateTimeOffset.Now);
        _log.Error($"WebView2 sureci hatasi ({e.ProcessFailedKind}) -> {action}");
        if (action == FailureAction.LogOnly) return;

        _uiReady = false;
        if (action == FailureAction.Stop)
        {
            _log.Error("WebView2 cokme siniri asildi; arayuz durduruldu");
            UiStopped?.Invoke();
            return;
        }

        if (action == FailureAction.Recreate)
        {
            // Tarayici sureci gitti: denetim ve ortam yeniden kurulur.
            Controls.Remove(_web);
            _web.Dispose();
            WebViewEnvironment = null;
            _web = CreateWebView();
            Controls.Add(_web);
            await InitializeAsync(_browserArgs);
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
}
