using System.Text.Json;

namespace Godbless.Core.Notes;

// MCP'nin stdio bicimi: satir basina bir JSON-RPC mesaji. Yalnizca arac sunar (kaynak, istem, bildirim yok).
public sealed class McpSession(string version, Func<string, JsonElement, Task<ToolReply>> call)
{
    private static readonly string[] Protocols = ["2024-11-05", "2025-03-26", "2025-06-18", "2025-11-25"];
    private static readonly JsonElement NoArgs = JsonDocument.Parse("{}").RootElement.Clone();

    // Cevap satiri; bildirimlere cevap verilmez (null).
    public async Task<string?> HandleAsync(string line)
    {
        JsonElement message;
        try
        {
            using var doc = JsonDocument.Parse(line);
            message = doc.RootElement.Clone();
        }
        catch (JsonException)
        {
            return Error(null, -32700, "JSON okunamadi");
        }
        if (message.ValueKind != JsonValueKind.Object || !message.TryGetProperty("method", out var m) || m.ValueKind != JsonValueKind.String)
            return message.ValueKind == JsonValueKind.Object && message.TryGetProperty("result", out _) ? null : Error(null, -32600, "Gecersiz istek");
        if (!message.TryGetProperty("id", out var id) || id.ValueKind is not (JsonValueKind.String or JsonValueKind.Number)) return null;
        var hasParams = message.TryGetProperty("params", out var p) && p.ValueKind == JsonValueKind.Object;

        switch (m.GetString())
        {
            case "initialize":
                var asked = hasParams && p.TryGetProperty("protocolVersion", out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;
                return Result(id, new
                {
                    protocolVersion = Protocols.Contains(asked) ? asked : Protocols[^1],
                    capabilities = new { tools = new { } },
                    serverInfo = new { name = "godbless", title = "godbless paneli", version },
                    instructions = NoteTools.Instructions,
                });
            case "ping":
                return Result(id, new { });
            case "tools/list":
                return Result(id, new { tools = NoteTools.Definitions });
            case "tools/call":
                if (!hasParams || !p.TryGetProperty("name", out var n) || n.ValueKind != JsonValueKind.String || !NoteTools.Names.Contains(n.GetString()!))
                    return Error(id, -32602, "Bilinmeyen arac");
                var args = p.TryGetProperty("arguments", out var a) && a.ValueKind == JsonValueKind.Object ? a : NoArgs;
                var reply = await call(n.GetString()!, args).ConfigureAwait(false);
                return Result(id, new { content = new[] { new { type = "text", text = reply.Text } }, isError = !reply.Ok });
            default:
                return Error(id, -32601, "Bilinmeyen yontem");
        }
    }

    private static string Result(JsonElement id, object result) => JsonSerializer.Serialize(new { jsonrpc = "2.0", id, result }, NotesWire.Options);

    private static string Error(JsonElement? id, int code, string message) =>
        JsonSerializer.Serialize(new { jsonrpc = "2.0", id, error = new { code, message } }, NotesWire.Options);
}
