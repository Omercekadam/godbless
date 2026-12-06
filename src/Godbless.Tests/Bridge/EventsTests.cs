using Godbless.Core.Bridge;
using Godbless.Core.Notifications;
using Godbless.Core.Shell;

namespace Godbless.Tests.Bridge;

public sealed class EventsTests
{
    [Fact]
    public void Event_uses_camel_case_envelope()
    {
        var json = EventEnvelope.Serialize("media.art", new MediaArtEvent("Spotify.exe", "data:x"));

        Assert.Equal("{\"type\":\"media.art\",\"data\":{\"sessionId\":\"Spotify.exe\",\"dataUrl\":\"data:x\"}}", json);
    }

    [Fact]
    public void Null_fields_are_written_as_null()
    {
        var json = EventEnvelope.Serialize("theme.background", new ThemeBackgroundEvent(null, null, 0.5));

        Assert.Equal("{\"type\":\"theme.background\",\"data\":{\"image\":null,\"blurred\":null,\"luminance\":0.5}}", json);
    }

    [Fact]
    public void Empty_event_has_empty_data_object()
    {
        Assert.Equal("{\"type\":\"power.resumed\",\"data\":{}}", EventEnvelope.Serialize("power.resumed", new PowerResumedEvent()));
        Assert.Equal("{\"type\":\"app.exiting\",\"data\":{}}", EventEnvelope.Serialize("app.exiting", new AppExitingEvent()));
    }

    [Fact]
    public void Notification_tick_matches_contract_shape()
    {
        var n = new RawNotification(7, "a!App", "WhatsApp", "ToastGeneric", ["Kişi", "mesaj"], new DateTimeOffset(2026, 10, 26, 14, 0, 0, TimeSpan.FromHours(3)));

        var json = EventEnvelope.Serialize("notifications.tick", new NotificationsTickEvent([n], [3u]));

        Assert.Equal(
            "{\"type\":\"notifications.tick\",\"data\":{\"added\":[{\"id\":7,\"aumid\":\"a!App\",\"app\":\"WhatsApp\",\"template\":\"ToastGeneric\",\"texts\":[\"Kişi\",\"mesaj\"],\"createdAt\":\"2026-10-26T14:00:00+03:00\"}],\"removed\":[3]}}",
            json);
    }

    [Fact]
    public void Display_changed_matches_contract_shape()
    {
        var screen = new ScreenInfo("id1", 1, "DISPLAY2", new Rect(-1920, 357, 1920, 1080), new Rect(-1920, 357, 1920, 1080), false, 1.0);

        var json = EventEnvelope.Serialize("display.changed", new DisplayChangedEvent([screen]));

        Assert.Equal(
            "{\"type\":\"display.changed\",\"data\":{\"screens\":[{\"id\":\"id1\",\"index\":1,\"name\":\"DISPLAY2\",\"bounds\":{\"x\":-1920,\"y\":357,\"width\":1920,\"height\":1080},\"workArea\":{\"x\":-1920,\"y\":357,\"width\":1920,\"height\":1080},\"primary\":false,\"scale\":1}]}}",
            json);
    }
}
