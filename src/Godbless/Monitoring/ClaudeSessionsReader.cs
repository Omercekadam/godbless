using System.Diagnostics;
using Godbless.Core.Monitoring;

namespace Godbless.Monitoring;

// %USERPROFILE%\.claude\sessions\*.json: yalnizca durum dosyalari okunur (spec 7.1); dokumler acilmaz.
internal static class ClaudeSessionsReader
{
    private static readonly string Folder =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".claude", "sessions");

    public static IReadOnlyList<ClaudeSession> Read()
    {
        if (!Directory.Exists(Folder)) return [];
        var items = new List<ClaudeSession>();
        foreach (var file in Directory.EnumerateFiles(Folder, "*.json"))
        {
            try
            {
                var info = new FileInfo(file);
                if (info.Length > ClaudeSessions.MaxBytes) continue;
                var session = ClaudeSessions.Parse(File.ReadAllText(file), IsAlive);
                if (session is not null) items.Add(session);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Claude Code o an yaziyor olabilir; bir sonraki turda okunur
            }
        }
        return [.. items.OrderBy(s => s.Since)];
    }

    private static bool IsAlive(int pid)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            return !p.HasExited;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }
}
