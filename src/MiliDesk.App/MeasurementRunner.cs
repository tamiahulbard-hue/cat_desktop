using MiliDesk.Core;
using System.Diagnostics;
using System.Runtime.InteropServices;
namespace MiliDesk.App;

internal sealed partial class Session
{
    [DllImport("user32.dll")] static extern int GetGuiResources(nint handle, int flag);
    Measurement? measurement;
    string csv = "";
    int nextSample, cycles;
    internal bool Benchmark => measurement != null;
    void BeginMeasurement(Measurement options)
    {
        measurement = options;
        Data.Pass = true; Data.Volume = 0;
        for (int i = 1; i < options.Pets; i++) Data.Change(i, i == 1 ? 1 : 6);
        csv = Path.Combine(AppContext.BaseDirectory, $"measure-{options.Pets}-{Environment.ProcessId}.csv");
        File.WriteAllText(csv, "seconds,pets,visible,cpuSeconds,logicalCpus,workingMiB,handles,gdi,user,cycles\n");
    }
    bool SampleMeasurement(double now)
    {
        if (measurement == null) return false;
        if (now >= nextSample || now >= measurement.Seconds)
        {
            using var process = Process.GetCurrentProcess();
            int visible = actors.Count(a => a.Visible && MiliDesk.Windows.Native.IsWindowVisible(a.Handle) && !probe.Locked);
            File.AppendAllText(csv, FormattableString.Invariant($"{now:F4},{actors.Count},{visible},{process.TotalProcessorTime.TotalSeconds:F5},{Environment.ProcessorCount},{process.WorkingSet64 / 1048576d:F3},{process.HandleCount},{GetGuiResources(process.Handle, 0)},{GetGuiResources(process.Handle, 1)},{cycles}\n"));
            nextSample = ((int)now / 10 + 1) * 10;
        }
        if (now >= measurement.Seconds) { ExitThread(); return true; }
        if (cycles < measurement.Cycles && now >= (cycles + 1) * .5)
        {
            foreach (var a in actors) a.Freeze();
            Data.Change(0, ++cycles % Care.Names.Length);
            Rebuild();
        }
        return false;
    }
}
