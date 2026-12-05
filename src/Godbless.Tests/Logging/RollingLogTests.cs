using Godbless.Core.Logging;

namespace Godbless.Tests.Logging;

public sealed class RollingLogTests : IDisposable
{
    private readonly TempDir _dir = new();

    public void Dispose() => _dir.Dispose();

    [Fact]
    public void Unwritable_log_file_never_throws()
    {
        // Inceleme M14: OnFatal icindeki kayit hatasi yeniden baslatmayi bozuyordu.
        var log = new RollingLog(_dir.Path);
        log.Info("ilk");
        var file = _dir.File("godbless.log");
        File.SetAttributes(file, FileAttributes.ReadOnly);
        try
        {
            log.Error("ikinci", new InvalidOperationException());
        }
        finally
        {
            File.SetAttributes(file, FileAttributes.Normal);
        }
    }

    [Fact]
    public void Rotates_when_file_exceeds_max()
    {
        var log = new RollingLog(_dir.Path, maxBytesPerFile: 200);

        for (var i = 0; i < 10; i++) log.Info($"satir {i} " + new string('x', 40));

        Assert.True(File.Exists(_dir.File("godbless.log")));
        Assert.True(File.Exists(_dir.File("godbless.1.log")));
    }

    [Fact]
    public void Keeps_at_most_max_files()
    {
        var log = new RollingLog(_dir.Path, maxBytesPerFile: 200, maxFiles: 3);

        for (var i = 0; i < 200; i++) log.Warn($"satir {i} " + new string('x', 40));

        var files = Directory.GetFiles(_dir.Path).Select(f => Path.GetFileName(f)!).OrderBy(f => f, StringComparer.Ordinal).ToArray();
        Assert.Equal(new[] { "godbless.1.log", "godbless.2.log", "godbless.log" }, files);
        Assert.False(File.Exists(_dir.File("godbless.3.log")));
    }
}
