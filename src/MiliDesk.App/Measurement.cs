using MiliDesk.Core;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows.Threading;
namespace MiliDesk.App;

public sealed partial class Pet
{
    [DllImport("user32.dll")] static extern int GetGuiResources(nint process, int type);
    int[]? benchGuests;
    void BeginMeasurement(Measurement options)
    {
        var f = prefs.Family;
        benchGuests = Enumerable.Range(1, options.Pets - 1).ToArray();
        for (int id = 1; id < options.Pets; id++)
        {
            f.Adopt(id, Family.Names[id], DateOnly.FromDateTime(DateTime.Today), 0);
            f.Invite(id);
        }
        RebuildBuddies();
        SetPass(true);
        prefs.Quiet = prefs.Mute = true; prefs.AwakeUntil = DateTimeOffset.MaxValue;
        var path = Path.Combine(AppContext.BaseDirectory, $"measure-{options.Pets}-{Environment.ProcessId}.csv");
        File.WriteAllText(path, "seconds,pets,visible,cpuSeconds,logicalCpus,workingMiB,handles,gdi,user,cycles\n");
        var watch = Stopwatch.StartNew(); int cycles = 0;
        var ticker = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        var next = 0;
        ticker.Tick += (_, _) =>
        {
            var elapsed = watch.Elapsed.TotalSeconds;
            if (cycles < options.Cycles && !desktop.Locked && !desktop.Full)
            {
                Spawn((ToyKind)(cycles % 6)); RemoveProp();
                var book = ImportArt(buddies.FirstOrDefault()?.Look);
                _ = book.Get("idle")[0].Image();
                _ = Sprite("room" + (1 + cycles % 5) + "day");
                cycles++;
            }
            if (elapsed < next && elapsed < options.Seconds) return;
            next += 10;
            using var process = Process.GetCurrentProcess();
            int visible = (IsVisible ? 1 : 0) + buddies.Count(b => b.Window.IsVisible);
            string line = FormattableString.Invariant($"{elapsed:F3},{buddies.Count + 1},{visible},{process.TotalProcessorTime.TotalSeconds:F5},{Environment.ProcessorCount},{process.WorkingSet64 / 1048576d:F2},{process.HandleCount},{GetGuiResources(process.Handle, 0)},{GetGuiResources(process.Handle, 1)},{cycles}\n");
            try { File.AppendAllText(path, line); }
            catch (IOException) { ticker.Stop(); Exit(); return; }
            if (elapsed >= options.Seconds) { ticker.Stop(); Exit(); }
        };
        Closed += (_, _) => ticker.Stop(); ticker.Start();
    }
}
