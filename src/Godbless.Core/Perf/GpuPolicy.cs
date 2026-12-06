namespace Godbless.Core.Perf;

// Moda gore ekran karti (kullanici karari, 2026-12-06): calisma modunda WebView2 ekran kartini kullanir,
// oyun modunda --disable-gpu ile oyunla paylasmaz. Son uygulanan mod dosyada tutulur; oyun profiliyle
// acilista gereksiz ikinci kurulum olmaz.
public static class GpuPolicy
{
    public const string ModeFileName = "perf-mode.txt";

    public static string BrowserArgs(PerfMode mode) => mode == PerfMode.Game ? "--disable-gpu" : "";

    public static string ModeFileText(PerfMode mode) => mode == PerfMode.Game ? "game" : "normal";

    public static PerfMode? ReadModeFile(string? text) => text?.Trim() switch
    {
        "game" => PerfMode.Game,
        "normal" => PerfMode.Normal,
        _ => null,
    };
}

// Tarayici yeniden kurulurken gelen mod istekleri: kurulum bitince yalnizca son hedef (uygulanandan farkliysa) uygulanir.
public sealed class ModeSwitchQueue
{
    private PerfMode _applying;
    private PerfMode? _pending;

    public bool Busy { get; private set; }

    public bool TryStart(PerfMode target)
    {
        if (Busy)
        {
            _pending = target;
            return false;
        }
        Busy = true;
        _applying = target;
        _pending = null;
        return true;
    }

    public PerfMode? Finish()
    {
        Busy = false;
        var next = _pending;
        _pending = null;
        return next is { } p && p != _applying ? p : null;
    }
}
