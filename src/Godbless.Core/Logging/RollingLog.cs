using System.Text;

namespace Godbless.Core.Logging;

// Donusumlu kayit: godbless.log dolunca godbless.1.log, o da godbless.2.log olur.
// Kural: kayit satirlarina mesaj icerigi yazilmaz; yalnizca olay turu, uygulama adi, sayi ve hata turu.
public sealed class RollingLog(string directory, long maxBytesPerFile = 5_242_880, int maxFiles = 3)
{
    private readonly object _lock = new();

    public void Info(string message) => Write("INFO", message);

    public void Warn(string message) => Write("WARN", message);

    public void Error(string message, Exception? ex = null) =>
        Write("ERROR", ex is null ? message : $"{message} ({ex.GetType().Name}: 0x{ex.HResult:X8})");

    private void Write(string level, string message)
    {
        var line = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff} {level} {message}{Environment.NewLine}";
        lock (_lock)
        {
            try
            {
                Directory.CreateDirectory(directory);
                var current = FileAt(0);
                if (File.Exists(current) && new FileInfo(current).Length + Encoding.UTF8.GetByteCount(line) > maxBytesPerFile)
                    Rotate();
                File.AppendAllText(current, line, new UTF8Encoding(false));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Kayit yazilamazsa uygulama durmamali (salt okunur dosya, yetki; inceleme M14).
            }
        }
    }

    private void Rotate()
    {
        var oldest = FileAt(maxFiles - 1);
        if (File.Exists(oldest)) File.Delete(oldest);
        for (var i = maxFiles - 2; i >= 0; i--)
        {
            var from = FileAt(i);
            if (File.Exists(from)) File.Move(from, FileAt(i + 1));
        }
    }

    private string FileAt(int index) =>
        Path.Combine(directory, index == 0 ? "godbless.log" : $"godbless.{index}.log");
}
