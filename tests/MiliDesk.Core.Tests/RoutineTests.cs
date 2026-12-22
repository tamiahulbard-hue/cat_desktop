using MiliDesk.Core;
using System.Text.Json;
namespace MiliDesk.Tests;

public class RoutineTests
{
    readonly Desktop d = new([new(new(0, 0, 1300, 900), new(0, 0, 1300, 900), 1, "main")], null, 0, 0, 0);
    [Fact]
    public void Distinct()
    {
        Assert.Equal(6, Enum.GetValues<Temper>().Select(t => new Care { Temper = t }.Pastime(2, false, 0)).Distinct().Count());
        Assert.Equal("nap", new Care { Temper = Temper.Playful, Energy = 5 }.Pastime(2, false, 0));
        var m = new PetEngine(new Seeded(7)).Step(new(600, 900), new(Needs: new() { Temper = Temper.Timid }, PointerSpeed: 500), d with { MouseX = 680, MouseY = 850 });
        Assert.True(m.Target < 600); Assert.Equal("sidestep", m.Pose);
    }
    [Fact]
    public void Sequences()
    {
        var poses = ActionSet.Load(Path.Combine(ArtTests.Cats, "actions.json"));
        foreach (var chain in Scenes.Steps.Values) Assert.All(chain, id => Assert.Contains(id, poses.Keys));
        var engine = new PetEngine(new Seeded(3));
        var m = new Motion(600, 900) { Scene = "stalk", Pose = "stalk", Hold = .96 };
        foreach (var input in new Input[] { new(Focus: true), new(Pause: true), new(Touch: "pet"), new(Night: true), new(Drag: true) })
            Assert.Null(engine.Step(m, input, d).Scene);
        List<string> seen = [];
        for (int i = 0; i < 440; i++) { if (m.Scene != null && seen.LastOrDefault() != m.Pose) seen.Add(m.Pose); m = engine.Step(m, new(), d); }
        Assert.Equal(Scenes.Steps["stalk"], seen); Assert.Null(m.Scene);
    }
    [Fact]
    public void Learned()
    {
        var h = new Habits(); var at = DateTimeOffset.Now;
        for (int j = 0; j < 3; j++) { h.Place(.2); h.Learn(at, false); }
        h = JsonSerializer.Deserialize<Habits>(JsonSerializer.Serialize(h))!;
        Assert.Equal(.2, h.Spot, 5); Assert.True(h.Preferred(at.Hour, false)); Assert.False(h.Preferred(at.Hour, true));
        h.Enabled = false; h.Place(.7); Assert.Equal(.2, h.Spot, 5); Assert.False(h.Preferred(at.Hour, false));
    }
}
