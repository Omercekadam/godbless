using System.Runtime.InteropServices;
using Godbless.Core.Bridge;
using Godbless.Core.Logging;
using Godbless.Core.Media;
using Godbless.Shell;

namespace Godbless.Audio;

// Soz karti isigi icin muzik uygulamasinin sesinden vurus ve seviye, spektrum karti icin frekans cubuklari cikarir.
// Yalnizca arayuz istediginde (beat.subscribe, spectrum.subscribe) ve hedef parca calarken yakalar. Ses verisi bellekte islenip atilir: diske, kayda ya da
// aga gitmez. Kayda surec adi ve parca adi yazilmaz.
internal sealed class BeatCapture : IDisposable
{
    private readonly IEventSink _events;
    private readonly RollingLog _log;
    private readonly object _gate = new();
    private readonly CaptureRetryPolicy _retry = new();
    private readonly System.Threading.Timer _retryTimer;
    private volatile bool _wantBeat;
    private volatile bool _wantSpectrum;
    private MediaTrack? _target;
    private Session? _session;
    private string? _sentStatus;
    private bool _silenceLogged;
    private bool _disposed;

    public BeatCapture(IEventSink events, RollingLog log)
    {
        _events = events;
        _log = log;
        _retryTimer = new System.Threading.Timer(_ => Reconcile(), null, Timeout.Infinite, Timeout.Infinite);
    }

    public void SetWanted(bool on)
    {
        lock (_gate)
        {
            _wantBeat = on;
            _sentStatus = null; // yeniden kurulan arayuz durumu bir kez daha alsin
        }
        Reconcile();
    }

    public void SetSpectrum(bool on)
    {
        lock (_gate)
        {
            _wantSpectrum = on;
            _sentStatus = null;
        }
        Reconcile();
    }

    public void SetTarget(MediaTrack? track)
    {
        lock (_gate) _target = track;
        Reconcile();
    }

    private void Reconcile()
    {
        lock (_gate)
        {
            if (_disposed) return;
            var wantSession = (_wantBeat || _wantSpectrum) && _target is { Playing: true } t ? t.SessionId : null;
            if (_session is { } running && running.SessionId == wantSession)
            {
                SendStatus(running.Started ? "listening" : null);
                return;
            }
            _session?.Stop();
            _session = null;
            if (wantSession is null)
            {
                _retryTimer.Change(Timeout.Infinite, Timeout.Infinite);
                SendStatus("off");
                return;
            }
            var now = DateTimeOffset.UtcNow;
            if (!_retry.ShouldRetry(now))
            {
                SendStatus("unavailable");
                ScheduleRetry();
                return;
            }
            var pid = ProcessFinder.Find(wantSession);
            if (pid is null)
            {
                FailLocked(now, "Vurus: muzik uygulamasinin sureci bulunamadi");
                return;
            }
            _session = new Session(this, wantSession, pid.Value);
            _session.Start();
        }
    }

    private void ScheduleRetry() => _retryTimer.Change(CaptureRetryPolicy.Interval + TimeSpan.FromMilliseconds(50), Timeout.InfiniteTimeSpan);

    private void FailLocked(DateTimeOffset now, string message)
    {
        if (_retry.Failed(now)) _log.Warn(message);
        SendStatus("unavailable");
        ScheduleRetry();
    }

    private void SendStatus(string? status)
    {
        if (status is null || status == _sentStatus) return;
        _sentStatus = status;
        _events.Send("media.beatSource", new MediaBeatSourceEvent(status));
    }

    private void OnStarted(Session session)
    {
        lock (_gate)
        {
            if (_session != session) return;
            _retry.Succeeded();
            SendStatus("listening");
        }
    }

    // Parca caliyor gorunurken yakalamadan hic ses gelmiyor: uygulama yeniden acilmis (surec degismis) olabilir.
    // Surec degistiyse yeni surece gecilir; degismediyse yalnizca bir kez kayda yazilir.
    private void OnSilent(Session session)
    {
        lock (_gate)
        {
            if (_session != session || _disposed) return;
            if (!_silenceLogged)
            {
                _silenceLogged = true;
                _log.Warn("Vurus: yakalama acik ama muzik uygulamasindan ses gelmiyor");
            }
            if (ProcessFinder.Find(session.SessionId) is not { } pid || pid == session.ProcessId) return;
            session.Stop();
            _session = new Session(this, session.SessionId, pid);
            _session.Start();
        }
    }

    private void OnFailed(Session session, Exception ex)
    {
        lock (_gate)
        {
            if (_session != session || _disposed) return;
            _session = null;
            FailLocked(DateTimeOffset.UtcNow, $"Vurus yakalama baslatilamadi ({ex.GetType().Name}, 0x{ex.HResult:X8})");
        }
    }

    public void Dispose()
    {
        Session? s;
        lock (_gate)
        {
            _disposed = true;
            s = _session;
            _session = null;
        }
        _retryTimer.Dispose();
        s?.Stop();
        s?.Join(TimeSpan.FromSeconds(1));
    }

    // Tek yakalama oturumu: kendi MTA is parcacigi, olay tutamacini bekler, paketleri mono'ya indirip dedektore verir.
    private sealed class Session(BeatCapture owner, string sessionId, int processId)
    {
        private const long SilentMs = 8000;
        private readonly ManualResetEvent _stop = new(false);
        private Thread? _thread;
        private volatile bool _started;

        public string SessionId { get; } = sessionId;
        public int ProcessId { get; } = processId;
        public bool Started => _started;

        public void Start()
        {
            _thread = new Thread(Run) { IsBackground = true, Name = "godbless-vurus", Priority = ThreadPriority.BelowNormal };
            _thread.SetApartmentState(ApartmentState.MTA);
            _thread.Start();
        }

        public void Stop() => _stop.Set();

        public void Join(TimeSpan timeout) => _thread?.Join(timeout);

        private void Run()
        {
            IAudioClient? client = null;
            IAudioCaptureClient? capture = null;
            using var ready = new AutoResetEvent(false);
            try
            {
                (client, capture) = LoopbackInterop.Open(ProcessId, ready.SafeWaitHandle.DangerousGetHandle());
                var detector = new BeatDetector(LoopbackInterop.SampleRate);
                detector.Beat += s => owner._events.Send("media.beat", new MediaBeatEvent(Math.Round(s, 2)));
                detector.Level += l => owner._events.Send("media.level", new MediaLevelEvent(Math.Round(l, 2)));
                var spectrum = new SpectrumAnalyzer(LoopbackInterop.SampleRate);
                spectrum.Frame += bars => owner._events.Send("media.spectrum", new MediaSpectrumEvent(bars));
                client.Start();
                if (_stop.WaitOne(0)) return;
                _started = true;
                owner.OnStarted(this);

                var interleaved = new float[LoopbackInterop.SampleRate / 10 * LoopbackInterop.Channels];
                var mono = new float[LoopbackInterop.SampleRate / 10];
                var handles = new WaitHandle[] { _stop, ready };
                var lastSound = Environment.TickCount64;
                while (WaitHandle.WaitAny(handles, 250) != 0)
                {
                    if (Environment.TickCount64 - lastSound >= SilentMs)
                    {
                        lastSound = Environment.TickCount64;
                        owner.OnSilent(this);
                    }
                    while (capture.GetNextPacketSize(out var next) >= 0 && next > 0)
                    {
                        if (capture.GetBuffer(out var data, out var frames, out var flags, out _, out _) < 0) break;
                        var n = (int)frames;
                        if (n > mono.Length)
                        {
                            mono = new float[n];
                            interleaved = new float[n * LoopbackInterop.Channels];
                        }
                        if ((flags & LoopbackInterop.BufferSilent) != 0 || data == IntPtr.Zero) Array.Clear(mono, 0, n);
                        else
                        {
                            Marshal.Copy(data, interleaved, 0, n * LoopbackInterop.Channels);
                            for (var i = 0; i < n; i++) mono[i] = (interleaved[2 * i] + interleaved[2 * i + 1]) * 0.5f;
                        }
                        capture.ReleaseBuffer(frames);
                        if (mono.AsSpan(0, n).ContainsAnyExcept(0f)) lastSound = Environment.TickCount64;
                        if (owner._wantBeat) detector.Process(mono.AsSpan(0, n));
                        if (owner._wantSpectrum) spectrum.Process(mono.AsSpan(0, n));
                    }
                }
                client.Stop();
            }
            catch (Exception ex) when (ex is COMException or TimeoutException or InvalidCastException or DllNotFoundException or EntryPointNotFoundException)
            {
                owner.OnFailed(this, ex);
            }
            finally
            {
                if (capture is not null) Marshal.ReleaseComObject(capture);
                if (client is not null) Marshal.ReleaseComObject(client);
                // _stop birakilmaz: Stop() oturum bittikten sonra da cagrilabilir.
            }
        }
    }
}
