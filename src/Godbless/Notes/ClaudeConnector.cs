using Godbless.Claude;
using Godbless.Core.Claude;
using Godbless.Core.Logging;

namespace Godbless.Notes;

// Yardimci programi sabit bir yere kopyalar ve kullanicinin claude programiyla Claude Code'a kaydeder / kaydini siler.
// Kopya current\ disindadir: acik bir Claude oturumu guncellemeyi kilitlemesin. Komutlar sabittir, arayuzden yol gelmez.
internal sealed class ClaudeConnector(RollingLog log, Action<string> status) : IDisposable
{
    private const string Name = "godbless";
    private const string Exe = "godbless-mcp.exe";
    private static string Source => Path.Combine(AppContext.BaseDirectory, "claude", Exe);
    private static string Target => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "GodblessPanel", "claude", Exe);

    private readonly CancellationTokenSource _cts = new();
    private readonly SemaphoreSlim _one = new(1, 1);
    private int _wanted;

    public void Dispose() => _cts.Cancel();

    // Acilista: baglanti aciksa kopya guncel surume getirilir.
    public void Refresh() => _ = Task.Run(() => status(CopyHelper() ? "on" : "failed"));

    // Art arda ac-kapa yapilirsa yalnizca son istek sayilir.
    public void Register(bool on)
    {
        var mine = Interlocked.Increment(ref _wanted);
        status("busy");
        _ = Task.Run(async () =>
        {
            try
            {
                await _one.WaitAsync(_cts.Token).ConfigureAwait(false);
                try
                {
                    if (mine != Volatile.Read(ref _wanted)) return;
                    var result = await RegisterAsync(on, _cts.Token).ConfigureAwait(false);
                    log.Info($"Claude baglantisi: {result}");
                    if (mine == Volatile.Read(ref _wanted)) status(result);
                }
                finally
                {
                    _one.Release();
                }
            }
            catch (OperationCanceledException)
            {
                // panel kapaniyor
            }
        });
    }

    private async Task<string> RegisterAsync(bool on, CancellationToken ct)
    {
        if (on && !CopyHelper()) return "failed";
        if (FindCli() is not { } cli) return on ? "noCli" : "off";
        try
        {
            // Eski kayit (baska yol) kalmasin; kayit yoksa hata kodu doner, onemli degil.
            await ClaudeCliRunner.RunAsync(cli, ["mcp", "remove", "--scope", "user", Name], ct).ConfigureAwait(false);
            if (!on) return "off";
            return await ClaudeCliRunner.RunAsync(cli, ["mcp", "add", "--scope", "user", Name, "--", Target], ct).ConfigureAwait(false) == 0 ? "on" : "failed";
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException)
        {
            return on ? "failed" : "off";
        }
    }

    // Kaldirirken: baglanti hic kurulmadiysa claude calistirilmaz.
    public static void Forget()
    {
        if (!File.Exists(Target) || FindCli() is not { } cli) return;
        try
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            ClaudeCliRunner.RunAsync(cli, ["mcp", "remove", "--scope", "user", Name], limit.Token).GetAwaiter().GetResult();
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or IOException or InvalidOperationException or OperationCanceledException)
        {
            // kaldirma surer
        }
    }

    private static string? FindCli() => LoginRefresh.FindCli(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), Environment.GetEnvironmentVariable("PATH"), File.Exists);

    private bool CopyHelper()
    {
        try
        {
            if (!File.Exists(Source)) return File.Exists(Target);
            Directory.CreateDirectory(Path.GetDirectoryName(Target)!);
            if (File.Exists(Target))
            {
                if (File.ReadAllBytes(Source).AsSpan().SequenceEqual(File.ReadAllBytes(Target))) return true;
                // Calisan program silinemez ama adi degistirilebilir; eski kopyalar sonraki seferde temizlenir.
                foreach (var old in Directory.GetFiles(Path.GetDirectoryName(Target)!, Exe + ".eski*"))
                    try { File.Delete(old); } catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                File.Move(Target, $"{Target}.eski{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}");
            }
            File.Copy(Source, Target);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.Warn($"Claude yardimci programi kopyalanamadi ({ex.GetType().Name})");
            return File.Exists(Target);
        }
    }
}
