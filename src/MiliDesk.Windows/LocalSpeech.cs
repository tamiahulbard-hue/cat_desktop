using System.Runtime.InteropServices;
using System.Speech.Recognition;
using System.Speech.AudioFormat;
using System.Speech.Synthesis;
namespace MiliDesk.Windows;

// One fixed in-memory PCM buffer. Windows never receives a file name.
public sealed class LocalSpeech : IDisposable
{
    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    struct Format
    {
        public ushort Tag, Channels;
        public uint Frequency, BytesPerSecond;
        public ushort Block, Bits, Extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Header
    {
        public nint Data;
        public uint Length, Recorded;
        public nint User;
        public uint Flags, Loops;
        public nint Next, Reserved;
    }
    [DllImport("winmm.dll")] static extern int waveInOpen(out nint input, uint device, ref Format format, nint callback, nint instance, int flags);
    [DllImport("winmm.dll")] static extern int waveInPrepareHeader(nint input, nint header, int size);
    [DllImport("winmm.dll")] static extern int waveInUnprepareHeader(nint input, nint header, int size);
    [DllImport("winmm.dll")] static extern int waveInAddBuffer(nint input, nint header, int size);
    [DllImport("winmm.dll")] static extern int waveInStart(nint input);
    [DllImport("winmm.dll")] static extern int waveInReset(nint input);
    [DllImport("winmm.dll")] static extern int waveInClose(nint input);
    const int Limit = 16000 * 2 * 20;
    static readonly int Size = Marshal.SizeOf<Header>();
    nint handle, descriptor, pcm;
    bool prepared;
    SpeechSynthesizer? speaker;
    public bool Recording => handle != 0;
    public void Speak(string text)
    {
        Silence(); speaker = new(); speaker.SetOutputToDefaultAudioDevice(); speaker.SpeakAsync(text);
    }
    public void Silence()
    {
        var s = speaker; speaker = null;
        try { s?.SpeakAsyncCancelAll(); } finally { s?.Dispose(); }
    }
    public void Start()
    {
        Silence();
        if (Recording) throw new InvalidOperationException();
        var format = new Format { Tag = 1, Channels = 1, Frequency = 16000, BytesPerSecond = 32000, Block = 2, Bits = 16 };
        if (waveInOpen(out var input, uint.MaxValue, ref format, 0, 0, 0) != 0) throw new IOException();
        handle = input;
        try
        {
            pcm = Marshal.AllocHGlobal(Limit);
            descriptor = Marshal.AllocHGlobal(Size);
            Marshal.StructureToPtr(new Header { Data = pcm, Length = Limit }, descriptor, false);
            if (waveInPrepareHeader(handle, descriptor, Size) != 0) throw new IOException();
            prepared = true;
            if (waveInAddBuffer(handle, descriptor, Size) != 0 || waveInStart(handle) != 0) throw new IOException();
        }
        catch { Stop(false); throw; }
    }
    public byte[] Stop(bool keep)
    {
        if (handle == 0) return [];
        int reset = waveInReset(handle);
        try
        {
            if (!keep || !prepared || reset != 0) return [];
            int n = (int)Math.Min(Marshal.PtrToStructure<Header>(descriptor).Recorded, Limit);
            var bytes = new byte[n]; Marshal.Copy(pcm, bytes, 0, n); return bytes;
        }
        finally
        {
            bool released = !prepared || waveInUnprepareHeader(handle, descriptor, Size) == 0;
            waveInClose(handle); handle = 0; prepared = false;
            if (released) { Marshal.FreeHGlobal(descriptor); Marshal.FreeHGlobal(pcm); }
            descriptor = pcm = 0;
        }
    }
    public static string Recognize(byte[] bytes, bool english)
    {
        try
        {
            if (bytes.Length < 3200) return "";
            var lang = english ? "en" : "zh";
            var info = SpeechRecognitionEngine.InstalledRecognizers().FirstOrDefault(i => i.Culture.TwoLetterISOLanguageName == lang) ?? throw new InvalidOperationException();
            using var engine = new SpeechRecognitionEngine(info);
            using var stream = new MemoryStream(bytes, false);
            engine.LoadGrammar(new DictationGrammar());
            engine.SetInputToAudioStream(stream, new SpeechAudioFormatInfo(16000, AudioBitsPerSample.Sixteen, AudioChannel.Mono));
            return engine.Recognize()?.Text ?? "";
        }
        finally { Array.Clear(bytes); }
    }
    public void Dispose() { Stop(false); Silence(); }
}
