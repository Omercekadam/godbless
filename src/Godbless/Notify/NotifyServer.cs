using System.IO.Pipes;
using System.Text;
using Godbless.Core.Bridge;
using Godbless.Core.Claude;
using Godbless.Core.Logging;
using Godbless.Core.Notify;
using Godbless.Shell;

namespace Godbless.Notify;

// \\.\pipe\godbless: yalnizca ayni kullanicinin sureclerine acik (CurrentUserOnly); tek satir JSON, sinirli boyut.
// Gelen kart duz metindir, diske ve kayda yazilmaz. Dakikada en fazla 30 kart (dongude kalan bir betik paneli bogmasin).
internal sealed class NotifyServer : IDisposable
{
    private const int PerMinute = 30;
    private readonly IEventSink _events;
    private readonly RollingLog _log;
    private readonly CancellationTokenSource _cts = new();
    private readonly Queue<DateTimeOffset> _recent = new();
    private readonly LogThrottle _throttle = new(TimeSpan.FromMinutes(5));

    public NotifyServer(IEventSink events, RollingLog log)
    {
        _events = events;
        _log = log;
        _ = Task.Run(() => LoopAsync(_cts.Token));
    }

    public void Dispose() => _cts.Cancel();

    // `godbless usage` (Claude Code statusLine) ile gelen kullanim yuzdeleri; sinir yok, son deger gecerli.
    public event Action<ClaudeUsage>? UsageReceived;

    private async Task LoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var server = new NamedPipeServerStream(
                    NotifyRequest.PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await server.WaitForConnectionAsync(ct).ConfigureAwait(false);
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeout.CancelAfter(TimeSpan.FromSeconds(2));
                var line = await ReadLineAsync(server, timeout.Token).ConfigureAwait(false);
                if (line is null) continue;
                if (ClaudeUsage.FromWire(line) is { } usage)
                {
                    UsageReceived?.Invoke(usage);
                    continue;
                }
                var request = NotifyRequest.FromWire(line);
                if (request is null || !Allow(DateTimeOffset.Now)) continue;
                _events.Send("local.notify", new LocalNotifyEvent(request.Title, request.Text, request.App));
            }
            catch (OperationCanceledException) when (ct.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex) when (ex is IOException or OperationCanceledException or UnauthorizedAccessException)
            {
                // Kanal baska bir surecte aciksa (ikinci kopya) ya da istemci yarida birakti: kisa bekleyip yeniden dene.
                if (_throttle.Allow(ex.GetType().Name, DateTimeOffset.Now)) _log.Warn($"Bildirim kanali: {ex.GetType().Name}");
                try { await Task.Delay(1000, ct).ConfigureAwait(false); } catch (OperationCanceledException) { return; }
            }
        }
    }

    private bool Allow(DateTimeOffset now)
    {
        while (_recent.Count > 0 && now - _recent.Peek() > TimeSpan.FromMinutes(1)) _recent.Dequeue();
        if (_recent.Count >= PerMinute) return false;
        _recent.Enqueue(now);
        return true;
    }

    private static async Task<string?> ReadLineAsync(Stream stream, CancellationToken ct)
    {
        var buffer = new byte[NotifyRequest.MaxWireBytes + 1];
        var total = 0;
        while (total < buffer.Length)
        {
            var read = await stream.ReadAsync(buffer.AsMemory(total), ct).ConfigureAwait(false);
            if (read == 0) break;
            total += read;
            var newline = Array.IndexOf(buffer, (byte)'\n', 0, total);
            if (newline >= 0) return Encoding.UTF8.GetString(buffer, 0, newline);
        }
        return total is > 0 and <= NotifyRequest.MaxWireBytes ? Encoding.UTF8.GetString(buffer, 0, total) : null;
    }
}

// Ikinci surec: `godbless notify ...` mesaji kanala yazip cikar. Panel acik degilse 1 doner.
internal static class NotifyClient
{
    // Claude Code statusLine komutu: stdin'deki JSON'dan yalnizca rate_limits alinir, panele gonderilir,
    // durum satiri metni basilir. Panel kapaliysa yine metni basar; Claude Code'u hic bekletmez (kisa zaman asimi).
    public static int Usage()
    {
        string input;
        try
        {
            using var stdin = Console.OpenStandardInput();
            using var reader = new StreamReader(stdin, Encoding.UTF8);
            var buffer = new char[ClaudeUsage.MaxStdinBytes];
            var read = reader.ReadBlock(buffer, 0, buffer.Length);
            input = new string(buffer, 0, read);
        }
        catch (IOException)
        {
            return 0;
        }
        var usage = ClaudeUsage.FromStatusLine(input, out var model);
        if (usage is null) return 0;
        if (!usage.IsEmpty)
        {
            try
            {
                using var client = new NamedPipeClientStream(".", NotifyRequest.PipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly);
                client.Connect(300);
                client.Write(Encoding.UTF8.GetBytes(usage.ToWire() + "\n"));
                client.Flush();
            }
            catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
            {
                // panel kapali: yalnizca durum satiri
            }
        }
        using var stdout = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false));
        stdout.Write(usage.StatusText(model));
        return 0;
    }

    public static int Run(string[] args)
    {
        AttachConsole(-1); // komut satirindan cagrildiysa hata mesaji gorunsun
        if (!NotifyRequest.TryParseArgs(args, out var request, out var error))
        {
            Console.Error.WriteLine($"godbless notify: {error}");
            Console.Error.WriteLine("Kullanim: godbless notify --title \"...\" --text \"...\" [--app \"...\"]");
            return 2;
        }
        try
        {
            using var client = new NamedPipeClientStream(".", NotifyRequest.PipeName, PipeDirection.Out, PipeOptions.CurrentUserOnly);
            client.Connect(2000);
            var bytes = Encoding.UTF8.GetBytes(request!.ToWire() + "\n");
            client.Write(bytes);
            client.Flush();
            return 0;
        }
        catch (Exception ex) when (ex is TimeoutException or IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine("godbless notify: panel acik degil");
            return 1;
        }
    }

    [System.Runtime.InteropServices.DllImport("kernel32.dll")]
    private static extern bool AttachConsole(int processId);
}
