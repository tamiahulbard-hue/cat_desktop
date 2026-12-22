namespace MiliDesk.Core;

public sealed partial class Preferences
{
    public Expeditions Trips { get; set; } = new();
}
public record Route(string Name, string English, string Items, string Translation, string Note, string Entry, int Minutes)
{
    public static readonly Route[] All = [
        new("森林","Forest","松果 蘑菇 树叶","Pinecone Mushroom Leaf","小松鼠把回家的路画在树皮上。","A squirrel drew the way home in the bark.",5),
        new("海边","Coast","贝壳 漂流瓶 海星","Shell Bottle Starfish","退潮的小水湾里藏着第二片天空。","I saw a second sky in a tide pool.",10),
        new("雪山","Peaks","雪花 水晶 围巾","Snowflake Crystal Scarf","我跟着雪里的小脚印，找到了热茶摊。","Tiny tracks in the snow led to a tea stall.",15),
        new("小镇","Town","明信片 玩具 纪念品","Postcard Toy Souvenir","电车摇了两下铃，面包刚好出炉。","A tram rang twice as the bread came out.",20),
        new("星空岛","Star island","星星碎片 星光灯","Stardust Lantern","星星掉进水里，摇一摇就亮了。","A fallen star lit up in the ripples.",25),
        new("神秘遗迹","Ruins","石刻 古旧家具 披风","Carving Antique Cloak","石拱门里的回声也学会了打招呼。","An echo in the arch said hello.",30)];
    public string Item(int index, bool en) => (en ? Translation : Items).Split(' ')[index];
}

public enum TripState { Home, Packing, Traveling, Returning, Settled }
public record Trip(Guid Id, int[] Members, int Route, int Bag, DateTimeOffset Start, DateTimeOffset Due, int Seed, bool Focus);
public record Postcard(Trip Trip, int Item, DateTimeOffset Time, Guid? Session);
public sealed class Expeditions
{
    public Trip? Current { get; set; }
    public List<Postcard> Cards { get; set; } = [];
    public Dictionary<int, int> Inventory { get; set; } = [];
    public HashSet<Guid> Sessions { get; set; } = [];
    public bool AutoWalk { get; set; }
    public DateTimeOffset LastWalk { get; set; }
    public int? Display { get; set; }
    public TripState State(DateTimeOffset utc) => Current is not { } j ? (Cards.Count > 0 ? TripState.Settled : TripState.Home) :
        utc >= j.Start && utc < j.Start.AddSeconds(2) ? TripState.Packing : utc >= j.Due.AddSeconds(-2) ? TripState.Returning : TripState.Traveling;
    public bool Depart(Family family, int[] members, int route, int bag, DateTimeOffset now, int seed, bool focus = false)
    {
        if (Current != null || route < 0 || route >= Route.All.Length || bag is < 0 or > 1 || members.Length is < 1 or > 2 ||
            members.Distinct().Count() != members.Length || !members.All(family.Has)) return false;
        var start = now.ToUniversalTime();
        Current = new(Guid.NewGuid(), [.. members], route, bag, start, start.AddMinutes(Route.All[route].Minutes), seed, focus);
        LastWalk = start; return true;
    }
    public bool Recall(Guid id)
    {
        if (Current?.Id != id) return false;
        Current = null; return true;
    }
    public bool Away(int id, DateTimeOffset now) => Current is { } j && j.Members.Contains(id) && State(now) == TripState.Traveling;
    public Postcard? Arrive(DateTimeOffset utc, Session? round = null)
    {
        if (Current is not { } j || utc < j.Start) return null;
        bool completed = j.Focus && round is { Phase: "专注", Finished: true, End: { } end } && end >= j.Start && end <= utc &&
            round.Id != Guid.Empty && !Sessions.Contains(round.Id);
        if (!completed && utc < j.Due) return null;
        Current = null;
        if (Cards.Any(x => x.Trip.Id == j.Id)) return null;
        if (completed) Sessions.Add(round!.Id);
        int item = new Random(j.Seed).Next(Route.All[j.Route].Items.Split(' ').Length);
        int key = j.Route * 10 + item;
        Inventory[key] = Inventory.GetValueOrDefault(key) + (j.Bag == 1 ? 2 : 1);
        var card = new Postcard(j, item, utc.ToUniversalTime(), completed ? round!.Id : null);
        Cards.Add(card);
        return card;
    }
    public void Validate(Family f)
    {
        bool Valid(Trip j) => j != null && j.Id != Guid.Empty && j.Members is { Length: 1 or 2 } && j.Members.Distinct().Count() == j.Members.Length &&
            j.Members.All(f.Has) && j.Bag is 0 or 1 && j.Route >= 0 && j.Route < Route.All.Length && j.Due - j.Start >= TimeSpan.FromSeconds(4);
        if (Cards == null || Sessions == null || Inventory == null || Inventory.Any(p => p.Value < 0 || p.Key < 0 || p.Key / 10 >= Route.All.Length ||
            p.Key % 10 >= Route.All[p.Key / 10].Items.Split(' ').Length) || Cards.Any(c => c == null || !Valid(c.Trip) || c.Item < 0 ||
            c.Item >= Route.All[c.Trip.Route].Items.Split(' ').Length) ||
            Cards.Select(c => c.Trip.Id).Distinct().Count() != Cards.Count ||
            Current != null && (!Valid(Current) || Cards.Any(c => c.Trip.Id == Current.Id)) ||
            Display is int key && !Inventory.ContainsKey(key))
            throw new InvalidDataException("旅程存档不完整");
    }
}
