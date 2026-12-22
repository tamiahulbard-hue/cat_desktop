using MiliDesk.Core;
namespace MiliDesk.Tests;

public class LifeTests
{
    static List<string> Replay(Temper trait, int seconds)
    {
        Care c = new() { Temper = trait };
        Seeded rng = new(22);
        List<string> lines = [];
        for (int t = 0; t < seconds; t++)
        {
            var before = c.Life.Current;
            var hour = (9 + t / 3600) % 24;
            var next = c.Life.Decide(c, new(hour, Sleeping: hour >= 23 || hour < 7), t, rng);
            if (before != next) lines.Add($"{t},{next!.Aim},{next.Action}");
        }
        Assert.True(c.Life.Completed > 0);
        return lines;
    }
    [Fact]
    public void EngineAndGoalsStayInSync()
    {
        var rng = new Seeded(57);
        Care pet = new();
        Motion motion = new(900, 1040);
        var engine = new PetEngine(rng);
        var screen = new ScreenInfo(new(0, 0, 1920, 1080), new(0, 0, 1920, 1040), 1, "test");
        var desktop = new Desktop([screen], null, 0, 0, 900);
        var lines = new List<string> { "second,aim,pose" };
        var types = new HashSet<Aim>();
        var input = new Input(Needs: pet);
        var start = new DateTimeOffset(2026, 3, 4, 10, 0, 0, TimeSpan.Zero);
        var prefs = new Preferences();
        for (int t = 0; t < 3600; t++)
        {
            if (t % 15 == 0) pet.Advance(start.AddSeconds(t), prefs, TimeZoneInfo.Utc, 15);
            var old = pet.Life.Current;
            if (!motion.Moving) pet.Life.Decide(pet, new(10), t, rng);
            var goal = pet.Life.Current;
            for (int i = 0; i < 60; i++)
            {
                bool change = i == 0 && old != goal;
                motion = engine.Step(motion, change ? input with { Intent = goal } : input, desktop);
                if (change)
                {
                    var first = Scenes.Steps.TryGetValue(goal!.Action, out var poses) ? poses[0] : goal.Action;
                    Assert.True(motion.Pose == first || goal.Aim == Aim.Walk && motion.Pose == "look", $"{t} expected {first}, got {motion.Pose}");
                    if (lines.Count > 1) Assert.NotEqual(lines.Last().Split(',')[1], goal.Aim.ToString());
                    types.Add(goal.Aim);
                    lines.Add($"{t},{goal.Aim},{motion.Pose}");
                }
            }
        }
        Assert.True(types.Count >= 4 && pet.Life.Completed > 0);
        if (Environment.GetEnvironmentVariable("MILI_TRACE") is { } path) File.WriteAllLines(path + ".engine.csv", lines);
    }
    [Fact]
    public void UnattendedHour()
    {
        var lines = Replay(Temper.Clingy, 3600);
        Assert.True(lines.Select(l => l.Split(',')[1]).Distinct().Count() >= 4);
        Assert.DoesNotContain(lines.Zip(lines.Skip(1)), pair => pair.First.Split(',')[1] == pair.Second.Split(',')[1]);
        if (Environment.GetEnvironmentVariable("MILI_TRACE") is { } path) File.WriteAllLines(path, lines);
    }
    [Fact]
    public void DayIsRepeatable()
    {
        var lines = Replay(Temper.Playful, 86400);
        Assert.Equal(lines, Replay(Temper.Playful, 86400));
        Assert.Contains("50400,Rest,sleep", lines);
        Assert.Contains("79200,Wake,stretch", lines);
    }
    [Fact]
    public void Personalities()
    {
        int Count(Temper trait, string aim) => Replay(trait, 3600).Count(l => l.Contains(aim));
        Assert.True(Count(Temper.Playful, "Play") > Count(Temper.Lazy, "Play"));
        Assert.True(Count(Temper.Lazy, "Rest") > Count(Temper.Timid, "Rest"));
        Assert.True(Count(Temper.Timid, "Observe") > Count(Temper.Playful, "Observe"));
    }
    [Fact]
    public void Distraction()
    {
        Care c = new() { Temper = Temper.Lazy, Excitement = 70, Energy = 40 };
        var rng = new Seeded(2);
        Assert.Equal(Aim.Rest, c.Life.Decide(c, new(12), 0, rng)!.Aim);
        Assert.Equal(Aim.Play, c.Life.Decide(c, new(12, Toy: ToyKind.Butterfly), 1, rng)!.Aim);
        Assert.Equal(Aim.Home, c.Life.Decide(c, new(12), 2, rng)!.Aim);
        Assert.Equal(Aim.Focus, c.Life.Decide(c, new(12, Focus: true), 3, rng)!.Aim);
        Assert.Null(c.Life.Decide(c, new(12, Suspended: true), 4, rng));
        Assert.Equal(0, c.Life.Completed);
    }
    [Fact]
    public void NoOfflineDistress()
    {
        Care c = new() { Loneliness = -1, Excitement = 125, Temper = Temper.Lazy, Energy = 11 };
        Assert.Equal(100, c.Excitement); Assert.Equal(0, c.Loneliness);
        var rng = new Seeded(3);
        c.Life.Decide(c, new(12), 0, rng);
        Assert.Equal(Aim.Rest, c.Life.Decide(c, new(12, Toy: ToyKind.Butterfly), 1, rng)!.Aim);
        c.Life.Cancel(); c.Life.Decide(c, new(12), 86400, rng); Assert.InRange(c.Loneliness, 0, 1);
        c.PlayWith(ToyKind.Box); Assert.Equal(1, c.Habits.Toys[1]);
        c.Habits = new() { Enabled = false }; c.PlayWith(ToyKind.Box); Assert.Equal(0, c.Habits.Toys[1]);
    }
}
