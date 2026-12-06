using System.Runtime.InteropServices;

namespace Godbless.Audio;

// Surec loopback'i (Windows 10 2004+): yalnizca hedef surecin (ve alt sureclerinin) sesi yakalanir.
// Yontem sirasi vtable sirasidir: degistirilmemeli. Cagrilmayan yontemler yalnizca yer tutucudur.

[ComImport, Guid("72A22D78-CDE4-431D-B8CC-843A71199B6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IActivateAudioInterfaceAsyncOperation
{
    void GetActivateResult(out int activateResult, [MarshalAs(UnmanagedType.IUnknown)] out object activatedInterface);
}

[ComImport, Guid("41D949AB-9862-444A-80F6-C261334DA5EB"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IActivateAudioInterfaceCompletionHandler
{
    void ActivateCompleted(IActivateAudioInterfaceAsyncOperation operation);
}

// Isaretci arabirim: tamamlanma cagrisi baska is parcaciginda gelir.
[ComImport, Guid("94EA2B94-E9CC-49E0-C0FF-EE64CA8F5B90"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAgileObject;

[ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioClient
{
    void Initialize(int shareMode, uint streamFlags, long bufferDuration, long periodicity, IntPtr format, IntPtr sessionGuid);
    void GetBufferSize(out uint frames);
    void GetStreamLatency(out long latency);
    void GetCurrentPadding(out uint padding);
    [PreserveSig] int IsFormatSupported(int shareMode, IntPtr format, out IntPtr closest);
    void GetMixFormat(out IntPtr format);
    void GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
    void Start();
    void Stop();
    void Reset();
    void SetEventHandle(IntPtr handle);
    void GetService(ref Guid iid, [MarshalAs(UnmanagedType.IUnknown)] out object service);
}

[ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
internal interface IAudioCaptureClient
{
    [PreserveSig] int GetBuffer(out IntPtr data, out uint frames, out uint flags, out ulong devicePosition, out ulong qpcPosition);
    [PreserveSig] int ReleaseBuffer(uint frames);
    [PreserveSig] int GetNextPacketSize(out uint frames);
}

internal static class LoopbackInterop
{
    public const string VirtualDevice = "VAD\\Process_Loopback";
    public const int SampleRate = 48_000;
    public const int Channels = 2;
    public const uint BufferSilent = 0x2;

    private const int ActivationTypeProcessLoopback = 1;
    private const int IncludeTargetProcessTree = 0;
    private const ushort VtBlob = 65;
    private const uint StreamLoopback = 0x00020000;
    private const uint StreamEventCallback = 0x00040000;
    private const uint StreamAutoConvertPcm = 0x80000000;
    private const uint StreamSrcDefaultQuality = 0x08000000;
    private const long BufferDuration = 200_000; // 20 ms (100 ns birimi)

    private static readonly Guid AudioClientIid = typeof(IAudioClient).GUID;
    private static readonly Guid CaptureClientIid = typeof(IAudioCaptureClient).GUID;

    [StructLayout(LayoutKind.Sequential)]
    private struct ActivationParams
    {
        public int ActivationType;
        public uint TargetProcessId;
        public int ProcessLoopbackMode;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PropVariantBlob
    {
        public ushort Vt;
        public ushort Reserved1;
        public ushort Reserved2;
        public ushort Reserved3;
        public uint Size;
        public IntPtr Data;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct WaveFormatEx
    {
        public ushort FormatTag;
        public ushort Channels;
        public uint SamplesPerSec;
        public uint AvgBytesPerSec;
        public ushort BlockAlign;
        public ushort BitsPerSample;
        public ushort Size;
    }

    [DllImport("Mmdevapi.dll", ExactSpelling = true, PreserveSig = false)]
    private static extern void ActivateAudioInterfaceAsync(
        [MarshalAs(UnmanagedType.LPWStr)] string deviceInterfacePath,
        ref Guid riid,
        IntPtr activationParams,
        IActivateAudioInterfaceCompletionHandler completionHandler,
        out IActivateAudioInterfaceAsyncOperation operation);

    private sealed class Completion : IActivateAudioInterfaceCompletionHandler, IAgileObject
    {
        public readonly ManualResetEventSlim Done = new();

        public void ActivateCompleted(IActivateAudioInterfaceAsyncOperation operation) => Done.Set();
    }

    // Hedef surec agacinin sesini 48 kHz / 2 kanal / float32 olarak veren, olay tutamacli istemci kurar.
    // Basarisizlikta COMException ya da TimeoutException atar.
    public static (IAudioClient Client, IAudioCaptureClient Capture) Open(int processId, IntPtr eventHandle)
    {
        var paramsPtr = Marshal.AllocHGlobal(Marshal.SizeOf<ActivationParams>());
        var variantPtr = Marshal.AllocHGlobal(Marshal.SizeOf<PropVariantBlob>());
        var formatPtr = Marshal.AllocHGlobal(Marshal.SizeOf<WaveFormatEx>());
        IAudioClient? client = null;
        var timedOut = false;
        try
        {
            Marshal.StructureToPtr(new ActivationParams
            {
                ActivationType = ActivationTypeProcessLoopback,
                TargetProcessId = (uint)processId,
                ProcessLoopbackMode = IncludeTargetProcessTree,
            }, paramsPtr, false);
            Marshal.StructureToPtr(new PropVariantBlob { Vt = VtBlob, Size = (uint)Marshal.SizeOf<ActivationParams>(), Data = paramsPtr }, variantPtr, false);

            var completion = new Completion();
            var iid = AudioClientIid;
            ActivateAudioInterfaceAsync(VirtualDevice, ref iid, variantPtr, completion, out var operation);
            try
            {
                if (!completion.Done.Wait(TimeSpan.FromSeconds(5)))
                {
                    timedOut = true; // islem parametreleri hala okuyabilir: bellek birakilmaz
                    throw new TimeoutException("Ses etkinlestirme zaman asimi");
                }
                operation.GetActivateResult(out var hr, out var activated);
                Marshal.ThrowExceptionForHR(hr);
                client = (IAudioClient)activated;
            }
            finally
            {
                Marshal.ReleaseComObject(operation);
            }

            Marshal.StructureToPtr(new WaveFormatEx
            {
                FormatTag = 3, // WAVE_FORMAT_IEEE_FLOAT
                Channels = Channels,
                SamplesPerSec = SampleRate,
                AvgBytesPerSec = SampleRate * Channels * 4,
                BlockAlign = Channels * 4,
                BitsPerSample = 32,
                Size = 0,
            }, formatPtr, false);
            client.Initialize(0, StreamLoopback | StreamEventCallback | StreamAutoConvertPcm | StreamSrcDefaultQuality,
                BufferDuration, 0, formatPtr, IntPtr.Zero);
            client.SetEventHandle(eventHandle);
            var cid = CaptureClientIid;
            client.GetService(ref cid, out var service);
            return (client, (IAudioCaptureClient)service);
        }
        catch
        {
            if (client is not null) Marshal.ReleaseComObject(client);
            throw;
        }
        finally
        {
            if (!timedOut)
            {
                Marshal.FreeHGlobal(paramsPtr);
                Marshal.FreeHGlobal(variantPtr);
            }
            Marshal.FreeHGlobal(formatPtr);
        }
    }
}
