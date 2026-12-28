using System.IO.Pipes;
using System.Text;
using System.Text.Json;
using Godbless.Core.Notes;

// Claude Code oturumu basina bir tane calisir ve oturum bitince (stdin kapaninca) cikar. Diske ve kayda bir sey yazmaz.
using var stdin = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
await using var stdout = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };

var session = new McpSession(typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "1.0.0", AskPanel);
while (await stdin.ReadLineAsync() is { } line)
{
    if (string.IsNullOrWhiteSpace(line)) continue;
    if (await session.HandleAsync(line) is { } reply) await stdout.WriteLineAsync(reply);
}

static async Task<ToolReply> AskPanel(string tool, JsonElement args)
{
    var request = NotesWire.Request(tool, args);
    if (Encoding.UTF8.GetByteCount(request) >= NotesWire.MaxRequestBytes) return new(false, "İstek çok büyük. Not metni en fazla 20000 karakter olabilir.");
    try
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        await using var pipe = new NamedPipeClientStream(".", NotesWire.PipeName, PipeDirection.InOut, PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        await pipe.ConnectAsync(2000, timeout.Token);
        await NotesWire.WriteLineAsync(pipe, request, timeout.Token);
        var line = await NotesWire.ReadLineAsync(pipe, NotesWire.MaxReplyBytes, timeout.Token);
        return (line is null ? null : NotesWire.ReadReply(line)) ?? new(false, "Panel cevap vermedi.");
    }
    catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException or OperationCanceledException)
    {
        return new(false, "godbless paneline ulaşılamadı: panel açık değil ya da Ayarlar > Claude bölümünde \"görsün\" kapalı. Kullanıcıya söyle.");
    }
}
