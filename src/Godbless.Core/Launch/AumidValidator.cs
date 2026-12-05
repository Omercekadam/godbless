using System.Text.RegularExpressions;
using Godbless.Core.Notifications;

namespace Godbless.Core.Launch;

// app.focus yalnizca daha once bir bildirimde ya da medya oturumunda gorulmus ve guvenli karakterlerden olusan AUMID'leri acar.
public static partial class AumidValidator
{
    public static bool IsAllowed(string aumid, KnownAumids known) => SafeAumid().IsMatch(aumid) && known.Contains(aumid);

    [GeneratedRegex(@"^[A-Za-z0-9._!\-]{1,256}$")]
    private static partial Regex SafeAumid();
}
