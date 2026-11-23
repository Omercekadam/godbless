using Godbless.Core.Bridge;
using Godbless.Core.Logging;
using Godbless.Core.Notifications;
using Godbless.Core.Shell;
using Godbless.Notifications;
using Godbless.Core.Store;
using Godbless.Shell;

namespace Godbless;

// Uygulamanin baglanti noktasi: kayit, depo, kopru ve pencere burada kurulur; adaptorler buraya baglanir.
internal sealed class AppHost : ApplicationContext
{
    public AppHost()
    {
        var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "godbless");
        Log = new RollingLog(Path.Combine(root, "logs"));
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
            catch (IOException ex)
            {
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

        _ = Shell.InitializeAsync();
        Log.Info("godbless basladi");
    }

    public KnownAumids KnownAumids { get; } = new();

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
        Notifications.Dispose();
        Placement.Dispose();
        Shell.Dispose(); // AppBar'i da birakir
        base.ExitThreadCore();
    }
}
