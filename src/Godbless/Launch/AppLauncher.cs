using System.ComponentModel;
using System.Diagnostics;
using Godbless.Core.Launch;
using Godbless.Core.Logging;
using Godbless.Core.Notifications;

namespace Godbless.Launch;

// Bildirimin ya da medya oturumunun uygulamasini AUMID ile acar/one getirir; belirli sohbete gidemez (spec 12).
internal sealed class AppLauncher(KnownAumids known, RollingLog log)
{
    public void Focus(string aumid)
    {
        if (!AumidValidator.IsAllowed(aumid, known))
        {
            log.Warn("Uygulama acma istegi reddedildi (tanimsiz AUMID)");
            return;
        }

        try
        {
            Process.Start(new ProcessStartInfo("explorer.exe", $"shell:AppsFolder\\{aumid}") { UseShellExecute = false })?.Dispose();
        }
        catch (Win32Exception ex)
        {
            log.Error("Uygulama acilamadi", ex);
        }
    }

    // Spec 10: bildirim erisimi kapaliysa "Coz" Windows gizlilik ayarini acar; sabit adres, parametre yok.
    public void OpenNotificationSettings()
    {
        try
        {
            Process.Start(new ProcessStartInfo("ms-settings:privacy-notifications") { UseShellExecute = true })?.Dispose();
        }
        catch (Win32Exception ex)
        {
            log.Error("Bildirim ayarlari acilamadi", ex);
        }
    }

    // Sistem kartina tiklaninca (Faz 4). Sabit program; Windows gerekirse kendisi yetki ister.
    public void OpenTaskManager()
    {
        try
        {
            Process.Start(new ProcessStartInfo("taskmgr.exe") { UseShellExecute = true })?.Dispose();
        }
        catch (Win32Exception ex)
        {
            log.Error("Gorev Yoneticisi acilamadi", ex);
        }
    }
}
