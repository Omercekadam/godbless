using System.Diagnostics;
using Godbless.Shell;

namespace Godbless;

internal static class Program
{
    private const string RestartedFlag = "--restarted";
    private static AppHost? _host;
    private static bool _restarted;

    [STAThread]
    private static int Main(string[] args)
    {
        // `godbless notify ...`: calisan panele kart birakip cikar; kilit alinmaz, pencere acilmaz (spec 7.1).
        if (args.Length > 0 && args[0] == "notify") return Notify.NotifyClient.Run(args[1..]);
        // `godbless usage`: Claude Code statusLine komutu (Faz 4, Claude kullanim limiti).
        if (args.Length > 0 && args[0] == "usage") return Notify.NotifyClient.Usage();

        _restarted = args.Contains(RestartedFlag);
        using var mutex = new Mutex(initiallyOwned: true, @"Local\godbless", out var created);
        if (!created && !(_restarted && WaitForPreviousInstance(mutex))) return 0;

        NativeMethods.SetCurrentProcessExplicitAppUserModelID("godbless.panel");
        ApplicationConfiguration.Initialize();
        NativeMethods.ConsumeStartupShowCommand();

        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += (_, e) => OnFatal(e.Exception);
        AppDomain.CurrentDomain.UnhandledException += (_, e) => OnFatal(e.ExceptionObject as Exception);

        // Yonetilen kodun yakalayamadigi cokmelerde (erisim ihlali) Windows uygulamayi yeniden baslatsin.
        // Windows bunu yalniz en az 60 sn calismis surec icin yapar; dongu olusmaz.
        _ = RegisterApplicationRestart(null, 0);

        _host = new AppHost();
        Application.Run(_host);
        return 0;
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern int RegisterApplicationRestart(string? commandLine, int flags);

    // Cokme sonrasi kendini yeniden baslatan yeni surec, eski surec kilidi birakana kadar kisa sure bekler.
    private static bool WaitForPreviousInstance(Mutex mutex)
    {
        try
        {
            return mutex.WaitOne(TimeSpan.FromSeconds(5));
        }
        catch (AbandonedMutexException)
        {
            return true;
        }
    }

    // Cekirdek coktu: kayda yaz, daha once yeniden baslatilmadiysa bir kez yeniden basla, cik.
    private static void OnFatal(Exception? ex)
    {
        _host?.Log.Error("Cekirdek coktu", ex);
        try
        {
            _host?.Shell.ReleaseAppBar(); // ayrilan ekran alani bos kalmasin
        }
        catch (Exception)
        {
            // cokme sirasinda en iyi caba
        }
        if (!_restarted && Environment.ProcessPath is { } exe)
        {
            try
            {
                Process.Start(new ProcessStartInfo(exe, RestartedFlag) { UseShellExecute = false });
            }
            catch (System.ComponentModel.Win32Exception)
            {
                // yeniden baslatilamadi; kayit zaten yazildi
            }
        }
        Environment.Exit(1);
    }
}
