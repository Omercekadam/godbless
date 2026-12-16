using Godbless.Core.Bridge;
using Godbless.Core.Imaging;
using Godbless.Core.Logging;
using Godbless.Imaging;
using Godbless.Shell;

namespace Godbless.Theme;

// Fotograf karti: Windows seciciyle (birden fazla) secilir, uzun kenar <= 1920 (yakinlastirmaya pay) JPEG kopyasi veri klasorunde durur.
// Dosya adi ve yolu saklanmaz, kayda yazilmaz; gorseller hicbir yere gonderilmez.
internal sealed class PhotoService(string dataDir, IEventSink events, RollingLog log, IWin32Window owner)
{
    private const int MaxLongSide = 1920;
    private readonly PhotoStore _store = new(Path.Combine(dataDir, "photos"));

    public void SendList() => events.Send("photos.list", new PhotosListEvent(_store.List()));

    public void Pick()
    {
        string[] paths;
        using (var dialog = new OpenFileDialog
        {
            Title = "Fotoğraf seç",
            Filter = "Görseller|*.jpg;*.jpeg;*.png;*.bmp",
            CheckFileExists = true,
            Multiselect = true,
        })
        {
            if (dialog.ShowDialog(owner) != DialogResult.OK) return;
            paths = dialog.FileNames;
        }
        _ = Task.Run(() => Import(paths));
    }

    public Task GetAsync(string id) => Task.Run(() =>
    {
        if (_store.Read(id) is { } jpeg) events.Send("photos.data", new PhotosDataEvent(id, BackgroundFiles.ToDataUrl(jpeg)));
        else SendList(); // dosya elle silinmis: arayuz listesini tazelesin
    });

    public void Remove(string id)
    {
        try
        {
            _store.Remove(id);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            log.Error("Fotograf silinemedi", ex);
        }
        SendList();
    }

    private void Import(string[] paths)
    {
        foreach (var path in paths)
        {
            try
            {
                if (!ImageRules.IsBackgroundFile(path, new FileInfo(path).Length) || GdiImage.Decode(path, MaxLongSide) is not { } img)
                {
                    log.Warn("Fotograf okunamadi (tur ya da boyut)");
                    continue;
                }
                if (_store.Add(GdiImage.EncodeJpeg(img.Bgra, img.W, img.H, 85), DateTime.UtcNow) is null) break;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                log.Error("Fotograf kaydedilemedi", ex);
                break;
            }
        }
        SendList();
    }
}
