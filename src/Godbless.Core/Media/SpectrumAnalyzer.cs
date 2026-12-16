namespace Godbless.Core.Media;

// Calan muzigin frekans cubuklari (0-100). Saf: ses kartina bagli degil; ornekler yalnizca son pencere kadar tutulur.
// Yakalanan ses uygulamanin ses duzeyiyle kuculdugu icin olcek, son saniyelerin en yuksek bandina gore ayarlanir.
public sealed class SpectrumAnalyzer
{
    public const int Bars = 40;
    private const int Size = 2048;
    private const int FramesPerSecond = 30;
    private const double LowHz = 45;
    private const double HighHz = 12000;
    // En yuksek bandin bu kadar alti cubukta sifir gorunur: taban duz kalir, yalnizca one cikan tonlar yukselir.
    private const double RangeDb = 34;
    private const double Curve = 1.5;
    // Muzikte enerji tizlere dogru azalir; oktav basina ekleme cubuklarin saga dogru sonmesini dengeler.
    private const double TiltDbPerOctave = 3;
    private const double PeakFallDbPerSecond = 3;
    private const double SilenceDb = -110;

    private readonly float[] _ring = new float[Size];
    private readonly double[] _window = new double[Size];
    private readonly double[] _re = new double[Size];
    private readonly double[] _im = new double[Size];
    private readonly double[] _cos = new double[Size / 2];
    private readonly double[] _sin = new double[Size / 2];
    private readonly double[] _power = new double[Size / 2];
    private readonly double[] _edges = new double[Bars + 1];
    private readonly double[] _tilt = new double[Bars];
    private readonly double[] _db = new double[Bars];
    private readonly int _hop;
    private int _at;
    private int _sinceFrame;
    private double _peak = SilenceDb;
    private bool _sentZero;

    public SpectrumAnalyzer(int sampleRate)
    {
        _hop = sampleRate / FramesPerSecond;
        for (var i = 0; i < Size; i++) _window[i] = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (Size - 1));
        for (var i = 0; i < Size / 2; i++)
        {
            _cos[i] = Math.Cos(-2 * Math.PI * i / Size);
            _sin[i] = Math.Sin(-2 * Math.PI * i / Size);
        }
        var binHz = (double)sampleRate / Size;
        for (var b = 0; b <= Bars; b++) _edges[b] = LowHz * Math.Pow(HighHz / LowHz, (double)b / Bars) / binHz;
        for (var b = 0; b < Bars; b++) _tilt[b] = TiltDbPerOctave * Math.Log2(HighHz / LowHz) * (b + 0.5) / Bars;
    }

    // Saniyede ~30 kez yeni dizi. Sessizlikte bir kez sifirlar gonderilir, sonra ses gelene kadar susulur.
    public event Action<int[]>? Frame;

    public void Process(ReadOnlySpan<float> mono)
    {
        foreach (var x in mono)
        {
            _ring[_at] = x;
            _at = (_at + 1) % Size;
            if (++_sinceFrame < _hop) continue;
            _sinceFrame = 0;
            Emit();
        }
    }

    private void Emit()
    {
        for (var i = 0; i < Size; i++)
        {
            _re[i] = _ring[(_at + i) % Size] * _window[i];
            _im[i] = 0;
        }
        Transform();
        for (var i = 0; i < Size / 2; i++) _power[i] = _re[i] * _re[i] + _im[i] * _im[i];

        var top = double.MinValue;
        for (var b = 0; b < Bars; b++)
        {
            // Pencere toplami 1/4 olcegiyle genlige cevrilir (Hann kazanci 0,5).
            _db[b] = 10 * Math.Log10(BandPower(_edges[b], _edges[b + 1]) / (Size * Size / 16.0) + 1e-20) + _tilt[b];
            top = Math.Max(top, _db[b]);
        }
        _peak = Math.Max(Math.Max(top, _peak - PeakFallDbPerSecond / FramesPerSecond), SilenceDb);

        var bars = new int[Bars];
        var any = false;
        if (top > SilenceDb)
            for (var b = 0; b < Bars; b++)
            {
                var v = Math.Clamp((_db[b] - (_peak - RangeDb)) / RangeDb, 0, 1);
                bars[b] = (int)Math.Round(100 * Math.Pow(v, Curve));
                any |= bars[b] > 0;
            }
        if (!any && _sentZero) return;
        _sentZero = !any;
        Frame?.Invoke(bars);
    }

    // Bandin en yuksek gucu. Baslarda bant bir FFT kutusundan dardir; kutular arasi dogrusal gecis basamagi onler.
    private double BandPower(double from, double to)
    {
        var max = Math.Max(At(from), At(to));
        for (var i = (int)Math.Ceiling(from); i <= (int)to; i++) max = Math.Max(max, _power[Math.Min(i, _power.Length - 1)]);
        return max;
    }

    private double At(double bin)
    {
        var i = Math.Min((int)bin, _power.Length - 2);
        var f = Math.Clamp(bin - i, 0, 1);
        return _power[i] * (1 - f) + _power[i + 1] * f;
    }

    // Yerinde radix-2 FFT.
    private void Transform()
    {
        for (int i = 1, j = 0; i < Size; i++)
        {
            var bit = Size >> 1;
            for (; (j & bit) != 0; bit >>= 1) j ^= bit;
            j ^= bit;
            if (i >= j) continue;
            (_re[i], _re[j]) = (_re[j], _re[i]);
            (_im[i], _im[j]) = (_im[j], _im[i]);
        }
        for (var len = 2; len <= Size; len <<= 1)
        {
            var half = len / 2;
            var step = Size / len;
            for (var i = 0; i < Size; i += len)
                for (var k = 0; k < half; k++)
                {
                    var (c, s) = (_cos[k * step], _sin[k * step]);
                    var (a, b) = (i + k, i + k + half);
                    var re = _re[b] * c - _im[b] * s;
                    var im = _re[b] * s + _im[b] * c;
                    (_re[b], _im[b]) = (_re[a] - re, _im[a] - im);
                    _re[a] += re;
                    _im[a] += im;
                }
        }
    }
}
