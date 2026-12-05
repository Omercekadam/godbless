namespace Godbless.Core.Notifications;

// Bildirim merkezinden okunan ham bildirim; icerik yalnizca bellekte ve kopruden arayuze gider.
public sealed record RawNotification(
    uint Id,
    string Aumid,
    string App,
    string Template,
    IReadOnlyList<string> Texts,
    DateTimeOffset CreatedAt);
