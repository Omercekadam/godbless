namespace Godbless.Core.Perf;

public enum PerfMode { Normal, Game }

public sealed record PerfSettings(bool BelowNormalPriority, bool EcoQoS, bool LowMemoryTarget, bool SendTimeline);

// Oyun modunun garantileri C#'ta (spec 4.1): oyun algilandiginda arayuzden bagimsiz olarak hafifler.
public sealed class PerfModePolicy
{
    public PerfMode Requested { get; set; } = PerfMode.Normal;

    public bool GameActive { get; set; }

    public bool AutoPaused { get; set; }

    public PerfMode Effective => GameActive && !AutoPaused ? PerfMode.Game : Requested;

    public static PerfSettings For(PerfMode mode) => mode == PerfMode.Game
        ? new PerfSettings(BelowNormalPriority: true, EcoQoS: true, LowMemoryTarget: true, SendTimeline: false)
        : new PerfSettings(BelowNormalPriority: false, EcoQoS: false, LowMemoryTarget: false, SendTimeline: true);
}
