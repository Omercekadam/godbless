using System.Collections.Concurrent;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Godbless.Core.Bridge;
using Godbless.Core.Logging;
using Godbless.Core.Notifications;
using Godbless.Core.Shortcuts;
using Godbless.Shell;

namespace Godbless.Icons;

// Bildirim kartlarindaki uygulama logosu (Faz 4): kabugun "Uygulamalar" klasorundeki ogeden 32 px resim
// (shell:AppsFolder\<AUMID>); paketli ve masaustu uygulamalarinda ayni yol. Yalnizca bilinen AUMID'ler; onbellekte tutulur.
internal sealed class AppIconService(KnownAumids known, IEventSink events, RollingLog log)
{
    private readonly ConcurrentDictionary<string, string?> _cache = new();
    private readonly LogThrottle _throttle = new(TimeSpan.FromMinutes(10));

    public void Request(string aumid)
    {
        if (!known.Contains(aumid)) return;
        Fetch(aumid, aumid);
    }

    // Baslat menusu kisayolunun logosu: appId kayitli bir kisayolun hedefidir ve yalnizca cekirdek cagirir.
    // Olay "shortcut:<id>" anahtariyla gider; hedef arayuze gitmez.
    public void RequestFor(string key, string appId) => Fetch(key, appId);

    private void Fetch(string key, string aumid)
    {
        if (!_cache.TryAdd(key, null))
        {
            // okunuyor (null) ya da okunmus; okunmussa yeniden gonder
            if (_cache.TryGetValue(key, out var cached) && cached is not null) events.Send("app.icon", new AppIconEvent(key, cached));
            return;
        }
        // Kabuk COM'u STA ister: ayri bir STA is parcaciginda okunur, arayuz bekletilmez.
        var thread = new Thread(() =>
        {
            var url = Load(aumid, IconSizes.For(key));
            // Okunamadiysa onbellege yazilmaz: uygulama yeni kurulmus/kayitli olmayabilir, arayuz sonra yeniden ister.
            if (url is null) _cache.TryRemove(key, out _);
            else
            {
                _cache[key] = url;
                events.Send("app.icon", new AppIconEvent(key, url));
            }
        }) { IsBackground = true, Name = "godbless-ikon" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    private string? Load(string aumid, int size)
    {
        IntPtr hbitmap = IntPtr.Zero;
        try
        {
            var iid = typeof(IShellItemImageFactory).GUID;
            var hr = SHCreateItemFromParsingName($"shell:AppsFolder\\{aumid}", IntPtr.Zero, ref iid, out var factory);
            if (hr != 0 || factory is null) return Fail($"oge 0x{hr:X8}");
            try
            {
                var ir = factory.GetImage(new NativeSize(size, size), 0x0 /* SIIGBF_RESIZETOFIT */, out hbitmap);
                if (ir != 0) return Fail($"resim 0x{ir:X8}");
            }
            finally
            {
                Marshal.ReleaseComObject(factory);
            }
            using var bmp = ToBitmap(hbitmap);
            if (bmp is null) return Fail("bit");
            using var ms = new MemoryStream();
            bmp.Save(ms, ImageFormat.Png);
            return "data:image/png;base64," + Convert.ToBase64String(ms.ToArray());
        }
        catch (Exception ex) when (ex is COMException or ArgumentException or ExternalException or InvalidCastException)
        {
            if (_throttle.Allow(ex.GetType().Name, DateTimeOffset.Now)) log.Warn($"Uygulama logosu okunamadi: {ex.GetType().Name}");
            return null;
        }
        finally
        {
            if (hbitmap != IntPtr.Zero) DeleteObject(hbitmap);
        }
    }

    private string? Fail(string stage)
    {
        if (_throttle.Allow(stage, DateTimeOffset.Now)) log.Warn($"Uygulama logosu alinamadi ({stage})");
        return null;
    }

    // Image.FromHbitmap saydamligi kaybeder; DIB bolumunun bitleri dogrudan okunur (on carpilmis ARGB).
    private static Bitmap? ToBitmap(IntPtr hbitmap)
    {
        var ds = new DibSection();
        if (GetObject(hbitmap, Marshal.SizeOf<DibSection>(), ref ds) == 0 || ds.Bitmap.Bits == IntPtr.Zero || ds.Bitmap.BitsPixel != 32)
            return null;
        var w = ds.Bitmap.Width;
        var h = ds.Bitmap.Height;
        var stride = ds.Bitmap.WidthBytes;
        var src = new Bitmap(w, h, stride, PixelFormat.Format32bppPArgb, ds.Bitmap.Bits);
        var copy = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(copy)) g.DrawImage(src, 0, 0, w, h);
        src.Dispose();
        if (ds.Header.Height > 0) copy.RotateFlip(RotateFlipType.RotateNoneFlipY); // alttan yukari DIB
        return copy;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeSize(int cx, int cy)
    {
        public int Cx = cx;
        public int Cy = cy;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeBitmap
    {
        public int Type;
        public int Width;
        public int Height;
        public int WidthBytes;
        public ushort Planes;
        public ushort BitsPixel;
        public IntPtr Bits;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public uint Size;
        public int Width;
        public int Height;
        public ushort Planes;
        public ushort BitCount;
        public uint Compression;
        public uint SizeImage;
        public int XPelsPerMeter;
        public int YPelsPerMeter;
        public uint ClrUsed;
        public uint ClrImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DibSection
    {
        public NativeBitmap Bitmap;
        public BitmapInfoHeader Header;
        public uint Field0;
        public uint Field1;
        public uint Field2;
        public IntPtr Section;
        public uint Offset;
    }

    [ComImport, Guid("BCC18B79-BA16-442F-80C4-8A59C30C463B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellItemImageFactory
    {
        [PreserveSig]
        int GetImage(NativeSize size, int flags, out IntPtr hbitmap);
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, PreserveSig = true)]
    private static extern int SHCreateItemFromParsingName(string path, IntPtr bindCtx, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IShellItemImageFactory factory);

    [DllImport("gdi32.dll")]
    private static extern int GetObject(IntPtr h, int size, ref DibSection obj);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr h);
}
