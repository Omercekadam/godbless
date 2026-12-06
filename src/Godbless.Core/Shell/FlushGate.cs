namespace Godbless.Core.Shell;

// Arayuz yeniden kurulmadan once bekleyen kayitlarini gondersin (app.exiting -> app.exitReady, 1,5 sn sinir).
// ExitHandshake'ten farki: tekrar kullanilir ve sonunda cikmak yerine verilen isi yapar.
public sealed class FlushGate(Action askUi)
{
    public static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(1500);

    private Action? _then;

    public bool Pending => _then is not null;

    public void Request(bool uiReady, Action then)
    {
        if (!uiReady && _then is null)
        {
            then();
            return;
        }
        var wasPending = _then is not null;
        _then = then;
        if (!wasPending) askUi();
    }

    public void UiDone() => Run();

    public void TimedOut() => Run();

    private void Run()
    {
        var then = _then;
        _then = null;
        then?.Invoke();
    }
}
