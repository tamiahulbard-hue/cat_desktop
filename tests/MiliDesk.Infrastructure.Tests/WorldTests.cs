using MiliDesk.Core;
using MiliDesk.Infrastructure;
using Microsoft.Data.Sqlite;
using System.Text.Json;
namespace MiliDesk.Tests;

public sealed class WorldTests
{
    static string Assets => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../assets"));
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task EndToEnd(bool upgrade)
    {
        var folder = Directory.CreateTempSubdirectory();
        string path = Path.Combine(folder.FullName, "sample.db");
        var clock = new FakeClock();
        var now = clock.UtcNow;
        var day = DateOnly.FromDateTime(now.Date);
        if (upgrade)
        {
            using (var fixture = new Store(path))
            {
                // Only fields written by 2.0. The user_version is set on the synthetic file, never on a user database.
                var family = new { Active = 0, Others = new Dictionary<int, object> { { 1, new { Name = "Snow", Voice = "治愈", Pet = new { Mood = 93 } } } }, Outside = new[] { 1 }, Bonds = new Dictionary<int, int> { { 1, 43 } } };
                await fixture.Write(("preferences", "1", new { Name = "Mili", First = false, Family = family, Daily = 5 }),
                    ("pet_state", "1", new { Bond = 63, Home = new { Fish = 13, Room = 3, Costume = 1 } }),
                    ("memories", "2", new[] { "opaque-row" }), ("usage_ledger", "1", new[] { new { Model = "sample" } }));
            }
            using var connection = new SqliteConnection($"Data Source={path};Pooling=False"); connection.Open();
            using var q = connection.CreateCommand(); q.CommandText = "PRAGMA user_version=2"; q.ExecuteNonQuery();
        }
        Guid roundId;
        using (var db = new Store(path))
        {
            var (cat, p) = db.Restore(clock); var f = p.Family;
            Assert.Equal(!upgrade, p.First);
            if (!upgrade) { p.First = false; Assert.True(f.Adopt(1, "Snow", day, 0)); Assert.True(f.Invite(1)); }
            else { Assert.Single(folder.GetFiles("*.bak")); Assert.Equal(43, f.Bond(1)); Assert.Equal(1, cat.Home.Costume); }
            Assert.False(p.Online);
            var seed = new Seeded(11);
            cat.Life.Decide(cat, new(10, Friend: true), 0, seed);
            cat.Life.Decide(cat, new(10, Friend: true), 40, seed); Assert.True(cat.Life.Completed > 0);
            f.Connect(0, 1, false, false, now);
            var chapter = Story.Load(Path.Combine(Assets, "stories.json"))[0];
            var performance = new Performance(chapter, new(Guid.NewGuid(), chapter.Id, 0, 1, now, 11), 0);
            performance.Advance(chapter.Seconds, false, p.Theatre);
            Assert.Single(p.Theatre.Album);
            Assert.True(p.Trips.Depart(f, [0, 1], 5, 1, now, 46, true));
            var plan = new Planner(); plan.Start(now); roundId = plan.Current!.Id;
            await db.SaveWorld(cat, p, plan);
        }
        clock.UtcNow = now.AddMinutes(26);
        using (var db = new Store(path))
        {
            var (cat, p) = db.Restore(clock); var plan = db.LoadPlan();
            plan.Tick(clock.UtcNow, true, now.AddDays(1));
            var round = Assert.Single(plan.History); Assert.Equal(roundId, round.Id);
            Assert.True(p.Forest.Plant(round, cat, clock.Zone));
            Assert.NotNull(p.Trips.Arrive(clock.UtcNow, round));
            cat.Home.Room = 11; Assert.True(cat.Home.Place(73, 10, 20));
            p.MemoryOn = false; cat.ShareStats = false;
            var other = p.Family.Switch(1, cat, p, plan.Rounds);
            Assert.Equal(0, other.Journal.FocusMinutes);
            await db.SaveWorld(other, p, plan);
        }
        using (var db = new Store(path))
        {
            var (cat, p) = db.Restore(clock); var plan = db.LoadPlan();
            Assert.False(p.First); Assert.False(p.MemoryOn); Assert.Equal("2", p.Family.Key);
            var old = p.Family.Others[0].Pet;
            Assert.Equal(25, old.Journal.FocusMinutes); Assert.Equal(1, old.Home.Water);
            Assert.Single(p.Forest.Trees); Assert.Single(p.Trips.Cards);
            Assert.Single(p.Family.Encounters); Assert.Single(p.Theatre.Album);
            Assert.Equal(2, Assert.Single(p.Trips.Inventory).Value);
            Assert.True(old.Home.Rooms[11].ContainsKey(73));
            Assert.False(p.Forest.Plant(plan.History[0], cat, clock.Zone));
            Assert.Null(p.Trips.Arrive(clock.UtcNow, plan.History[0]));
            if (upgrade)
            {
                Assert.Equal(5, p.Daily); Assert.Equal("opaque-row", db.Get<string[]>("memories", "2")![0]);
                Assert.Equal("sample", db.Get<JsonElement>("usage_ledger")[0].GetProperty("Model").GetString());
            }
        }
        foreach (var file in folder.GetFiles()) file.Delete(); folder.Delete();
    }
    [Fact]
    public void AllArtIsReachable()
    {
        var clips = ActionSet.Load(Path.Combine(Assets, "cats/mili/actions.json"));
        var extras = JsonSerializer.Deserialize<JsonElement[]>(File.ReadAllBytes(Path.Combine(Assets, "furniture.json")))!;
        Assert.Equal(House.FurnitureCount - 8, extras.Length);
        Assert.Equal(12, Family.Names.Length); Assert.Equal(Family.Names.Length, Family.English.Length);
        House h = new() { Fish = 999 }; var names = new HashSet<string>();
        for (int i = 0; i < extras.Length; i++)
        {
            var pose = extras[i].GetProperty("pose").GetString()!;
            Assert.True(names.Add(pose)); Assert.Equal(14, clips[pose].Frames.Length);
            Assert.True(h.Place(8 + i, 80, 68)); ResourcePack.ValidatePng(File.ReadAllBytes(Path.Combine(Assets, $"studio/decor{8 + i}.png")), 40, 40);
        }
        Assert.False(h.Place(80, 0, 0));
        for (int r = 6; r < 12; r++) foreach (var light in new[] { "day", "night", "rain" })
            Assert.True(File.Exists(Path.Combine(Assets, $"studio/room{r}{light}.png")));
    }
}
