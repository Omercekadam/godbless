using System.Diagnostics;

namespace Godbless.Shell;

// Sabit bir sayfayi varsayilan tarayicida acar. Arayuzden gelen adres buraya verilmez.
public static class Browser
{
    public static bool Open(string page)
    {
        try
        {
            Process.Start(new ProcessStartInfo(page) { UseShellExecute = true })?.Dispose();
            return true;
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException)
        {
            return false;
        }
    }
}
