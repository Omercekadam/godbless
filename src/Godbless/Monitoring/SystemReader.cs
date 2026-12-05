using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Godbless.Core.Bridge;
using Godbless.Core.Monitoring;

namespace Godbless.Monitoring;

// CPU (GetSystemTimes), RAM (GlobalMemoryStatusEx), GPU (NVML, surucuyle gelir; yoksa null), acik kalma suresi.
// CPU sicakligi bilincli olarak yok (spec 2: cekirdek surucusu gerekir).
internal sealed class SystemReader : IDisposable
{
    private readonly CpuLoad _cpu = new();
    private readonly TopProcesses _top = new();
    private readonly Nvml? _nvml = Nvml.TryOpen();

    public bool HasGpu => _nvml is not null;

    public double? ReadCpu()
    {
        if (!GetSystemTimes(out var idle, out var kernel, out var user)) return null;
        return _cpu.Update(idle, kernel, user);
    }

    public static (long UsedMb, long TotalMb) ReadRam()
    {
        var status = new MemoryStatusEx { Length = (uint)Marshal.SizeOf<MemoryStatusEx>() };
        if (!GlobalMemoryStatusEx(ref status)) return (0, 0);
        const long mb = 1024 * 1024;
        return ((long)((status.TotalPhys - status.AvailPhys) / mb), (long)(status.TotalPhys / mb));
    }

    public GpuStats? ReadGpu() => _nvml?.Read();

    public static long UptimeSec => Environment.TickCount64 / 1000;

    // Pahali (tum surecler): yalnizca esik asilmisken ve tam duzende 5 sn'de bir cagrilir.
    public IReadOnlyList<TopProcess>? ReadTop(DateTimeOffset now)
    {
        var samples = new List<ProcessSample>();
        foreach (var p in Process.GetProcesses())
        {
            using (p)
            {
                try
                {
                    if (p.Id == 0 || p.Id == 4) continue; // Idle ve System
                    samples.Add(new ProcessSample(p.Id, p.ProcessName, p.StartTime, p.TotalProcessorTime));
                }
                catch (Exception ex) when (ex is Win32Exception or InvalidOperationException or NotSupportedException)
                {
                    // korumali ya da kapanmis surec
                }
            }
        }
        return _top.Update(samples, now, Environment.ProcessorCount);
    }

    public void ResetTop() => _top.Reset();

    public void Dispose() => _nvml?.Dispose();

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryStatusEx
    {
        public uint Length;
        public uint MemoryLoad;
        public ulong TotalPhys;
        public ulong AvailPhys;
        public ulong TotalPageFile;
        public ulong AvailPageFile;
        public ulong TotalVirtual;
        public ulong AvailVirtual;
        public ulong AvailExtendedVirtual;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GlobalMemoryStatusEx(ref MemoryStatusEx buffer);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool GetSystemTimes(out ulong idle, out ulong kernel, out ulong user);
}

// NVIDIA surucusunun kullanici modu kutuphanesi; kurulu degilse ya da hata verirse GPU bilgisi gosterilmez.
internal sealed class Nvml : IDisposable
{
    private readonly IntPtr _device;

    private Nvml(IntPtr device) => _device = device;

    public static Nvml? TryOpen()
    {
        try
        {
            if (nvmlInit_v2() != 0) return null;
            if (nvmlDeviceGetHandleByIndex_v2(0, out var device) != 0)
            {
                nvmlShutdown();
                return null;
            }
            return new Nvml(device);
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException or BadImageFormatException)
        {
            return null;
        }
    }

    public GpuStats? Read()
    {
        if (nvmlDeviceGetUtilizationRates(_device, out var util) != 0) return null;
        double? temp = nvmlDeviceGetTemperature(_device, 0, out var t) == 0 ? t : null;
        long used = 0, total = 0;
        if (nvmlDeviceGetMemoryInfo(_device, out var mem) == 0)
        {
            used = (long)(mem.Used / (1024 * 1024));
            total = (long)(mem.Total / (1024 * 1024));
        }
        return new GpuStats(util.Gpu, temp, used, total);
    }

    public void Dispose() => nvmlShutdown();

    [StructLayout(LayoutKind.Sequential)]
    private struct Utilization
    {
        public uint Gpu;
        public uint Memory;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Memory
    {
        public ulong Total;
        public ulong Free;
        public ulong Used;
    }

    [DllImport("nvml.dll")] private static extern int nvmlInit_v2();
    [DllImport("nvml.dll")] private static extern int nvmlShutdown();
    [DllImport("nvml.dll")] private static extern int nvmlDeviceGetHandleByIndex_v2(uint index, out IntPtr device);
    [DllImport("nvml.dll")] private static extern int nvmlDeviceGetUtilizationRates(IntPtr device, out Utilization utilization);
    [DllImport("nvml.dll")] private static extern int nvmlDeviceGetTemperature(IntPtr device, int sensor, out uint temp);
    [DllImport("nvml.dll")] private static extern int nvmlDeviceGetMemoryInfo(IntPtr device, out Memory memory);
}
