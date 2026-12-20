using Godbless.Core.Imaging;

namespace Godbless.Tests.Imaging;

public sealed class PhotoStoreTests : IDisposable
{
    private readonly TempDir _temp = new();
    private static readonly DateTime T0 = new(2026, 12, 16, 12, 0, 0, DateTimeKind.Utc);

    public void Dispose() => _temp.Dispose();

    private PhotoStore Create() => new(Path.Combine(_temp.Path, "photos"));

    [Fact]
    public void Keeps_the_order_photos_were_added()
    {
        var s = Create();
        Assert.Empty(s.List());
        var a = s.Add([1], T0)!;
        var b = s.Add([2], T0.AddSeconds(1))!;
        Assert.Equal([a, b], s.List());
        Assert.Equal([2], s.Read(b)!);
        s.Remove(a);
        Assert.Equal([b], s.List());
        Assert.Null(s.Read(a));
    }

    [Fact]
    public void Stops_at_the_limit()
    {
        var s = Create();
        for (var i = 0; i < PhotoStore.Max; i++) Assert.NotNull(s.Add([1], T0.AddSeconds(i)));
        Assert.Null(s.Add([1], T0.AddDays(1)));
    }

    [Fact]
    public void Thumbnail_is_kept_until_the_photo_is_removed()
    {
        var s = Create();
        var a = s.Add([1], T0)!;
        Assert.Null(s.ReadThumb(a));
        s.SaveThumb(a, [9]);
        Assert.Equal([9], s.ReadThumb(a)!);
        Assert.Equal([a], s.List());
        s.Remove(a);
        Assert.Null(s.ReadThumb(a));
        s.SaveThumb(a, [9]); // bu sirada silinmis fotografin onizlemesi geride kalmaz
        Assert.Null(s.ReadThumb(a));
    }

    [Theory]
    [InlineData("../settings")]
    [InlineData("..\\..\\background")]
    [InlineData("")]
    [InlineData("ABCDEF000000000000000000")]
    public void Only_own_ids_are_accepted(string id)
    {
        Assert.False(PhotoStore.IsId(id));
        Assert.Null(Create().Read(id));
        Assert.Null(Create().FileOf(id));
        Assert.Null(Create().ReadThumb(id));
        Create().SaveThumb(id, [1]);
        Create().Remove(id);
    }

    [Fact]
    public void Foreign_files_are_not_listed()
    {
        var s = Create();
        s.Add([1], T0);
        File.WriteAllText(Path.Combine(_temp.Path, "photos", "tatil.jpg"), "x");
        Assert.Single(s.List());
    }
}
