using Godbless.Core.Bridge;
using Godbless.Core.Imaging;
using Godbless.Core.Logging;
using Godbless.Imaging;
using Godbless.Shell;

namespace Godbless.Theme;

// Ozel arka plan (tema plani Task 2): Windows seciciyle secilir, kucultulur (uzun kenar <= 2560, JPEG 85),
// 1/8 boyutta bulanik kopyasi uretilir. Arayuze data URL gider; orijinal dosya yolu saklanmaz ve kayda yazilmaz.
internal sealed class BackgroundService(string dataDir, IEventSink events, RollingLog log, IWin32Window owner)
{
    private const int MaxLongSide = 2560;
    private readonly BackgroundStore _store = new(dataDir);

    public void SendCurrent() => Task.Run(() => Send(_store.Read()));

    public void Pick()
    {
        string? path;
        using (var dialog = new OpenFileDialog
        {
            Title = "Arka plan görseli seç",
            Filter = "Görseller|*.jpg;*.jpeg;*.png;*.bmp",
            CheckFileExists = true,
            Multiselect = false,
        })
        {
            path = dialog.ShowDialog(owner) == DialogResult.OK ? dialog.FileName : null;
        }
        if (path is null) return;
        _ = Task.Run(() => Import(path));
    }

    public void Clear()
    {
        _store.Remove();
        Send(null);
    }

    private void Import(string path)
    {
        try
        {
            if (!ImageRules.IsBackgroundFile(path, new FileInfo(path).Length))
            {
                log.Warn("Arka plan gorseli uygun degil (tur ya da boyut)");
                return;
            }
            if (GdiImage.Decode(path, MaxLongSide) is not { } img)
            {
                log.Warn("Arka plan gorseli okunamadi");
                return;
            }
            var (bw, bh) = ImageMath.Fit(img.W, img.H, Math.Max(1, Math.Max(img.W, img.H) / 8));
            var small = GdiImage.Scale(img.Bgra, img.W, img.H, bw, bh);
            ImageMath.BoxBlur(small.Bgra, small.W, small.H, 6);
            ImageMath.BoxBlur(small.Bgra, small.W, small.H, 6);
            var bg = new StoredBackground(
                GdiImage.EncodeJpeg(img.Bgra, img.W, img.H, 85),
                GdiImage.EncodeJpeg(small.Bgra, small.W, small.H, 80),
                ImageMath.AverageLuminance(small.Bgra));
            _store.Replace(bg.Image, bg.Blurred, bg.Luminance);
            Send(bg);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.Error("Arka plan kaydedilemedi", ex);
        }
    }

    private void Send(StoredBackground? bg) => events.Send("theme.background", bg is null
        ? new ThemeBackgroundEvent(null, null, 0)
        : new ThemeBackgroundEvent(BackgroundFiles.ToDataUrl(bg.Image), BackgroundFiles.ToDataUrl(bg.Blurred), Math.Round(bg.Luminance, 3)));
}
