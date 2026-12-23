namespace MiliDesk.Core;

public sealed partial class Care
{
    public Dictionary<Guid, int> Friends { get; set; } = [];
    public int? LegacyId { get; set; }
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "米粒";
    public int Kind { get; set; }
    public double Food { get; set; } = 70;
    public double Mood { get; set; } = 75;
    [System.Text.Json.Serialization.JsonIgnore] public Feeding Feeding { get; } = new();
    public bool Hungry => Food < 25;
    public double? X { get; set; }
    public double Y { get; set; }
    public void Stroke() { Mood = Math.Min(100, Mood + 1); Bond = Math.Min(100, Bond + 1); Habits.Pats = Math.Min(100, Habits.Pats + 1); }
    public bool Feed()
    {
        if (Food >= 90) return false;
        Food = Math.Min(100, Food + 22); Mood = Math.Min(100, Mood + 3); return true;
    }
    public static readonly string[] Names = ["米粒", "雪团", "黑糖", "布丁", "栗子", "云朵", "竹笋", "海盐", "芝麻", "小刺", "青豆", "团栗"];
    public static Care Create(int kind) => new() { Kind = kind, Name = Names[kind], Temper = (Temper)(kind % 6) };
}

public sealed class Profile
{
    [System.Text.Json.Serialization.JsonRequired] public int Version { get; set; } = 1;
    public int Size { get; set; } = 3;
    public int Volume { get; set; } = 40;
    public bool Climb { get; set; } = true;
    public bool Auto { get; set; } = true;
    public bool HideFull { get; set; } = true;
    public bool Pass { get; set; }
    [System.Text.Json.Serialization.JsonRequired] public List<Care> Pets { get; set; } = [new()];
    public List<Care> Resting { get; set; } = [];
    public void Validate()
    {
        if (Version != 1 || Size is < 2 or > 5 || Volume is < 0 or > 100 || Pets == null || Resting == null || Pets.Count is < 1 or > 3) throw new InvalidDataException();
        var ids = new HashSet<Guid>();
        foreach (var c in Pets.Concat(Resting))
            if (c == null || c.Id == Guid.Empty || !ids.Add(c.Id) || c.Kind < 0 || c.Kind >= Care.Names.Length || string.IsNullOrWhiteSpace(c.Name) || c.Name.Length > 20 || !Enum.IsDefined(c.Temper) || c.Friends == null || c.Friends.Values.Any(v => v is < 0 or > 100) || c.Habits == null || c.Habits.Drops is < 0 or > 5 ||
                !double.IsFinite(c.Habits.Spot) || c.Habits.Spot is < 0 or > 1 ||
                !double.IsFinite(c.X ?? 0) || !double.IsFinite(c.Y) || c.Energy is < 0 or > 100 || c.Mood is < 0 or > 100 || c.Food is < 0 or > 100) throw new InvalidDataException();
    }
    public bool Change(int index, int kind)
    {
        if (index < 0 || index > Pets.Count || index >= 3 || kind < 0 || kind >= Care.Names.Length) return false;
        if (index < Pets.Count && Pets[index].Kind == kind) return false;
        var next = Resting.Find(c => c.Kind == kind) ?? Care.Create(kind);
        Resting.Remove(next);
        if (index == Pets.Count) Pets.Add(next);
        else { Resting.Add(Pets[index]); Pets[index] = next; }
        return true;
    }
    public bool Invite(int index, Guid id)
    {
        var c = Resting.Find(p => p.Id == id);
        if (c == null || index < 0 || index > Pets.Count || index >= 3) return false;
        Resting.Remove(c);
        if (index == Pets.Count) Pets.Add(c); else { Resting.Add(Pets[index]); Pets[index] = c; }
        return true;
    }
    public bool Rest(int index)
    {
        if (Pets.Count <= 1 || index < 0 || index >= Pets.Count) return false;
        Resting.Add(Pets[index]); Pets.RemoveAt(index); return true;
    }
}
