using Godbless.Core.Notify;

namespace Godbless.Tests.Notify;

public sealed class NotifyRequestTests
{
    [Fact]
    public void Parses_title_text_and_app()
    {
        Assert.True(NotifyRequest.TryParseArgs(["--title", "Derleme", "--text", "bitti", "--app", "build"], out var r, out _));
        Assert.Equal(new NotifyRequest("Derleme", "bitti", "build"), r);
    }

    [Fact]
    public void App_defaults_to_local()
    {
        Assert.True(NotifyRequest.TryParseArgs(["--text", "x"], out var r, out _));
        Assert.Equal("Yerel", r!.App);
    }

    public static TheoryData<string[]> BadArgs => new()
    {
        Array.Empty<string>(),
        new[] { "--title" },
        new[] { "--bilinmeyen", "x" },
        new[] { "--title", " ", "--text", "" },
    };

    [Theory]
    [MemberData(nameof(BadArgs))]
    public void Rejects_bad_arguments(string[] args)
    {
        Assert.False(NotifyRequest.TryParseArgs(args, out _, out var error));
        Assert.NotEmpty(error);
    }

    [Fact]
    public void Cleans_control_characters_and_clips_length()
    {
        var r = NotifyRequest.Create("a\r\nb\t c", new string('x', 500), null);

        Assert.Equal("a b c", r.Title);
        Assert.Equal(NotifyRequest.MaxText, r.Text.Length);
        Assert.EndsWith("…", r.Text);
    }

    [Fact]
    public void Wire_round_trips_and_rejects_garbage()
    {
        var r = NotifyRequest.Create("Başlık", "metin", "Claude");

        Assert.Equal(r, NotifyRequest.FromWire(r.ToWire()));
        Assert.Null(NotifyRequest.FromWire("{bozuk"));
        Assert.Null(NotifyRequest.FromWire("""{"title":"a","text":"b","app":"c","fazla":1}"""));
        Assert.Null(NotifyRequest.FromWire(new string('x', NotifyRequest.MaxWireBytes + 1)));
    }
}
