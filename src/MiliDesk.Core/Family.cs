namespace MiliDesk.Core;

public sealed partial class Preferences { public Family Family { get; set; } = new(); }
public sealed partial class Care
{
    public DateOnly Birthday { get; set; }
    public int Friendships { get; set; }
}
public record Resident(string Name, string Voice, Care Pet);
public sealed partial class Family
{
    public static readonly string[] Names = ["米粒", "雪团", "黑糖", "布丁", "栗子", "云朵", "竹笋", "海盐", "芝麻", "小刺", "青豆", "团栗"];
    public static readonly string[] English = ["Mili", "Snowdrop", "Licorice", "Pudding", "Chestnut", "Cloud", "Bamboo", "Salt", "Sesame", "Quill", "Pea", "Acorn"];
    static readonly Temper[] Traits = [Temper.Clingy, Temper.Timid, Temper.Aloof, Temper.Foodie, Temper.Playful, Temper.Lazy, Temper.Foodie, Temper.Lazy, Temper.Clingy, Temper.Timid, Temper.Aloof, Temper.Playful];
    public static Temper DefaultTemper(int id) => Traits[id];
    public int Active { get; set; }
    public string Key => (Active + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
    public Dictionary<int, Resident> Others { get; set; } = [];
    public HashSet<int> Outside { get; set; } = [];
    public Dictionary<int, int> Bonds { get; set; } = [];
    public bool Adopt(int id, string name, DateOnly day, int rounds)
    {
        if (id < 0 || id >= Names.Length || Active == id || Others.ContainsKey(id) || string.IsNullOrWhiteSpace(name) || name.Trim().Length > 12) return false;
        return Register(id, id, name, day, rounds);
    }
    bool Register(int id, int species, string name, DateOnly day, int rounds)
    {
        Species[id] = species;
        Others[id] = new(name.Trim(), species == 1 ? "治愈" : "活泼", new() { Birthday = day, Temper = Traits[species], Home = new() { PaidRounds = rounds } }); return true;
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

    // Existing IDs stay unchanged so the per-user encrypted memory keys and artwork paths remain valid.
    public Dictionary<int, int> Species { get; set; } = [];
    public Dictionary<string, int> Affinity { get; set; } = [];
    public List<Encounter> Encounters { get; set; } = [];
    public int Kind(int id) => Species.GetValueOrDefault(id, id);
    public IEnumerable<int> Members() => Others.Keys.Append(Active).Order();
    public bool Has(int id) => id == Active || Others.ContainsKey(id);
    public void Upgrade()
    {
        if (Species == null || Affinity == null || Encounters == null) throw new InvalidDataException("伙伴关系不完整");
        foreach (int id in Members())
        {
            if (id < 0 || id > 1000000 || Kind(id) < 0 || Kind(id) >= Names.Length) throw new InvalidDataException("伙伴身份无效");
            Species.TryAdd(id, id);
        }
        foreach (var (key, value) in Bonds)
        {
            int a = key / 10, b = key % 10;
            if (a >= b || !Has(a) || !Has(b)) throw new InvalidDataException("旧关系不完整");
            Affinity.TryAdd(Pair(a, b), Math.Clamp(value, 0, 100));
        }
    }
    public int? AdoptAnother(int kind, string name, DateOnly day, int rounds)
    {
        if (kind < 0 || kind >= Names.Length || string.IsNullOrWhiteSpace(name) || name.Trim().Length > 12) return null;
        int id = Math.Max(100, Members().Max() + 1);
        if (id > 1000000) return null;
        Register(id, kind, name, day, rounds); return id;
    }
    public static string Pair(int a, int b) => FormattableString.Invariant($"{Math.Min(a, b)}-{Math.Max(a, b)}");
    public int Bond(int id) => Bond(Active, id);
    public int Bond(int a, int b) => Affinity.GetValueOrDefault(Pair(a, b));
    public static string Level(int score, bool en) =>
        (en ? new[] { "Strangers", "Acquaintances", "Playmates", "Good friends", "Inseparable" } : new[] { "陌生", "认识", "玩伴", "好朋友", "形影不离" })[Math.Clamp(score / 20, 0, 4)];
    public (string, string) Meet(int id, bool toy, bool rest)
    {
        var result = Connect(Active, id, toy, rest, DateTimeOffset.UtcNow);
        return (result.FirstPose, result.SecondPose);
    }
    public Encounter Connect(int a, int b, bool toy, bool rest, DateTimeOffset now)
    {
        if (a == b || !Has(a) || !Has(b)) throw new ArgumentException("Invalid pair");
        var key = Pair(a, b);
        var score = Affinity[key] = Math.Min(100, Bond(a, b) + 1);
        var last = Encounters.LastOrDefault(e => Pair(e.A, e.B) == key);
        var kind = rest ? Interaction.Sleep : last?.Kind == Interaction.Dispute ? Interaction.Gift :
            last?.Kind == Interaction.Box ? Interaction.Dispute : toy ? Interaction.Box :
            (score % 6) switch { 1 => Interaction.Wave, 2 => Interaction.Find, 3 => Interaction.Chase, 4 => Interaction.Share, 5 => Interaction.Groom, _ => Interaction.Sleep };
        (string left, string right) = kind switch
        {
            Interaction.Wave => ("wave", "bow"),
            Interaction.Find => ("peek", "curious"),
            Interaction.Chase => ("chase", "pounce"),
            Interaction.Share => ("share", "nibble"),
            Interaction.Box => ("reel", "spar"),
            Interaction.Groom => ("lick", "groom"),
            Interaction.Sleep => ("doze", "curl"),
            Interaction.Dispute => ("pout", "backlook"),
            _ => ("gift", "nuzzle")
        };
        var e = new Encounter(Guid.NewGuid(), now.ToUniversalTime(), a, b, kind, left, right, kind == Interaction.Box ? a : null);
        Encounters.Add(e);
        if (Encounters.Count > 120) Encounters.RemoveRange(0, Encounters.Count - 120);
        return e;
    }
}

public enum Interaction { Wave, Find, Chase, Share, Box, Groom, Sleep, Dispute, Gift }
public record Encounter(Guid Id, DateTimeOffset Utc, int A, int B, Interaction Kind, string FirstPose, string SecondPose, int? ToyOwner)
{
    public string Label(bool en) => en ? Kind.ToString() : new[] { "打招呼", "找伙伴", "追逐", "分享", "争玩具", "梳毛", "靠睡", "闹别扭", "送礼和好" }[(int)Kind];
}

public sealed class Gathering
{
    double free;
    int offset;
    public int? Owner { get; private set; }
    public (int, int)? Participants { get; private set; }
    public void Stop() { free = 0; Participants = null; Owner = null; }
    public (int, int)? Choose(int[] ids, double now)
    {
        if (now < free || ids.Length < 2) return null;
        Participants = null; Owner = null;
        int start = offset % ids.Length;
        return (ids[start], ids[(start + 1) % ids.Length]);
    }
    public Encounter? Begin(Family f, int[] ids, double now, DateTimeOffset utc, bool toy, bool rest)
    {
        if (Choose(ids, now) is not (int a, int b) || !f.Has(a) || !f.Has(b) || a == b) return null;
        var result = f.Connect(a, b, toy, rest, utc);
        offset++; Participants = (a, b); Owner = result.ToyOwner; free = now + 32;
        return result;
    }
}
