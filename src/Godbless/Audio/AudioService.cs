using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Godbless.Core.Audio;
using Godbless.Core.Bridge;
using Godbless.Core.Logging;
using Godbless.Shell;

namespace Godbless.Audio;

// Ses paneli: tum COM cagrilari tek bir MTA is parcaciginda. Durum 2 sn'de bir (oyun modunda 5 sn) okunur ve
// yalnizca degisince gonderilir; komuttan hemen sonra yeniden okunur. Yalnizca ses modulu gorunurken calisir.
internal sealed class AudioService : IDisposable
{
    private readonly IEventSink _events;
    private readonly RollingLog _log;
    private readonly Func<bool> _isGame;
    private readonly BlockingCollection<Action> _work = new();
    private readonly LogThrottle _throttle = new(TimeSpan.FromMinutes(5));
    private readonly Thread _thread;
    private volatile bool _on;
    private IMMDeviceEnumerator? _enumerator;
    private string? _last;
    private HashSet<string> _outputIds = [];
    private Guid _context = Guid.NewGuid();

    public AudioService(IEventSink events, RollingLog log, Func<bool> isGame)
    {
        _events = events;
        _log = log;
        _isGame = isGame;
        _thread = new Thread(Run) { IsBackground = true, Name = "godbless-ses" };
        _thread.SetApartmentState(ApartmentState.MTA);
        _thread.Start();
    }

    public void Subscribe(bool on)
    {
        _on = on;
        Post(() => _last = null); // yeniden acilinca hemen gonder
    }

    public void OnUiReady() => Post(() => _last = null);

    public void SetDefault(string id) => Post(() =>
    {
        if (!_outputIds.Contains(id)) return; // yalnizca listede olan cihaz
        var policy = (IPolicyConfig)new PolicyConfigClientCom();
        try
        {
            policy.SetDefaultEndpoint(id, ERole.Console);
            policy.SetDefaultEndpoint(id, ERole.Multimedia);
            policy.SetDefaultEndpoint(id, ERole.Communications);
        }
        finally
        {
            Marshal.ReleaseComObject(policy);
        }
    });

    public void SetVolume(string target, string? appId, double volume) => Post(() =>
    {
        var level = AudioMath.Clamp(volume);
        if (target == "app") WithApp(appId!, v => v.SetMasterVolume(level, ref _context));
        else WithEndpoint(Flow(target), v => v.SetMasterVolumeLevelScalar(level, ref _context));
    });

    public void SetMute(string target, string? appId, bool muted) => Post(() =>
    {
        if (target == "app") WithApp(appId!, v => v.SetMute(muted, ref _context));
        else WithEndpoint(Flow(target), v => v.SetMute(muted, ref _context));
    });

    // Kisayol paneli eylemleri: sessizligi tersine cevir.
    public void ToggleMute(string target) => Post(() =>
        WithEndpoint(Flow(target), v =>
        {
            v.GetMute(out var muted);
            v.SetMute(!muted, ref _context);
        }));

    public void Dispose() => _work.CompleteAdding();

    private static EDataFlow Flow(string target) => target == "input" ? EDataFlow.Capture : EDataFlow.Render;

    private void Post(Action action)
    {
        if (!_work.IsAddingCompleted) _work.Add(action);
    }

    private void Run()
    {
        try
        {
            while (!_work.IsCompleted)
            {
                var wait = _isGame() ? 5000 : 2000;
                if (_work.TryTake(out var action, wait))
                {
                    Safe(action);
                    if (_on) Safe(Publish); // komut sonucu hemen gorunsun
                }
                else if (_on)
                {
                    Safe(Publish);
                }
            }
        }
        catch (InvalidOperationException)
        {
            // kapanis
        }
        if (_enumerator is not null) Marshal.ReleaseComObject(_enumerator);
    }

    private void Safe(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or ArgumentException or UnauthorizedAccessException)
        {
            if (_throttle.Allow(ex.GetType().Name, DateTimeOffset.Now)) _log.Warn($"Ses: {ex.GetType().Name} 0x{ex.HResult:X8}");
            // Ses hizmeti yeniden baslamis olabilir: numaralandirici bir sonraki turda yeniden alinir.
            if (_enumerator is not null) Marshal.ReleaseComObject(_enumerator);
            _enumerator = null;
        }
    }

    private IMMDeviceEnumerator Enumerator() => _enumerator ??= (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();

    private void Publish()
    {
        var e = Enumerator();
        var outputs = Outputs(e);
        _outputIds = [.. outputs.Select(o => o.Id)];
        var output = Endpoint(e, EDataFlow.Render);
        var input = Endpoint(e, EDataFlow.Capture);
        var apps = Apps(e);
        var state = new AudioStateEvent(outputs, output, input, apps);
        var key = EventEnvelope.Serialize("audio.state", state);
        if (key == _last) return;
        _last = key;
        _events.Send("audio.state", state);
    }

    private static List<AudioDevice> Outputs(IMMDeviceEnumerator e)
    {
        string? defaultId = null;
        try
        {
            e.GetDefaultAudioEndpoint(EDataFlow.Render, ERole.Multimedia, out var d);
            d.GetId(out defaultId);
            Marshal.ReleaseComObject(d);
        }
        catch (COMException)
        {
            // cikis cihazi yok
        }
        var list = new List<AudioDevice>();
        e.EnumAudioEndpoints(EDataFlow.Render, AudioNative.DeviceStateActive, out var devices);
        devices.GetCount(out var count);
        for (uint i = 0; i < count; i++)
        {
            devices.Item(i, out var device);
            device.GetId(out var id);
            list.Add(new AudioDevice(id, Name(device), id == defaultId));
            Marshal.ReleaseComObject(device);
        }
        Marshal.ReleaseComObject(devices);
        return list;
    }

    private static AudioEndpoint? Endpoint(IMMDeviceEnumerator e, EDataFlow flow)
    {
        IMMDevice device;
        try
        {
            e.GetDefaultAudioEndpoint(flow, ERole.Multimedia, out device);
        }
        catch (COMException)
        {
            return null; // bu yonde cihaz yok (ornegin mikrofon takili degil)
        }
        try
        {
            device.GetId(out var id);
            var volume = Activate<IAudioEndpointVolume>(device, AudioNative.IidEndpointVolume);
            try
            {
                volume.GetMasterVolumeLevelScalar(out var level);
                volume.GetMute(out var muted);
                return new AudioEndpoint(id, Name(device), Math.Round(level, 2), muted);
            }
            finally
            {
                Marshal.ReleaseComObject(volume);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(device);
        }
    }

    private static IReadOnlyList<AudioApp> Apps(IMMDeviceEnumerator e)
    {
        var samples = new List<AudioSessionSample>();
        ForEachSession(e, (control, volume) =>
        {
            control.GetState(out var state);
            if (state == 2) return; // AudioSessionStateExpired
            control.GetProcessId(out var pid);
            control.GetDisplayName(out var display);
            volume.GetMasterVolume(out var level);
            volume.GetMute(out var muted);
            samples.Add(new AudioSessionSample(pid, ProcessName(pid), display ?? "", level, muted));
        });
        return AudioMath.Group(samples);
    }

    private void WithApp(string appId, Action<ISimpleAudioVolume> act)
    {
        if (!uint.TryParse(appId, out var target)) return;
        ForEachSession(Enumerator(), (control, volume) =>
        {
            control.GetProcessId(out var pid);
            if (pid == target) act(volume);
        });
    }

    private static void ForEachSession(IMMDeviceEnumerator e, Action<IAudioSessionControl2, ISimpleAudioVolume> act)
    {
        IMMDevice device;
        try
        {
            e.GetDefaultAudioEndpoint(EDataFlow.Render, ERole.Multimedia, out device);
        }
        catch (COMException)
        {
            return;
        }
        var manager = Activate<IAudioSessionManager2>(device, AudioNative.IidSessionManager2);
        manager.GetSessionEnumerator(out var sessions);
        sessions.GetCount(out var count);
        for (var i = 0; i < count; i++)
        {
            sessions.GetSession(i, out var session);
            try
            {
                act((IAudioSessionControl2)session, (ISimpleAudioVolume)session);
            }
            finally
            {
                Marshal.ReleaseComObject(session);
            }
        }
        Marshal.ReleaseComObject(sessions);
        Marshal.ReleaseComObject(manager);
        Marshal.ReleaseComObject(device);
    }

    private void WithEndpoint(EDataFlow flow, Action<IAudioEndpointVolume> act)
    {
        Enumerator().GetDefaultAudioEndpoint(flow, ERole.Multimedia, out var device);
        try
        {
            var volume = Activate<IAudioEndpointVolume>(device, AudioNative.IidEndpointVolume);
            try { act(volume); }
            finally { Marshal.ReleaseComObject(volume); }
        }
        finally
        {
            Marshal.ReleaseComObject(device);
        }
    }

    private static T Activate<T>(IMMDevice device, Guid iid)
    {
        device.Activate(ref iid, AudioNative.ClsctxAll, IntPtr.Zero, out var o);
        return (T)o;
    }

    private static string Name(IMMDevice device)
    {
        device.OpenPropertyStore(0, out var store);
        try
        {
            var key = AudioNative.FriendlyName;
            store.GetValue(ref key, out var value);
            try
            {
                return value.Type == 31 /* VT_LPWSTR */ ? Marshal.PtrToStringUni(value.Value) ?? "" : "";
            }
            finally
            {
                AudioNative.PropVariantClear(ref value);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(store);
        }
    }

    private static string ProcessName(uint pid)
    {
        if (pid == 0) return "";
        try
        {
            using var p = Process.GetProcessById((int)pid);
            return p.ProcessName;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            return "";
        }
    }
}
