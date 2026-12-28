using Godbless.Audio;
using Godbless.Core.Bridge;
using Godbless.Core.Logging;
using Godbless.Core.Perf;
using Godbless.Hotkeys;
using Godbless.Icons;
using Godbless.Launch;
using Godbless.Media;
using Godbless.Monitoring;
using Godbless.Notify;
using Godbless.Perf;
using Godbless.Startup;
using Godbless.Tray;
using Godbless.Core.Notifications;
using Godbless.Core.Shell;
using Godbless.Notifications;
using Godbless.Core.Store;
using Godbless.Core.Update;
using Godbless.Shell;
using Godbless.Shortcuts;

namespace Godbless;

// Uygulamanin baglanti noktasi: kayit, depo, kopru ve pencere burada kurulur; adaptorler buraya baglanir.
internal sealed class AppHost : ApplicationContext
{
    public AppHost(IUpdateFeed feed)
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "godbless");
        Log = new RollingLog(Path.Combine(root, "logs"));
        // Cikista arayuz bekleyen kayitlari gondersin diye kisa el sikisma (inceleme M6).
        _exit = new ExitHandshake(
            askUi: () =>
            {
                Events.Send("app.exiting", new AppExitingEvent());
                _exitTimer.Start();
            },
            exit: ExitThread);
        _exitTimer.Tick += (_, _) =>
        {
            _exitTimer.Stop();
            if (_exit.Pending) Log.Warn("Arayuz cikisa cevap vermedi; beklemeden cikiliyor");
            _exit.TimedOut();
        };
        Store = new JsonStore(Path.Combine(root, "data"));
        Shell = new ShellForm(Log, Router);
        Placement = new PlacementController(Shell, Shell, Log);

        // Pencere ui.ready'de degil, ilk shell.apply'da gorunur: yerlesim bilinmeden ekranda belirmez.
        Router.Register<UiReadyCommand>("ui.ready", _ =>
        {
            Shell.MarkUiReady();
            Placement.SendScreens();
            UiReady?.Invoke();
            return Task.CompletedTask;
        });
        _flush = new FlushGate(() =>
        {
            Events.Send("app.exiting", new AppExitingEvent());
            _flushTimer.Start();
        });
        _flushTimer.Tick += (_, _) =>
        {
            _flushTimer.Stop();
            if (_flush.Pending) Log.Warn("Arayuz bosaltmaya cevap vermedi; beklemeden yeniden kuruluyor");
            _flush.TimedOut();
        };
        Router.Register<AppExitReadyCommand>("app.exitReady", _ =>
        {
            // Ayni cevap iki el sikismasinda kullanilir: cikis bekliyorsa cikis, yoksa mod gecisi oncesi bosaltma.
            if (_exit.Pending) _exit.UiDone();
            else
            {
                _flushTimer.Stop();
                _flush.UiDone();
            }
            return Task.CompletedTask;
        });
        Router.Register<ShellApplyCommand>("shell.apply", c =>
        {
            Placement.Apply(new ShellPlacement(
                c.ScreenId,
                c.Layout == "full" ? ShellLayout.Full : ShellLayout.Strip,
                c.Edge == "left" ? ShellEdge.Left : ShellEdge.Right,
                c.Width));
            return Task.CompletedTask;
        });
        Router.Register<ShellIdentifyCommand>("shell.identify", _ =>
        {
            IdentifyOverlay.ShowAll(Placement.Screens);
            return Task.CompletedTask;
        });
        Router.Register<ShellKeyboardCommand>("shell.keyboard", c =>
        {
            Shell.SetKeyboardMode(c.Want);
            return Task.CompletedTask;
        });
        Router.Register<ShellDragStartCommand>("shell.dragStart", _ =>
        {
            Shell.StartDrag(rect =>
            {
                var drop = PlacementCalculator.ResolveDrop(rect, Placement.Screens);
                if (drop is null || Placement.Current is null) return;
                var (screenId, edge) = drop.Value;
                // Arayuz profili guncelleyip shell.apply gonderecek; panel beklemeden yerine oturur.
                Placement.Apply(Placement.Current with { ScreenId = screenId, Edge = edge });
                Events.Send("shell.dropped", new ShellDroppedEvent(screenId, edge == ShellEdge.Left ? "left" : "right"));
            });
            return Task.CompletedTask;
        });
        Router.Register<StoreLoadCommand>("store.load", c =>
        {
            StoreReadResult result;
            try
            {
                result = Store.Read(c.Key);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Arayuz her anahtar icin cevap bekliyor; cevap gelmezse panel hic acilmaz (inceleme M4).
                Log.Error($"Depo okunamadi ({c.Key})", ex);
                result = new StoreReadResult(null, false);
            }
            if (result.RestoredFromBackup) Log.Warn($"Depo yedekten geri yuklendi ({c.Key})");
            Events.Send("store.data", new StoreDataEvent(c.Key, result.Json, result.RestoredFromBackup));
            return Task.CompletedTask;
        });
        Router.Register<StoreSaveCommand>("store.save", c =>
        {
            try
            {
                Store.Write(c.Key, c.Json);
            }
            catch (Exception ex) when (ex is ArgumentException or IOException or UnauthorizedAccessException)
            {
                Log.Error($"Depo yazilamadi ({c.Key})", ex);
            }
            return Task.CompletedTask;
        });

        Notifications = new NotificationSource(KnownAumids, Events, Log);
        UiReady += Notifications.OnUiReady;
        Notifications.Start();

        _perfApplier = new PerfModeApplier(Shell, Log);
        // Son uygulanan mod: ekran karti ayari tarayici kurulurken verilir, oyun profiliyle acilista cift kurulum olmasin.
        _modeFile = Path.Combine(root, "data", GpuPolicy.ModeFileName);
        _browserMode = _appliedMode = Perf.Requested = ReadModeFile() ?? PerfMode.Normal;
        Router.Register<PerfSetModeCommand>("perf.setMode", c =>
        {
            Perf.Requested = c.Mode == "game" ? PerfMode.Game : PerfMode.Normal;
            ApplyPerfIfChanged();
            return Task.CompletedTask;
        });
        UiReady += () =>
        {
            Events.Send("perf.mode", new PerfModeEvent(ModeName(_appliedMode)));
        };
        Shell.WebViewReady += () =>
        {
            _perfApplier.Apply(PerfModePolicy.For(_appliedMode));
            if (Shell.WebViewEnvironment is { } env)
                env.ProcessInfosChanged += (_, _) => _perfApplier.Apply(PerfModePolicy.For(_appliedMode));
        };
        _shellTimer.Tick += (_, _) => PollShell();
        _shellTimer.Start();

        Media = new MediaAdapter(Events, KnownAumids, Log, () => CurrentPerf).Start();
        UiReady += Media.OnUiReady;
        PerfChanged += Media.OnPerfChanged;
        Router.Register<MediaCommandCommand>("media.command", Media.CommandAsync);
        _lyrics = new LyricsService(Events, Log);
        Media.TrackSeen += _lyrics.OnTrack;
        Media.TimelineWanted = () => _lyrics.Active;
        UiReady += _lyrics.OnUiReady;
        Router.Register<LyricsSubscribeCommand>("lyrics.subscribe", c => Done(() => _lyrics.Subscribe(c.On)));
        // Soz karti isigi: sozlerin hedefi olan oturumun surec sesinden vurus.
        _beat = new BeatCapture(Events, Log);
        _lyrics.TargetChanged += _beat.SetTarget;
        Router.Register<BeatSubscribeCommand>("beat.subscribe", c => Done(() =>
        {
            if (c.On) _beat.SetTarget(_lyrics.Target);
            _beat.SetWanted(c.On);
        }));
        Router.Register<SpectrumSubscribeCommand>("spectrum.subscribe", c => Done(() =>
        {
            if (c.On) _beat.SetTarget(_lyrics.Target);
            _beat.SetSpectrum(c.On);
        }));

        // Faz 2: sistem, ag, yayinda gostergesi, Claude oturumlari ve yerel bildirim kanali.
        _monitors = new MonitorHub(Events, Log, () => _appliedMode == PerfMode.Game);
        UiReady += _monitors.OnUiReady;
        Router.Register<MonitorSetCommand>("monitor.set", c =>
        {
            _monitors.Set(c);
            _usagePoller?.SetActive(c.ClaudeUsage);
            _antigravity?.SetActive(c.Antigravity);
            return Task.CompletedTask;
        });
        _notify = new NotifyServer(Events, Log);
        // Faz 4: Claude kullanim limiti (statusLine), uygulama logolari, Gorev Yoneticisi.
        _notify.UsageReceived += u =>
        {
            _usageFromStatusLineMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            _usage = new ClaudeUsageEvent(u.FiveHour, u.SevenDay, _usageFromStatusLineMs.Value);
            Events.Send("claude.usage", _usage);
        };
        // Yedek yol: giris dosyasindaki anahtarla kullanim adresi (statusLine taze degilse).
        _usagePoller = new Claude.ClaudeUsagePoller(Log, () => _usageFromStatusLineMs, (u, error) =>
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            // Hata durumunda son bilinen yuzdeler korunur, yalnizca uyari eklenir.
            _usage = u is not null
                ? new ClaudeUsageEvent(u.FiveHour, u.SevenDay, now)
                : (_usage ?? new ClaudeUsageEvent(null, null, 0)) with { Error = error };
            Events.Send("claude.usage", _usage);
        });
        UiReady += () =>
        {
            if (_usage is { } u) Events.Send("claude.usage", u);
        };
        _antigravity = new Claude.AntigravityPoller(Log, e => Events.Send("antigravity.usage", e));
        UiReady += () => Events.Send("antigravity.usage", _antigravity.Last);
        // v1.5: Claude'un paneldeki notlara ve panoya erisimi (Ayarlar > Claude; ilk kurulumda kapali).
        _notesPipe = new Notes.NotesPipe(Events, Log);
        _connector = new Notes.ClaudeConnector(Log, s => Events.Send("ai.status", new AiStatusEvent(s)));
        Router.Register<AiListenCommand>("ai.listen", c => Done(() =>
        {
            _notesPipe.Listen(c.On);
            if (c.On) _connector.Refresh();
        }));
        Router.Register<AiRegisterCommand>("ai.register", c => Done(() => _connector.Register(c.On)));
        Router.Register<AiReplyCommand>("ai.reply", c => Done(() => _notesPipe.OnReply(c.Id, c.Ok, c.Text)));
        _icons = new AppIconService(KnownAumids, Events, Log);
        Router.Register<AppIconCommand>("app.icon", c => Done(() => _icons.Request(c.Aumid)));

        // Faz 3: ses paneli ve kisayol paneli.
        _audio = new AudioService(Events, Log, () => _appliedMode == PerfMode.Game);
        UiReady += _audio.OnUiReady;
        Router.Register<AudioSubscribeCommand>("audio.subscribe", c => Done(() => _audio.Subscribe(c.On)));
        Router.Register<AudioSetDefaultCommand>("audio.setDefault", c => Done(() => _audio.SetDefault(c.DeviceId)));
        Router.Register<AudioSetVolumeCommand>("audio.setVolume", c => Done(() => _audio.SetVolume(c.Target, c.AppId, c.Volume)));
        Router.Register<AudioSetMuteCommand>("audio.setMute", c => Done(() => _audio.SetMute(c.Target, c.AppId, c.Muted)));
        // Tema: ozel arka plan (CarPlay/Cam temalari plani).
        _background = new Theme.BackgroundService(Path.Combine(root, "data"), Events, Log, Shell);
        UiReady += _background.SendCurrent;
        Router.Register<ThemePickBackgroundCommand>("theme.pickBackground", _ => Done(_background.Pick));
        Router.Register<ThemeClearBackgroundCommand>("theme.clearBackground", _ => Done(_background.Clear));
        var photos = new Theme.PhotoService(Path.Combine(root, "data"), Events, Log, Shell);
        UiReady += photos.SendList;
        Router.Register<PhotosPickCommand>("photos.pick", _ => Done(photos.Pick));
        Router.Register<PhotosGetCommand>("photos.get", c => photos.GetAsync(c.Id));
        Router.Register<PhotosThumbCommand>("photos.thumb", c => photos.ThumbAsync(c.Id));
        Router.Register<PhotosRemoveCommand>("photos.remove", c => Done(() => photos.Remove(c.Id)));
        _calendar = new Calendar.CalendarService(Path.Combine(root, "data"), Events, Log, () => _appliedMode == PerfMode.Game);
        UiReady += _calendar.SendCurrent;
        Router.Register<CalendarAddCommand>("calendar.add", c => _calendar.AddAsync(c.Url));
        Router.Register<CalendarIdCommand>("calendar.remove", c => Done(() => _calendar.Remove(c.Id)));
        Router.Register<CalendarIdCommand>("calendar.color", c => Done(() => _calendar.NextColor(c.Id)));
        Router.Register<CalendarRefreshCommand>("calendar.refresh", _ => Done(_calendar.Refresh));
        Router.Register<CalendarOpenSiteCommand>("calendar.openSite", c => Done(() => _calendar.OpenSite(c.Source)));
        Router.Register<WeatherOpenDayCommand>("weather.openDay", c => Done(() =>
        {
            if (!Browser.Open(Core.Weather.WeatherPage.Url(c.Lat, c.Lon, c.Day))) Log.Warn("Hava sayfasi tarayicida acilamadi");
        }));
        _shortcuts = new ShortcutService(Path.Combine(root, "data"), Events, Log, _audio, Shell, _icons);
        UiReady += _shortcuts.SendList;
        Router.Register<ShortcutIdCommand>("shortcuts.run", c => Done(() => _shortcuts.Run(c.Id)));
        Router.Register<ShortcutIdCommand>("shortcuts.remove", c => Done(() => _shortcuts.Remove(c.Id)));
        Router.Register<ShortcutsPickCommand>("shortcuts.pick", c => Done(() => _shortcuts.Pick(c.Kind)));
        Router.Register<ShortcutsAddSiteCommand>("shortcuts.addSite", c => Done(() => _shortcuts.AddSite(c.Name, c.Url)));
        Router.Register<ShortcutsAddActionCommand>("shortcuts.addAction", c => Done(() => _shortcuts.AddAction(c.Action)));
        Router.Register<ShortcutsRenameCommand>("shortcuts.rename", c => Done(() => _shortcuts.Rename(c.Id, c.Name)));
        Router.Register<ShortcutsMoveCommand>("shortcuts.move", c => Done(() => _shortcuts.Move(c.Id, c.Index)));
        Router.Register<ShortcutsPickIconCommand>("shortcuts.pickIcon", c => Done(() => _shortcuts.PickIcon(c.Id)));
        Router.Register<ShortcutsClearIconCommand>("shortcuts.clearIcon", c => Done(() => _shortcuts.ClearIcon(c.Id)));
        Router.Register<ShortcutsAddGroupCommand>("shortcuts.addGroup", c => Done(() => _shortcuts.AddGroup(c.Name, c.Ids)));
        Router.Register<ShortcutsStartAppsCommand>("shortcuts.startApps", _ => Done(_shortcuts.SendStartApps));
        Router.Register<ShortcutsAddStartAppCommand>("shortcuts.addStartApp", c => Done(() => _shortcuts.AddStartApp(c.Token)));

        _launcher = new AppLauncher(KnownAumids, Log);
        Router.Register<OpenTaskManagerCommand>("system.openTaskManager", _ => Done(() => _launcher.OpenTaskManager()));
        Router.Register<AppFocusCommand>("app.focus", c =>
        {
            _launcher.Focus(c.Aumid);
            return Task.CompletedTask;
        });
        Router.Register<OpenNotificationSettingsCommand>("system.openNotificationSettings", _ =>
        {
            _launcher.OpenNotificationSettings();
            return Task.CompletedTask;
        });

        _hotkeys.Pressed += action =>
        {
            if (action == "focusPanel") Shell.BringToFrontNoActivate();
            else if (action == "quickNote")
            {
                // Hizli not klavye ister (spec 7: oyunda da kabul edildi); kisayolu alan surec one gecebilir.
                Shell.SetKeyboardMode(true);
                Events.Send("hotkey.pressed", new HotkeyPressedEvent(action));
            }
            else Events.Send("hotkey.pressed", new HotkeyPressedEvent(action));
        };
        _hotkeys.Register(HotkeyService.DefaultHidden, HotkeyService.DefaultNextProfile, HotkeyService.DefaultFocusPanel, HotkeyService.DefaultQuickNote);
        Router.Register<HotkeysSetCommand>("hotkeys.set", c =>
        {
            Events.Send("hotkeys.status", _hotkeys.Register(c.Hidden, c.NextProfile, c.FocusPanel, c.QuickNote));
            return Task.CompletedTask;
        });

        Router.Register<AutostartSetCommand>("autostart.set", c =>
        {
            try
            {
                AutoStart.Set(c.Enabled);
            }
            catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or System.Security.SecurityException)
            {
                Log.Error("Windows ile baslama ayarlanamadi", ex);
            }
            return Task.CompletedTask;
        });

        _update = new UpdateFlow(feed, e => Events.Send("update.state", e), Log.Warn, DateTimeOffset.Now);
        UiReady += _update.Resend;
        Router.Register<UpdateSetAutoCommand>("update.setAuto", c => Done(() => _update.Auto = c.On));
        Router.Register<UpdateCheckCommand>("update.check", c => Done(() => _ = _update.CheckAsync(DateTimeOffset.Now)));
        Router.Register<UpdateApplyCommand>("update.apply", _ => Done(() =>
        {
            if (!_update.CanApply) return;
            // Normal cikis yolu: arayuz bekleyen kayitlari yazar; kurulum surec bitince baslar (Program.Main).
            ApplyUpdateOnExit = true;
            RequestExit();
        }));

        _tray = new TrayMenu(
            onAction: (action, id) => Events.Send("tray.action", new TrayActionEvent(action, id)),
            onBringToFront: Shell.BringToFrontNoActivate,
            onExit: RequestExit);
        Router.Register<TraySetProfilesCommand>("tray.setProfiles", c =>
        {
            _tray.SetProfiles(c.Items, c.ActiveId);
            return Task.CompletedTask;
        });
        Router.Register<TraySetHiddenCommand>("tray.setHidden", c =>
        {
            _tray.SetHidden(c.On);
            return Task.CompletedTask;
        });
        Placement.VisibilityChanged += visible => _tray.SetTip(visible ? null : "Panel gizli: ekran bağlı değil");
        Shell.UiStopped += () => _tray.SetTip("Arayüz durdu, yeniden başlatın");
        Shell.CloseRequested += RequestExit;

        _ = Shell.InitializeAsync(GpuPolicy.BrowserArgs(_browserMode)).ContinueWith(
            t => Log.Error("Arayuz baslatilamadi", t.Exception?.GetBaseException()),
            TaskContinuationOptions.OnlyOnFaulted); // beklenmeyen hata da kayda dussun (inceleme M4)
        Log.Info("godbless basladi");
    }

    private readonly ExitHandshake _exit;
    private readonly System.Windows.Forms.Timer _exitTimer = new() { Interval = (int)ExitHandshake.Timeout.TotalMilliseconds };

    private void RequestExit() => _exit.Request(Shell.IsUiReady);

    private readonly FlushGate _flush;
    private readonly System.Windows.Forms.Timer _flushTimer = new() { Interval = (int)FlushGate.Timeout.TotalMilliseconds };
    private readonly ModeSwitchQueue _switches = new();
    private readonly string _modeFile;
    private PerfMode _browserMode;

    private PerfMode? ReadModeFile()
    {
        try
        {
            return File.Exists(_modeFile) ? GpuPolicy.ReadModeFile(File.ReadAllText(_modeFile)) : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private void WriteModeFile(PerfMode mode)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_modeFile)!);
            var tmp = _modeFile + ".tmp";
            File.WriteAllText(tmp, GpuPolicy.ModeFileText(mode));
            File.Move(tmp, _modeFile, overwrite: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            Log.Warn($"Mod dosyasi yazilamadi ({ex.GetType().Name})");
        }
    }

    // Tarayici argumani moda uymuyorsa: once arayuz kayitlarini bosaltir, sonra yeniden kurar. Gecis surerken
    // gelen istekler kuyruga alinir; bitince yalnizca son hedef uygulanir.
    private void StartGpuSwitch(PerfMode mode)
    {
        if (mode == _browserMode && !_switches.Busy) return;
        if (!_switches.TryStart(mode)) return;
        _flush.Request(Shell.IsUiReady, () => _ = RecreateForAsync(mode));
    }

    private async Task RecreateForAsync(PerfMode mode)
    {
        Log.Info($"Arayuz yeniden kuruluyor (gpu {(mode == PerfMode.Game ? "kapali" : "acik")})");
        try
        {
            await Shell.RecreateAsync(GpuPolicy.BrowserArgs(mode));
            _browserMode = mode;
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Log.Error("Arayuz yeniden kurulamadi", ex);
        }
        if (_switches.Finish() is { } next && next != _browserMode) StartGpuSwitch(next);
    }

    private readonly UpdateFlow _update;

    // Kullanici "Guncelleme hazir"a basti: panel kapaninca kurulacak.
    public bool ApplyUpdateOnExit { get; private set; }

    private readonly System.Windows.Forms.Timer _shellTimer = new() { Interval = 1000 };
    private readonly PerfModeApplier _perfApplier;
    private readonly AppLauncher _launcher;
    private readonly MonitorHub _monitors;
    private readonly NotifyServer _notify;
    private readonly AudioService _audio;
    private readonly LyricsService _lyrics;
    private readonly Calendar.CalendarService _calendar;
    private readonly BeatCapture _beat;
    private readonly ShortcutService _shortcuts;
    private readonly Theme.BackgroundService _background;
    private readonly AppIconService _icons;
    private ClaudeUsageEvent? _usage;
    private long? _usageFromStatusLineMs;
    private readonly Claude.ClaudeUsagePoller? _usagePoller;
    private readonly Claude.AntigravityPoller? _antigravity;
    private readonly Notes.NotesPipe _notesPipe;
    private readonly Notes.ClaudeConnector _connector;

    private static Task Done(Action action)
    {
        action();
        return Task.CompletedTask;
    }
    private readonly HotkeyService _hotkeys = new();
    private readonly TrayMenu _tray;
    private readonly ReassertSchedule _reassert = new();
    private bool _topmostLogged;
    private bool _stripLowered;
    private PerfMode _appliedMode = PerfMode.Normal;

    // Oyun modu degisince (Gorev 8: medya zaman cizelgesi) dinleyenler.
    public event Action<PerfSettings>? PerfChanged;

    public PerfModePolicy Perf { get; } = new();

    public PerfSettings CurrentPerf => PerfModePolicy.For(_appliedMode);

    public KnownAumids KnownAumids { get; } = new();

    public MediaAdapter Media { get; }

    private void PollShell()
    {
        _ = _update.TickAsync(DateTimeOffset.Now, _appliedMode == PerfMode.Game);
        // Oyun modunda Chromium'un geri aldigi oncelikleri 5 sn'de bir yeniden dusur.
        if (_reassert.Due(DateTimeOffset.Now, _appliedMode)) _perfApplier.Reassert();
        // Serit en ustte kalmali, ekrani kaplayan tam ekran pencere varken de arkasina gecmeli (ZOrderPolicy).
        switch (Shell.ApplyZOrderPolicy())
        {
            case ZOrderAction.Lower:
                _stripLowered = true;
                Log.Info("Serit: ekrani tam ekran bir pencere kapliyor; arkaya alindi");
                break;
            case ZOrderAction.Raise when _stripLowered:
                _stripLowered = false;
                Log.Info("Serit: tam ekran bitti; yeniden en ustte");
                break;
            case ZOrderAction.Raise when !_topmostLogged:
                _topmostLogged = true; // kayip sahada ne siklikla oluyor, oturumda bir kez yazilir
                Log.Info("Serit en ustte degildi; yeniden en uste alindi");
                break;
        }

        // Oyun algilama kaldirildi (kullanici karari, 2026-12-06): oyun modu yalnizca elle, oyun profiline
        // gecilerek acilir (perf.setMode). Bu dongu yalnizca oncelik ve serit katmani icin calisir.
    }

    private void ApplyPerfIfChanged()
    {
        var mode = Perf.Effective;
        if (mode == _appliedMode) return;
        _appliedMode = mode;
        var settings = PerfModePolicy.For(mode);
        _perfApplier.Apply(settings);
        Log.Info($"Performans modu: {ModeName(mode)}");
        Events.Send("perf.mode", new PerfModeEvent(ModeName(mode)));
        PerfChanged?.Invoke(settings);
        WriteModeFile(mode);
        StartGpuSwitch(mode);
    }

    private static string ModeName(PerfMode mode) => mode == PerfMode.Game ? "game" : "normal";

    public NotificationSource Notifications { get; }

    public event Action? UiReady;

    public RollingLog Log { get; }

    public JsonStore Store { get; }

    public CommandRouter Router { get; } = new();

    public ShellForm Shell { get; }

    public PlacementController Placement { get; }

    public IEventSink Events => Shell;

    protected override void ExitThreadCore()
    {
        Log.Info("godbless kapaniyor");
        _shellTimer.Dispose();
        _exitTimer.Dispose();
        _flushTimer.Dispose();
        _tray.Dispose();
        _hotkeys.Dispose();
        Media.Dispose();
        _beat.Dispose();
        _lyrics.Dispose();
        _calendar.Dispose();
        _monitors.Dispose();
        _notify.Dispose();
        _usagePoller?.Dispose();
        _antigravity?.Dispose();
        _notesPipe.Dispose();
        _connector.Dispose();
        _audio.Dispose();
        Notifications.Dispose();
        Placement.Dispose();
        Shell.Dispose(); // AppBar'i da birakir
        base.ExitThreadCore();
    }
}
