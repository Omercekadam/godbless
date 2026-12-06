namespace Godbless.Core.Perf;

public enum PerfMode { Normal, Game }

public sealed record PerfSettings(bool BelowNormalPriority, bool EcoQoS, bool LowMemoryTarget, bool SendTimeline);

// Oyun modunun garantileri C#'ta (spec 4.1). Oyun modu elle acilir (oyun profili, perf.setMode);
// otomatik oyun algilama 2026-12-06'da kaldirildi.
public sealed class PerfModePolicy
{
    public PerfMode Requested { get; set; } = PerfMode.Normal;

    public PerfMode Effective => Requested;

    public static PerfSettings For(PerfMode mode) => mode == PerfMode.Game
        ? new PerfSettings(BelowNormalPriority: true, EcoQoS: true, LowMemoryTarget: true, SendTimeline: false)
        : new PerfSettings(BelowNormalPriority: false, EcoQoS: false, LowMemoryTarget: false, SendTimeline: true);
}
