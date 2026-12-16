using Godbless.Core.Update;
using Velopack;
using Velopack.Sources;

namespace Godbless.Update;

// Guncellemeler yalnizca bu deponun GitHub surumlerinden gelir (hesap ve anahtar yok). Adres sabittir.
internal sealed class VelopackFeed : IUpdateFeed
{
    private const string Repo = "https://github.com/Omercekadam/godbless";

    // Guncellemeden sonraki acilis: bekleyen guncelleme yeniden denenmez. Kurulamayan bir guncelleme
    // paneli her acilista kapatip acan bir donguye sokmasin.
    public const string UpdatedFlag = "--updated";

    private readonly UpdateManager _manager = new(Source());

    public bool Supported => _manager.IsInstalled;

    public string Current { get; } = typeof(VelopackFeed).Assembly.GetName().Version?.ToString(3) ?? "";

    // Agdan indirme ve fark paketini birlestirme arayuz is parcaciginda yapilmaz; bildirim ona geri doner.
    public async Task<string?> FetchAsync(Action downloading)
    {
        var info = await Task.Run(_manager.CheckForUpdatesAsync);
        if (info is null) return null;
        downloading();
        await Task.Run(() => _manager.DownloadUpdatesAsync(info));
        return info.TargetFullRelease.Version.ToString();
    }

    // Onceki calismada inmis guncelleme varsa kurup yeniden baslatir; bu surec o anda kapanir.
    public void ApplyPendingAtStartup()
    {
        if (Supported && _manager.UpdatePendingRestart is { } pending) _manager.ApplyUpdatesAndRestart(pending, [UpdatedFlag]);
    }

    // Panel duzgunce kapandiktan sonra cagrilir: surec bitince kurulur ve panel yeniden acilir.
    public void ApplyAfterExit()
    {
        if (Supported && _manager.UpdatePendingRestart is { } pending)
            _manager.WaitExitThenApplyUpdates(pending, silent: false, restart: true, [UpdatedFlag]);
    }

    private static IUpdateSource Source()
    {
#if LOCAL_UPDATES
        var dir = typeof(VelopackFeed).Assembly.GetCustomAttributes(typeof(System.Reflection.AssemblyMetadataAttribute), false)
            .Cast<System.Reflection.AssemblyMetadataAttribute>().First(a => a.Key == "LocalUpdateDir").Value!;
        return new SimpleFileSource(new DirectoryInfo(dir));
#else
        return new GithubSource(Repo, accessToken: null, prerelease: false);
#endif
    }
}