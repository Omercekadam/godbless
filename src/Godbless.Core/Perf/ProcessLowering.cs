using System.Diagnostics;

namespace Godbless.Core.Perf;

// Oyun modunda sureclerin dusuk tutulmasi. Chromium gorunur renderer'in onceligini ve guc ayarini kendisi
// yonetiyor (pencere gosterilince Normal'e ceker, hiz kisitlamasi bitini siler); bu yuzden bir kez ayarlamak
// yetmez, oyun boyunca araliklarla yeniden dayatilir (olcum 2026-11-24).
public static class ProcessLowering
{
    private const uint ExecutionSpeed = 0x1; // PROCESS_POWER_THROTTLING_EXECUTION_SPEED

    // Bosta ya da zaten dusuk olan surec yukseltilmez; digerleri BelowNormal'e iner.
    public static bool NeedsLowering(ProcessPriorityClass current) =>
        current is not (ProcessPriorityClass.Idle or ProcessPriorityClass.BelowNormal);

    // Verimlilik modu (EcoQoS) acik degilse yazilacak yeni (control, state); aciksa null. Diger bitler korunur.
    public static (uint Control, uint State)? EcoQoS(uint control, uint state) =>
        (control & ExecutionSpeed) != 0 && (state & ExecutionSpeed) != 0
            ? null
            : (control | ExecutionSpeed, state | ExecutionSpeed);

    // Normal moda donus (inceleme M1): yalnizca bizim yaptigimiz geri alinir. Surec hala bizim indirdigimiz
    // BelowNormal'deyse ozgune doner; Chromium arada baska bir oncelik verdiyse (ornegin Idle) dokunulmaz.
    public static ProcessPriorityClass? RestorePriority(ProcessPriorityClass original, ProcessPriorityClass current) =>
        current == ProcessPriorityClass.BelowNormal && original != ProcessPriorityClass.BelowNormal ? original : null;

    // Verimlilik modunu biz actiysak ve hala aciksa yalnizca hiz biti ozgun haline doner; diger bitler simdiki kalir.
    public static (uint Control, uint State)? RestoreThrottle(uint originalControl, uint originalState, uint control, uint state)
    {
        if (EcoQoS(originalControl, originalState) is null) return null; // zaten acikti, biz acmadik
        if (EcoQoS(control, state) is not null) return null; // Chromium kapatti
        return ((control & ~ExecutionSpeed) | (originalControl & ExecutionSpeed),
                (state & ~ExecutionSpeed) | (originalState & ExecutionSpeed));
    }
}

// Oyun modunda yeniden dayatma takvimi: ilk tikte ve sonra her 5 sn'de bir.
public sealed class ReassertSchedule
{
    public static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    private DateTimeOffset? _last;

    public bool Due(DateTimeOffset now, PerfMode mode)
    {
        if (mode != PerfMode.Game)
        {
            _last = null;
            return false;
        }
        if (_last is { } last && now - last < Interval) return false;
        _last = now;
        return true;
    }
}
