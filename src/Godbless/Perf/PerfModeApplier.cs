using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Godbless.Core.Logging;
using Godbless.Core.Perf;
using Godbless.Shell;
using Microsoft.Web.WebView2.Core;

namespace Godbless.Perf;

// Oyun modunda kendi surecimizi ve WebView2 sureclerini dusuk oncelik + Windows verimlilik moduna (EcoQoS) alir,
// WebView2 bellek hedefini dusurur. Normal moda donerken her surecin ONCEKI ayari geri yuklenir
// (Chromium bazi yardimci surecleri zaten "bosta" oncelikte tutuyor; onlari yukseltmiyoruz).
internal sealed class PerfModeApplier(ShellForm shell, RollingLog log)
{
    private const int ProcessPowerThrottling = 4;
    private const uint PROCESS_POWER_THROTTLING_EXECUTION_SPEED = 0x1;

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

    private readonly Dictionary<int, (ProcessPriorityClass Priority, PROCESS_POWER_THROTTLING_STATE Throttle)> _originals = [];

    public void Apply(PerfSettings settings)
    {
        if (settings.BelowNormalPriority)
        {
            foreach (var pid in ProcessIds()) Lower(pid);
        }
        else
        {
            foreach (var (pid, original) in _originals) Restore(pid, original);
            _originals.Clear();
        }

        if (shell.Core is { } core)
            core.MemoryUsageTargetLevel = settings.LowMemoryTarget ? CoreWebView2MemoryUsageTargetLevel.Low : CoreWebView2MemoryUsageTargetLevel.Normal;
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
        if (_originals.ContainsKey(pid)) return;
        try
        {
            using var p = Process.GetProcessById(pid);
            var throttle = new PROCESS_POWER_THROTTLING_STATE { Version = 1 };
            GetProcessInformation(p.Handle, ProcessPowerThrottling, ref throttle, (uint)Marshal.SizeOf<PROCESS_POWER_THROTTLING_STATE>());
            _originals[pid] = (p.PriorityClass, throttle);

            if (p.PriorityClass is not (ProcessPriorityClass.Idle or ProcessPriorityClass.BelowNormal))
                p.PriorityClass = ProcessPriorityClass.BelowNormal;
            var eco = throttle with
            {
                ControlMask = throttle.ControlMask | PROCESS_POWER_THROTTLING_EXECUTION_SPEED,
                StateMask = throttle.StateMask | PROCESS_POWER_THROTTLING_EXECUTION_SPEED,
            };
            SetThrottle(p, eco);
        }
        catch (Exception ex) when (ex is ArgumentException or Win32Exception or InvalidOperationException)
        {
            log.Warn($"Surec hafifletilemedi ({ex.GetType().Name})");
        }
    }

    private void Restore(int pid, (ProcessPriorityClass Priority, PROCESS_POWER_THROTTLING_STATE Throttle) original)
    {
        try
        {
            using var p = Process.GetProcessById(pid);
            p.PriorityClass = original.Priority;
            SetThrottle(p, original.Throttle);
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
