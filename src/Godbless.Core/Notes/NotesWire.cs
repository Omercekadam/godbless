using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Godbless.Core.Notes;

public sealed record ToolReply(bool Ok, string Text);

// Yardimci program ile panel arasindaki boru: baglanti basina bir istek satiri, bir cevap satiri (JSON, UTF-8).
// Boru yalnizca ayni Windows kullanicisina aciktir ve ancak Ayarlar > Claude aciksa vardir.
public static class NotesWire
{
    public const string PipeName = "godbless-notlar";
    public const int MaxRequestBytes = 256 * 1024;
    public const int MaxReplyBytes = 4 * 1024 * 1024;

    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    public static string Request(string tool, JsonElement args) => JsonSerializer.Serialize(new { tool, args }, Options);

    // Yalnizca bilinen araclar ve nesne bicimindeki bilgiler gecer.
    public static (string Tool, string Args)? ReadRequest(string line)
    {
        try
        {
            using var doc = JsonDocument.Parse(line);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object
                || !root.TryGetProperty("tool", out var tool) || tool.ValueKind != JsonValueKind.String
                || !root.TryGetProperty("args", out var args) || args.ValueKind != JsonValueKind.Object) return null;
            var name = tool.GetString()!;
            return NoteTools.Names.Contains(name) ? (name, args.GetRawText()) : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static string Reply(ToolReply reply) => JsonSerializer.Serialize(reply, Options);

    public static ToolReply? ReadReply(string line)
    {
        try
        {
            return JsonSerializer.Deserialize<ToolReply>(line, Options) is { Text: not null } r ? r : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static async Task WriteLineAsync(Stream stream, string line, CancellationToken ct)
    {
        await stream.WriteAsync(Encoding.UTF8.GetBytes(line + "\n"), ct).ConfigureAwait(false);
        await stream.FlushAsync(ct).ConfigureAwait(false);
    }

    // Satir sinirdan uzunsa ya da baglanti satir bitmeden kapandiysa null.
    public static async Task<string?> ReadLineAsync(Stream stream, int maxBytes, CancellationToken ct)
    {
        var buffer = new byte[8192];
        using var line = new MemoryStream();
        while (true)
        {
            var read = await stream.ReadAsync(buffer, ct).ConfigureAwait(false);
            if (read == 0) return null;
            var end = Array.IndexOf(buffer, (byte)'\n', 0, read);
            line.Write(buffer, 0, end < 0 ? read : end);
            if (line.Length > maxBytes) return null;
            if (end >= 0) return Encoding.UTF8.GetString(line.GetBuffer(), 0, (int)line.Length);
        }
    }
}
