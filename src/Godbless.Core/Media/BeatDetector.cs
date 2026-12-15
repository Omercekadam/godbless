namespace Godbless.Core.Media;

// Muzik uygulamasinin sesinden vurus ve genel siddet (sakin/nakarat). Saf: ses kartina, COM'a, saate bagli degil;
// zaman, islenen ornek sayisindan hesaplanir. Ornekler tutulmaz.
public sealed class BeatDetector
{
    public const int Window = 1024;
    private const double CutoffHz = 150;
    private const double Ratio = 1.4;
    private const double StrengthTop = 3.0;
    // Yalnizca gercek sessizligi eler (yaklasik -90 dB). Yakalanan ses uygulamanin ses duzeyiyle kuculur;
    // yuksek sinir, Spotify kisikken butun vuruslari yutuyordu.
    private const double SilenceFloor = 1e-9;
    private const double RefractoryMs = 250;
    private const double HistorySeconds = 1.3;
    private const double LevelSmoothSeconds = 3;
    private const double PeakSeconds = 30;
    // Tipik yuksek muzik karekok degeri: sessiz baslayan sarki tek basina "tam siddet" sayilmasin.
    private const double LevelReference = 0.15;
    private const double LevelEveryMs = 250;
    private const double LevelStep = 0.05;

    private readonly int _sampleRate;
    private readonly double _a;
    private readonly double[] _history;
    private readonly double _windowMs;
    private int _historyCount;
    private int _historyAt;
    private double _low;
    private double _bassSum;
    private double _fullSum;
    private int _filled;
    private double _sinceBeatMs = double.MaxValue;
    private double _smooth;
    private double _peak;
    private double _sinceLevelMs;
    private double _lastLevel = -1;

    public BeatDetector(int sampleRate)
    {
        _sampleRate = sampleRate;
        _a = Math.Exp(-2 * Math.PI * CutoffHz / sampleRate);
        _windowMs = Window * 1000.0 / sampleRate;
        _history = new double[Math.Max(8, (int)Math.Round(HistorySeconds * 1000 / _windowMs))];
    }

    public event Action<double>? Beat;
    public event Action<double>? Level;

    public void Reset()
    {
        _historyCount = _historyAt = _filled = 0;
        _low = _bassSum = _fullSum = _smooth = _peak = _sinceLevelMs = 0;
        _sinceBeatMs = double.MaxValue;
        _lastLevel = -1;
    }

    public void Process(ReadOnlySpan<float> mono)
    {
        foreach (var x in mono)
        {
            _low = (1 - _a) * x + _a * _low;
            _bassSum += _low * _low;
            _fullSum += (double)x * x;
            if (++_filled < Window) continue;
            EndWindow(_bassSum / Window, _fullSum / Window);
            _bassSum = _fullSum = 0;
            _filled = 0;
        }
    }

    private void EndWindow(double energy, double meanSquare)
    {
        if (_sinceBeatMs < double.MaxValue) _sinceBeatMs += _windowMs;
        // Ortalama yeterince dolmadan vurus aranmaz.
        if (_historyCount >= _history.Length / 2)
        {
            double avg = 0;
            for (var i = 0; i < _historyCount; i++) avg += _history[i];
            avg /= _historyCount;
            if (energy > Ratio * avg && energy > SilenceFloor && _sinceBeatMs >= RefractoryMs)
            {
                _sinceBeatMs = 0;
                var ratio = avg > 0 ? energy / avg : StrengthTop;
                Beat?.Invoke(Math.Clamp((ratio - Ratio) / (StrengthTop - Ratio), 0, 1));
            }
        }
        _history[_historyAt] = energy;
        _historyAt = (_historyAt + 1) % _history.Length;
        if (_historyCount < _history.Length) _historyCount++;

        // Ortalama enerji uzerinden: darbeli muzikte pencere karekoklerini ortalamak siddeti oldugundan dusuk gosterir.
        _smooth += (meanSquare - _smooth) * Math.Min(1, _windowMs / (LevelSmoothSeconds * 1000));
        var rms = Math.Sqrt(_smooth);
        _peak = Math.Max(Math.Max(rms, LevelReference), _peak * Math.Exp(-_windowMs / (PeakSeconds * 1000)));
        _sinceLevelMs += _windowMs;
        if (_sinceLevelMs < LevelEveryMs) return;
        _sinceLevelMs = 0;
        var level = Math.Clamp(rms / _peak, 0, 1);
        if (_lastLevel >= 0 && Math.Abs(level - _lastLevel) <= LevelStep) return;
        _lastLevel = level;
        Level?.Invoke(level);
    }
}
