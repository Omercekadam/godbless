using System.Diagnostics;
using Godbless.Core.Claude;

namespace Godbless.Claude;

// Kullanicinin claude programini penceresiz, sabit argumanlarla calistirir. Ciktisi okunup atilir:
// kayda, diske ya da arayuze hicbir sey gecmez (hesap bilgisi icerebilir).
internal static class ClaudeCliRunner
{
    public static async Task<int?> RunAsync(string exe, IReadOnlyList<string> args, CancellationToken ct)
    {
        var dir = Path.Combine(Path.GetTempPath(), "godbless-claude");
        Directory.CreateDirectory(dir); // proje CLAUDE.md'si ya da ayarlari yuklenmesin
        var psi = new ProcessStartInfo(exe)
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = dir,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi);
        if (p is null) return null;
        try { p.PriorityClass = ProcessPriorityClass.BelowNormal; }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
        p.StandardInput.Close();
        var drainOut = p.StandardOutput.BaseStream.CopyToAsync(Stream.Null, ct);
        var drainErr = p.StandardError.BaseStream.CopyToAsync(Stream.Null, ct);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(LoginRefresh.Timeout);
        try
        {
            await p.WaitForExitAsync(timeout.Token).ConfigureAwait(false);
            await Task.WhenAll(drainOut, drainErr).ConfigureAwait(false);
            return p.ExitCode;
        }
        catch (OperationCanceledException)
        {
            try { p.Kill(entireProcessTree: true); }
            catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception) { }
            if (ct.IsCancellationRequested) throw;
            return null;
        }
    }
}
