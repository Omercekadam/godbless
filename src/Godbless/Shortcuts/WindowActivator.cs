using System.Runtime.InteropServices;
using System.Text;

namespace Godbless.Shortcuts;

// Faz 5: kisayolun uygulamasi zaten aciksa yeniden baslatmak yerine penceresini one getirir.
// Pencere eslesmesi: pencerenin/surecin AUMID'i ya da surecin exe yolu. Gorunmeyen (tepsideki) pencere aranmaz;
// o durumda uygulama yeniden baslatilir, tek ornekli uygulamalar kendini zaten one getirir.
internal static class WindowActivator
{
    public static IntPtr Find(string? appId, string? exePath)
    {
        if (appId is null && exePath is null) return IntPtr.Zero;
        var found = IntPtr.Zero;
        var pids = new Dictionary<uint, (string? Aumid, string? Path)>();
        EnumWindows((h, _) =>
        {
            if (!IsCandidate(h)) return true;
            GetWindowThreadProcessId(h, out var pid);
            if (pid == 0 || pid == Environment.ProcessId) return true;
            if (appId is not null && string.Equals(WindowAumid(h), appId, StringComparison.OrdinalIgnoreCase))
            {
                found = h;
                return false;
            }
            if (!pids.TryGetValue(pid, out var info)) pids[pid] = info = ProcessInfo(pid);
            if ((appId is not null && string.Equals(info.Aumid, appId, StringComparison.OrdinalIgnoreCase))
                || (exePath is not null && string.Equals(info.Path, exePath, StringComparison.OrdinalIgnoreCase)))
            {
                found = h;
                return false;
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    // Windows on plan kilidi: son girdiyi alan surec olmak icin sifir hareketli sahte fare girdisi (ShellForm ile ayni yol).
    public static bool Activate(IntPtr hwnd)
    {
        if (IsIconic(hwnd)) ShowWindow(hwnd, 9 /* SW_RESTORE */);
        INPUT[] dummy = [new INPUT { Type = 0 }];
        SendInput(1, dummy, Marshal.SizeOf<INPUT>());
        return SetForegroundWindow(hwnd) || GetForegroundWindow() == hwnd;
    }

    // .lnk kisayolunun hedef exe'si; cozulemezse null.
    public static string? ResolveLink(string lnk)
    {
        try
        {
            var link = (IShellLinkW)new ShellLink();
            try
            {
                ((IPersistFile)link).Load(lnk, 0);
                var sb = new StringBuilder(1024);
                link.GetPath(sb, sb.Capacity, IntPtr.Zero, 0);
                var path = sb.ToString();
                return path.EndsWith(".exe", StringComparison.OrdinalIgnoreCase) && Path.IsPathFullyQualified(path) ? path : null;
            }
            finally
            {
                Marshal.ReleaseComObject(link);
            }
        }
        catch (Exception ex) when (ex is COMException or InvalidCastException or ArgumentException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static bool IsCandidate(IntPtr h)
    {
        if (!IsWindowVisible(h)) return false;
        if (GetWindow(h, 4 /* GW_OWNER */) != IntPtr.Zero) return false;
        if ((GetWindowLong(h, -20 /* GWL_EXSTYLE */) & 0x80 /* WS_EX_TOOLWINDOW */) != 0) return false;
        if (GetWindowTextLength(h) == 0) return false;
        return DwmGetWindowAttribute(h, 14 /* DWMWA_CLOAKED */, out int cloaked, sizeof(int)) != 0 || cloaked == 0;
    }

    private static (string? Aumid, string? Path) ProcessInfo(uint pid)
    {
        var handle = OpenProcess(0x1000 /* PROCESS_QUERY_LIMITED_INFORMATION */, false, pid);
        if (handle == IntPtr.Zero) return (null, null);
        try
        {
            string? aumid = null, path = null;
            uint len = 512;
            var sb = new StringBuilder((int)len);
            if (GetApplicationUserModelId(handle, ref len, sb) == 0) aumid = sb.ToString();
            len = 1024;
            sb = new StringBuilder((int)len);
            if (QueryFullProcessImageName(handle, 0, sb, ref len)) path = sb.ToString();
            return (aumid, path);
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    private static string? WindowAumid(IntPtr hwnd)
    {
        var iid = typeof(IPropertyStore).GUID;
        if (SHGetPropertyStoreForWindow(hwnd, ref iid, out var store) != 0 || store is null) return null;
        try
        {
            var key = new PropertyKey(new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), 5); // PKEY_AppUserModel_ID
            if (store.GetValue(ref key, out var pv) != 0) return null;
            try
            {
                return pv.Vt == 31 /* VT_LPWSTR */ ? Marshal.PtrToStringUni(pv.Pointer) : null;
            }
            finally
            {
                PropVariantClear(ref pv);
            }
        }
        finally
        {
            Marshal.ReleaseComObject(store);
        }
    }

    private delegate bool EnumWindowsProc(IntPtr hwnd, IntPtr lParam);

    [StructLayout(LayoutKind.Sequential)]
    private struct PropertyKey(Guid fmtid, uint pid)
    {
        public Guid Fmtid = fmtid;
        public uint Pid = pid;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropVariant
    {
        public ushort Vt;
        public ushort R1, R2, R3;
        public IntPtr Pointer;
        public IntPtr Extra;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT
    {
        public int Dx;
        public int Dy;
        public uint MouseData;
        public uint Flags;
        public uint Time;
        public IntPtr ExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint Type;
        public MOUSEINPUT Mouse;
    }

    [ComImport, Guid("886D8EEB-8CF2-4446-8D02-CDBA1DBDCF99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPropertyStore
    {
        [PreserveSig] int GetCount(out uint count);
        [PreserveSig] int GetAt(uint index, out PropertyKey key);
        [PreserveSig] int GetValue(ref PropertyKey key, out PropVariant value);
        [PreserveSig] int SetValue(ref PropertyKey key, ref PropVariant value);
        [PreserveSig] int Commit();
    }

    [ComImport, Guid("00021401-0000-0000-C000-000000000046")]
    private class ShellLink;

    [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IShellLinkW
    {
        void GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int max, IntPtr findData, uint flags);
        // Kalan yontemler kullanilmiyor; vtable sirasi icin GetPath ilk yontem olmak zorunda.
    }

    [ComImport, Guid("0000010b-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IPersistFile
    {
        void GetClassID(out Guid clsid);
        [PreserveSig] int IsDirty();
        void Load([MarshalAs(UnmanagedType.LPWStr)] string fileName, uint mode);
    }

    [DllImport("user32.dll")] private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr lParam);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern IntPtr GetWindow(IntPtr hwnd, uint cmd);
    [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hwnd, int index);
    [DllImport("user32.dll")] private static extern int GetWindowTextLength(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr hwnd, out uint pid);
    [DllImport("user32.dll")] private static extern bool ShowWindow(IntPtr hwnd, int cmd);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hwnd);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] private static extern uint SendInput(uint count, INPUT[] inputs, int size);
    [DllImport("dwmapi.dll")] private static extern int DwmGetWindowAttribute(IntPtr hwnd, int attr, out int value, int size);
    [DllImport("shell32.dll")] private static extern int SHGetPropertyStoreForWindow(IntPtr hwnd, ref Guid iid, [MarshalAs(UnmanagedType.Interface)] out IPropertyStore? store);
    [DllImport("ole32.dll")] private static extern int PropVariantClear(ref PropVariant pv);
    [DllImport("kernel32.dll")] private static extern IntPtr OpenProcess(uint access, bool inherit, uint pid);
    [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr handle);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern int GetApplicationUserModelId(IntPtr process, ref uint length, StringBuilder id);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern bool QueryFullProcessImageName(IntPtr process, uint flags, StringBuilder name, ref uint size);
}
