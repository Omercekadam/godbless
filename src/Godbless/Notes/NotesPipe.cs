using System.Collections.Concurrent;
using System.IO.Pipes;
using Godbless.Core.Bridge;
using Godbless.Core.Logging;
using Godbless.Core.Notes;
using Godbless.Shell;

namespace Godbless.Notes;

// Claude'un yardimci programinin baglandigi boru (yalnizca ayni kullanici). Istek arayuze gider: notlarin tek yazari odur,
// izinler ve cakisma kurallari oradadir. Kapaliyken boru hic yoktur. Icerik kayda yazilmaz.
internal sealed class NotesPipe(IEventSink events, RollingLog log) : IDisposable
{
    private const int Instances = 8;
    private static readonly TimeSpan ReplyTimeout = TimeSpan.FromSeconds(8);
    private readonly ConcurrentDictionary<int, TaskCompletionSource<ToolReply>> _waiting = new();
    private readonly LogThrottle _throttle = new(TimeSpan.FromMinutes(5));
    private CancellationTokenSource? _cts;
    private int _lastId;

    public void Listen(bool on)
    {
        if (on == _cts is not null) return;
        if (on)
        {
            var cts = _cts = new CancellationTokenSource();
            _ = Task.Run(() => LoopAsync(cts.Token));
        }
        else
        {
            _cts!.Cancel();
            _cts = null;
        }
    }

    public void OnReply(int id, bool ok, string text)
    {
        if (_waiting.TryRemove(id, out var w)) w.TrySetResult(new ToolReply(ok, text));
    }

    public void Dispose() => Listen(false);

    private async Task LoopAsync(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            NamedPipeServerStream? server = null;
            try
            {
                server = new NamedPipeServerStream(NotesWire.PipeName, PipeDirection.InOut, Instances, PipeTransmissionMode.Byte,
                    PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
                await server.WaitForConnectionAsync(ct).ConfigureAwait(false);
                var connected = server;
                server = null;
                _ = Task.Run(() => ServeAsync(connected, ct), CancellationToken.None);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Butun kopyalar dolu ya da kanal baska bir surecte: kisa bekle.
                if (_throttle.Allow(ex.GetType().Name, DateTimeOffset.Now)) log.Warn($"Not kanali: {ex.GetType().Name}");
                try { await Task.Delay(500, ct).ConfigureAwait(false); } catch (OperationCanceledException) { return; }
            }
            finally
            {
                if (server is not null) await server.DisposeAsync().ConfigureAwait(false);
            }
        }
    }

    private async Task ServeAsync(NamedPipeServerStream pipe, CancellationToken ct)
    {
        await using var _ = pipe.ConfigureAwait(false);
        try
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeout.CancelAfter(ReplyTimeout + TimeSpan.FromSeconds(4));
            var line = await NotesWire.ReadLineAsync(pipe, NotesWire.MaxRequestBytes, timeout.Token).ConfigureAwait(false);
            if (line is null || NotesWire.ReadRequest(line) is not { } request) return;
            var reply = await AskUiAsync(request.Tool, request.Args, timeout.Token).ConfigureAwait(false);
            if (NoteTools.Changes(request.Tool)) log.Info($"Claude: {request.Tool} {(reply.Ok ? "tamam" : "reddedildi")}");
            await NotesWire.WriteLineAsync(pipe, NotesWire.Reply(reply), timeout.Token).ConfigureAwait(false);
            // Karsi taraf okumadan kapatmak cevabi dusurur; o kapatana kadar beklenir.
            await pipe.ReadAsync(new byte[1], timeout.Token).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is IOException or OperationCanceledException or ObjectDisposedException)
        {
            // istemci yarida birakti ya da panel kapaniyor
        }
    }

    private async Task<ToolReply> AskUiAsync(string tool, string args, CancellationToken ct)
    {
        var id = Interlocked.Increment(ref _lastId);
        var w = new TaskCompletionSource<ToolReply>(TaskCreationOptions.RunContinuationsAsynchronously);
        _waiting[id] = w;
        try
        {
            events.Send("ai.request", new AiRequestEvent(id, tool, args));
            return await w.Task.WaitAsync(ReplyTimeout, ct).ConfigureAwait(false);
        }
        catch (TimeoutException)
        {
            return new ToolReply(false, "Panel şu an cevap vermiyor (açılıyor olabilir). Birazdan yeniden dene.");
        }
        finally
        {
            _waiting.TryRemove(id, out _);
        }
    }
}
