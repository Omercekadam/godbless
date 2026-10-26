using Godbless.Core.Bridge;
using Godbless.Core.Logging;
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

        Router.Register<UiReadyCommand>("ui.ready", _ =>
        {
            Shell.MarkUiReady();
            UiReady?.Invoke();
            Shell.ShowNoActivate(); // gecici: Gorev 5'te ilk shell.apply'a tasinir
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

        _ = Shell.InitializeAsync();
        Log.Info("godbless basladi");
    }

    public event Action? UiReady;

    public RollingLog Log { get; }

    public JsonStore Store { get; }

    public CommandRouter Router { get; } = new();

    public ShellForm Shell { get; }

    public IEventSink Events => Shell;

    protected override void ExitThreadCore()
    {
        Log.Info("godbless kapaniyor");
        Shell.Dispose();
        base.ExitThreadCore();
    }
}
