namespace MiliDesk.Core;

public enum Temper { Clingy, Aloof, Foodie, Timid, Playful, Lazy }

public sealed partial class Care
{
    public Temper Temper { get; set; }
    public Habits Habits { get; set; } = new();
    public int Approach => Temper switch
    {
        Temper.Aloof => 6,
        Temper.Clingy => 95,
        Temper.Timid => 18,
        Temper.Lazy => 10,
        _ => (int)Curiosity
    };
    public string Pastime(int roll, bool ledge, int hour)
    {
        if (Hungry || Energy < 22) return Choose(roll, ledge);
        if (Habits.Preferred(hour, true) && roll < 50) return "read";
        if (Habits.Preferred(hour, false) && roll < 55) return "stalk";
        if (roll < 42) return Temper switch
        {
            Temper.Playful => roll % 2 == 0 ? "hunt" : "stalk",
            Temper.Timid => "listen",
            Temper.Foodie => "beg",
            Temper.Clingy => "bunting",
            Temper.Aloof => "backlook",
            _ => "pillow"
        };
        if (roll < 60) return (roll % 3) switch { 0 => "hunt", 1 => "stalk", _ => "pillow" };
        return Choose(roll, ledge);
    }
}

// Only coarse hour buckets and relative horizontal position are retained.
public sealed class Habits
{
    public bool Enabled { get; set; } = true;
    public int[] Play { get; set; } = new int[24];
    public int[] Focus { get; set; } = new int[24];
    public int[] Toys { get; set; } = new int[6];
    public int Pats { get; set; }
    public int Drops { get; set; }
    public double Spot { get; set; }
    public void Place(double ratio)
    {
        if (!Enabled) return;
        Drops = Math.Min(Drops + 1, 5);
        Spot += (Math.Clamp(ratio, 0, 1) - Spot) / Drops;
    }
    public void Learn(DateTimeOffset local, bool focus)
    {
        if (!Enabled) return;
        var times = focus ? Focus : Play;
        if (times[local.Hour] < 20) times[local.Hour]++;
    }
    public bool Preferred(int hour, bool focus) => Enabled && hour is >= 0 and < 24 && (focus ? Focus : Play)[hour] >= 3;
}
public static class Scenes
{
    public static readonly Dictionary<string, string[]> Steps = new()
    {
        ["stalk"] = ["stalk", "crouch", "wiggle", "leap", "whiff", "shake", "groom"],
        ["pillow"] = ["pillow", "knead", "curl", "doze", "fishdream"],
        ["hunt"] = ["hunt", "tailspin", "dizzy", "sit"],
        ["ambush"] = ["listen", "crouch", "wiggle", "pounce", "proud"],
        ["miss"] = ["stumble", "backlook", "fluff"],
        ["beg"] = ["sniff", "beg", "nibble"],
        ["bedtime"] = ["pillow", "curl", "doze"]
    };
}
