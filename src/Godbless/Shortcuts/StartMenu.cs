using System.Runtime.InteropServices;

namespace Godbless.Shortcuts;

// Baslat menusu uygulamalari (shell:AppsFolder). Kabuk COM'u STA ister: cagiran STA is parcaciginda olmali.
internal static class StartMenu
{
    public sealed record App(string Name, string AppId);

    public static List<App> List()
    {
        var result = new List<App>();
        var shellType = Type.GetTypeFromProgID("Shell.Application");
        if (shellType is null) return result;
        dynamic? shell = null;
        try
        {
            shell = Activator.CreateInstance(shellType);
            dynamic? folder = shell!.NameSpace("shell:AppsFolder");
            if (folder is null) return result;
            foreach (dynamic item in folder.Items())
            {
                string name = item.Name ?? "";
                string id = item.Path ?? "";
                if (name.Length > 0 && id.Length > 0) result.Add(new App(name, id));
            }
        }
        finally
        {
            if (shell is not null) Marshal.FinalReleaseComObject(shell);
        }
        return [.. result.DistinctBy(a => a.AppId).OrderBy(a => a.Name, StringComparer.CurrentCultureIgnoreCase)];
    }

    // Masaustu uygulamasinin baglanti hedefi (exe yolu): pencereyi surec yolundan bulmak icin. Paketli uygulamada bos.
    public static string? TargetPath(string appId)
    {
        var shellType = Type.GetTypeFromProgID("Shell.Application");
        if (shellType is null) return null;
        dynamic? shell = null;
        try
        {
            shell = Activator.CreateInstance(shellType);
            dynamic? folder = shell!.NameSpace("shell:AppsFolder");
            if (folder is null) return null;
            foreach (dynamic item in folder.Items())
            {
                if (!string.Equals((string?)item.Path, appId, StringComparison.OrdinalIgnoreCase)) continue;
                object? value = item.ExtendedProperty("System.Link.TargetParsingPath");
                return value is string s && Path.IsPathFullyQualified(s) && s.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) ? s : null;
            }
            return null;
        }
        finally
        {
            if (shell is not null) Marshal.FinalReleaseComObject(shell);
        }
    }
}
