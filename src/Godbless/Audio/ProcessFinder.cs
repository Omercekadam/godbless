using System.Runtime.InteropServices;
using Godbless.Core.Media;

namespace Godbless.Audio;

// Medya oturumunun AUMID'inden dinlenecek kok surecin kimligini bulur (MediaProcess kurallariyla).
// Kimlik yalnizca cekirdekte kalir; arayuzden surec kimligi alinmaz.
internal static class ProcessFinder
{
    private const uint SnapProcess = 0x2;
    private const uint QueryLimitedInformation = 0x1000;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct ProcessEntry
    {
        public uint Size;
        public uint Usage;
        public uint ProcessId;
        public IntPtr DefaultHeapId;
        public uint ModuleId;
        public uint Threads;
        public uint ParentProcessId;
        public int PriorityBase;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string ExeFile;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr CreateToolhelp32Snapshot(uint flags, uint processId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool Process32FirstW(IntPtr snapshot, ref ProcessEntry entry);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern bool Process32NextW(IntPtr snapshot, ref ProcessEntry entry);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern IntPtr OpenProcess(uint access, bool inherit, uint processId);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetPackageFamilyName(IntPtr process, ref uint length, char[]? name);

    public static int? Find(string aumid)
    {
        var (exe, family) = MediaProcess.Parse(aumid);
        if (exe is null && family is null) return null;
        var all = Snapshot();
        var matches = new List<(int Pid, int ParentPid)>();
        foreach (var p in all)
        {
            var hit = exe is not null
                ? string.Equals(p.ExeFile, exe + ".exe", StringComparison.OrdinalIgnoreCase)
                : string.Equals(FamilyOf(p.Pid), family, StringComparison.OrdinalIgnoreCase);
            if (hit) matches.Add((p.Pid, p.ParentPid));
        }
        return MediaProcess.PickRoot(matches);
    }

    private static List<(int Pid, int ParentPid, string ExeFile)> Snapshot()
    {
        var list = new List<(int, int, string)>();
        var snap = CreateToolhelp32Snapshot(SnapProcess, 0);
        if (snap == IntPtr.Zero || snap == new IntPtr(-1)) return list;
        try
        {
            var e = new ProcessEntry { Size = (uint)Marshal.SizeOf<ProcessEntry>() };
            if (!Process32FirstW(snap, ref e)) return list;
            do list.Add(((int)e.ProcessId, (int)e.ParentProcessId, e.ExeFile));
            while (Process32NextW(snap, ref e));
        }
        finally
        {
            CloseHandle(snap);
        }
        return list;
    }

    private static string? FamilyOf(int pid)
    {
        var h = OpenProcess(QueryLimitedInformation, false, (uint)pid);
        if (h == IntPtr.Zero) return null;
        try
        {
            uint len = 0;
            if (GetPackageFamilyName(h, ref len, null) != 122 || len == 0 || len > 512) return null; // 122: tampon kucuk
            var buf = new char[len];
            return GetPackageFamilyName(h, ref len, buf) == 0 ? new string(buf, 0, (int)len - 1) : null;
        }
        finally
        {
            CloseHandle(h);
        }
    }
}
