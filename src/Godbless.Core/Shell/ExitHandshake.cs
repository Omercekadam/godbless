namespace Godbless.Core.Shell;

// Cikis el sikismasi (inceleme M6): arayuz hazirsa once "app.exiting" gonderilir, arayuz bekleyen kayitlari
// gonderip "app.exitReady" ile cevap verince ya da sure dolunca cikilir. Cikis tek kez yapilir.
public sealed class ExitHandshake(Action askUi, Action exit)
{
    public static readonly TimeSpan Timeout = TimeSpan.FromMilliseconds(1500);

    private bool _requested;
    private bool _exited;

    public bool Pending => _requested && !_exited;

    public void Request(bool uiReady)
    {
        if (_requested) return;
        _requested = true;
        if (uiReady) askUi();
        else Exit();
    }

    public void UiDone()
    {
        if (Pending) Exit();
    }

    public void TimedOut()
    {
        if (Pending) Exit();
    }

    private void Exit()
    {
        _exited = true;
        exit();
    }
}
