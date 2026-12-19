using System.Text.Json;
namespace MiliDesk.Core;

public record ActionSet(string Id, string[] Frames, int[] DurationMs, bool Loop, int[] Feet, int[][] Heads, int[][][] Paws, string Next)
{
    public static Dictionary<string, ActionSet> Load(string path) =>
        JsonSerializer.Deserialize<ActionSet[]>(File.ReadAllText(path), JsonSerializerOptions.Web)!.ToDictionary(a => a.Id);

    public int Frame(double ms)
    {
        if (Loop) ms %= DurationMs.Sum();
        for (int i = 0; i < Frames.Length; i++) if ((ms -= DurationMs[i]) < 0) return i;
        return Frames.Length - 1;
    }
    public string Region(int index, double u, double v, bool mirror)
    {
        if (Hit(index, u, v, mirror)) return "head";
        return (mirror ? 95 - u : u) < 22 ? "tail" : "belly";
    }
    public bool Hit(int index, double u, double v, bool mirror)
    {
        if (mirror) u = 95 - Math.Floor(u);
        var h = Heads[index];
        return u >= h[0] && v >= h[1] && u < h[0] + h[2] && v < h[1] + h[3];
    }
}
