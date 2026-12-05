using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Godbless.Core.Logging;
using Godbless.Core.Perf;
using Godbless.Shell;
using Microsoft.Web.WebView2.Core;

namespace Godbless.Perf;

// Oyun modunda kendi surecimizi ve WebView2 sureclerini dusuk oncelik + Windows verimlilik moduna (EcoQoS) alir,
// WebView2 bellek hedefini dusurur. Normal moda donerken yalnizca bizim yaptigimiz geri alinir (ProcessLowering):
// Chromium'un arada verdigi oncelik korunur. PID yeniden kullanilabilir: surec baslangic saati tutmuyorsa o
// PID'e dokunulmaz, olen surecler listeden atilir (inceleme M1).
internal sealed class PerfModeApplier(ShellForm shell, RollingLog log)
{
    private const int ProcessPowerThrottling = 4;

    [StructLayout(LayoutKind.Sequential)]
    private struct PROCESS_POWER_THROTTLING_STATE
    {
        public uint Version;
        public uint ControlMask;
        public uint StateMask;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool SetProcessInformation(IntPtr process, int infoClass, ref PROCESS_POWER_THROTTLING_STATE info, uint size);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetProcessInformation(IntPtr process, int infoClass, ref PROCESS_POWER_THROTTLING_STATE info, uint size);

    private readonly record struct Original(DateTime StartTime, ProcessPriorityClass Priority, PROCESS_POWER_THROTTLING_STATE Throttle);

    private readonly Dictionary<int, Original> _originals = [];
    private PerfSettings? _current;

    // Oyun modunda Chromium'un geri aldigi oncelik/EcoQoS ayarlarini yeniden dayatir (ProcessLowering).
    public void Reassert()
    {
        if (_current is not { BelowNormalPriority: true }) return;
        LowerAll();
    }

    public void Apply(PerfSettings settings)
    {
        _current = settings;
        if (settings.BelowNormalPriority)
        {
            LowerAll();
        }
        else
        {
            foreach (var (pid, original) in _originals) Restore(pid, original);
            _originals.Clear();
        }

        if (shell.Core is { } core)
            core.MemoryUsageTargetLevel = settings.LowMemoryTarget ? CoreWebView2MemoryUsageTargetLevel.Low : CoreWebView2MemoryUsageTargetLevel.Normal;
    }

    private void LowerAll()
    {
        var live = ProcessIds().ToHashSet();
        foreach (var dead in _originals.Keys.Where(pid => !live.Contains(pid)).ToList()) _originals.Remove(dead);
        foreach (var pid in live) Lower(pid);
    }

    private IEnumerable<int> ProcessIds()
    {
        yield return Environment.ProcessId;
        var env = shell.WebViewEnvironment;
        if (env is null) yield break;
        foreach (var info in env.GetProcessInfos()) yield return info.ProcessId;
    }

    private void Lower(int pid)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            var throttle = new PROCESS_POWER_THROTTLING_STATE { Version = 1 };
            GetProcessInformation(p.Handle, ProcessPowerThrottling, ref throttle, (uint)Marshal.SizeOf<PROCESS_POWER_THROTTLING_STATE>());
            // Ozgun ayar yalnizca ilk goruste saklanir; ayni PID baska bir surece gecmisse yenilenir.
            var start = p.StartTime;
            if (!_originals.TryGetValue(pid, out var known) || known.StartTime != start)
                _originals[pid] = new Original(start, p.PriorityClass, throttle);

            if (ProcessLowering.NeedsLowering(p.PriorityClass))
                p.PriorityClass = ProcessPriorityClass.BelowNormal;
            if (ProcessLowering.EcoQoS(throttle.ControlMask, throttle.StateMask) is var (control, state))
                SetThrottle(p, throttle with { ControlMask = control, StateMask = state });
        }
        catch (Exception ex) when (ex is ArgumentException or Win32Exception or InvalidOperationException)
        {
            log.Warn($"Surec hafifletilemedi ({ex.GetType().Name})");
        }
    }

    private void Restore(int pid, Original original)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            if (p.StartTime != original.StartTime) return; // PID baska bir surece gecmis
            if (ProcessLowering.RestorePriority(original.Priority, p.PriorityClass) is { } priority)
                p.PriorityClass = priority;
            var now = new PROCESS_POWER_THROTTLING_STATE { Version = 1 };
            if (!GetProcessInformation(p.Handle, ProcessPowerThrottling, ref now, (uint)Marshal.SizeOf<PROCESS_POWER_THROTTLING_STATE>())) return;
            if (ProcessLowering.RestoreThrottle(original.Throttle.ControlMask, original.Throttle.StateMask, now.ControlMask, now.StateMask) is var (control, state))
                SetThrottle(p, now with { ControlMask = control, StateMask = state });
        }
        catch (Exception ex) when (ex is ArgumentException or Win32Exception or InvalidOperationException)
        {
            // surec kapanmis olabilir
        }
    }

    private void SetThrottle(Process p, PROCESS_POWER_THROTTLING_STATE state)
    {
        state.Version = 1;
        if (!SetProcessInformation(p.Handle, ProcessPowerThrottling, ref state, (uint)Marshal.SizeOf<PROCESS_POWER_THROTTLING_STATE>()))
            log.Warn($"Verimlilik modu ayarlanamadi (hata {Marshal.GetLastWin32Error()})");
    }
}
