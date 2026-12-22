namespace Godbless.Core.Notifications;

// Bildirim merkezini okumak pahalidir (25 bildirimde ~0,5 sn; olcum 2026-12-22), bu yuzden yalnizca Windows'un
// bildirim veritabani degisince okunur. Degisiklikten sonra bir kez daha okunur (dosya, listeden once yazilmis
// olabilir). Damga alinamazsa her turda, hic degismese de 30 sn'de bir okunur.
public sealed class ReadGate
{
    public static readonly TimeSpan Longest = TimeSpan.FromSeconds(30);

    private long? _stamp;
    private bool _again = true;
    private DateTimeOffset _readAt = DateTimeOffset.MinValue;

    public bool Due(long? stamp, DateTimeOffset now)
    {
        var changed = stamp is null || stamp != _stamp;
        if (!changed && !_again && now - _readAt < Longest && now >= _readAt) return false;
        _again = changed;
        _stamp = stamp;
        _readAt = now;
        return true;
    }

    // Okuma basarisiz oldu: sonraki turda yeniden denensin.
    public void Failed() => _again = true;
}
