using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Unicode;

namespace Godbless.Core.Bridge;

public static class BridgeJson
{
    // camelCase; komutlarda fazladan alan, eksik zorunlu alan ve gecersiz null reddedilir.
    // Turkce karakterler kacislanmaz; < > & ' yine kacislanir.
    public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        Encoder = JavaScriptEncoder.Create(UnicodeRanges.All),
    };
}

public static class EventEnvelope
{
    public static string Serialize<T>(string type, T data) =>
        JsonSerializer.Serialize(new Envelope<T>(type, data), BridgeJson.Options);

    private sealed record Envelope<T>(string Type, T Data);
}
