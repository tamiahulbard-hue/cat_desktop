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
        u = Math.Floor(u); if (mirror) u = 95 - u;
        var h = Heads[index];
        var x = (u - h[0]) / h[2]; var y = (v - h[1]) / h[3];
        if (x >= 0 && x <= 1 && y <= 1)
        {
            if (y < .2 && (x < .29 || x > .71)) return "ear";
            if (y < .54) return "head";
            if (y > .79 && x >= .27 && x <= .73) return "chin";
            return "cheek";
        }
        if (Paws.Length > index && Paws[index].Any(pt => Math.Abs(u - pt[0]) <= 7 && Math.Abs(v - pt[1]) <= 6)) return "paw";
        if (u < 22) return "tail";
        if (v >= 76) return "paw";
        return v < 61 ? "back" : "belly";
    }
    public bool Hit(int index, double u, double v, bool mirror)
    {
        if (mirror) u = 95 - Math.Floor(u);
        var h = Heads[index];
        return u >= h[0] && v >= h[1] && u < h[0] + h[2] && v < h[1] + h[3];
    }
}
