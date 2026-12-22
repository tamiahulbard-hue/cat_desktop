namespace MiliDesk.Core;

public sealed partial class Preferences { public Family Family { get; set; } = new(); }
public sealed partial class Care
{
    public DateOnly Birthday { get; set; }
    public int Friendships { get; set; }
}
public record Resident(string Name, string Voice, Care Pet);
public class Family
{
    public static readonly string[] Names = ["米粒", "雪团", "黑糖", "布丁", "栗子", "云朵"];
    public static readonly string[] English = ["Mili", "Snowdrop", "Licorice", "Pudding", "Chestnut", "Cloud"];
    static readonly Temper[] Traits = [Temper.Clingy, Temper.Timid, Temper.Aloof, Temper.Foodie, Temper.Playful, Temper.Lazy];
    public static Temper DefaultTemper(int id) => Traits[id];
    public int Active { get; set; }
    public string Key => (Active + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
    public Dictionary<int, Resident> Others { get; set; } = [];
    public HashSet<int> Outside { get; set; } = [];
    public Dictionary<int, int> Bonds { get; set; } = [];
    public bool Adopt(int id, string name, DateOnly day, int rounds)
    {
        if (id is < 0 or >= 6 || Active == id || Others.ContainsKey(id) || string.IsNullOrWhiteSpace(name) || name.Trim().Length > 12) return false;
        Others[id] = new(name.Trim(), id == 1 ? "治愈" : "活泼", new() { Birthday = day, Temper = Traits[id], Home = new() { PaidRounds = rounds } }); return true;
    }
    public bool Invite(int id)
    {
        if (!Others.ContainsKey(id)) return false;
        if (Outside.Remove(id)) return true;
        return Outside.Count < 2 && Outside.Add(id);
    }
    public Care Switch(int id, Care old, Preferences p, int rounds)
    {
        if (!Others.Remove(id, out var next)) return old;
        Others[Active] = new(p.Name, p.Character, old);
        if (Outside.Remove(id)) Outside.Add(Active);
        Active = id; p.Name = next.Name; p.Character = next.Voice;
        next.Pet.Home.PaidRounds = Math.Max(next.Pet.Home.PaidRounds, rounds);
        return next.Pet;
    }
    int Pair(int id) => Math.Min(id, Active) * 10 + Math.Max(id, Active);
    public int Bond(int id) => Bonds.GetValueOrDefault(Pair(id));
    public (string, string) Meet(int id, bool toy, bool rest)
    {
        int score = Bonds[Pair(id)] = Math.Min(100, Bond(id) + 1);
        if (rest) return ("doze", "curl");
        if (toy) return ("reel", "spar");
        return (score % 5) switch { 1 => ("wave", "bow"), 2 => ("chase", "pounce"), 3 => ("share", "nibble"), 4 => ("pout", "comfort"), _ => ("bunting", "nuzzle") };
    }
}
