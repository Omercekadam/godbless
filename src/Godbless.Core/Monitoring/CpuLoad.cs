namespace Godbless.Core.Monitoring;

// GetSystemTimes farkindan CPU yuku (spec 7.1, PhoneBox teknigi). Cekirdek suresi bosta suresini de icerir.
public sealed class CpuLoad
{
    private ulong _idle;
    private ulong _kernel;
    private ulong _user;
    private bool _primed;

    // Ilk ornek yalnizca taban olur ve null doner.
    public double? Update(ulong idle, ulong kernel, ulong user)
    {
        var previous = (_idle, _kernel, _user, _primed);
        (_idle, _kernel, _user, _primed) = (idle, kernel, user, true);
        if (!previous._primed) return null;
        var dIdle = idle - previous._idle;
        var total = (kernel - previous._kernel) + (user - previous._user);
        if (total == 0 || dIdle > total) return 0;
        return Math.Round(100.0 * (total - dIdle) / total, 1);
    }
}
