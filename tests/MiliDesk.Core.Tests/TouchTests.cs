using MiliDesk.Core;
namespace MiliDesk.Tests;

public class TouchTests
{
    [Theory]
    [InlineData(28, 20, "ear")]
    [InlineData(55, 33, "head")]
    [InlineData(30, 53, "cheek")]
    [InlineData(54, 58, "chin")]
    [InlineData(23, 54, "back")]
    [InlineData(46, 65, "belly")]
    [InlineData(53, 81, "paw")]
    [InlineData(11, 61, "tail")]
    public void HitBothWays(int x, int y, string zone)
    {
        ActionSet a = new("idle", ["frame"], [100], true, [48, 88], [[26, 20, 56, 44]], [], "idle");
        Assert.Equal(zone, a.Region(0, x, y, false)); Assert.Equal(zone, a.Region(0, 95 - x, y, true));
    }
    [Fact]
    public void DragNeverPats()
    {
        var c = new Care(); var g = new TouchGesture();
        g.Begin("head", 0); g.Move(9, 0, .05, 600); g.Move(0, 0, .2, 0);
        Assert.Null(g.Release(c, .3)); Assert.True(g.Swing > 0); Assert.Equal(10, c.Bond);
        g.Begin("head", 1); g.Move(10, 0, 1.35, 25); Assert.True(g.Stroking);
        Assert.Equal("pet", g.Release(c, 1.4));
        for (int i = 0; i < 3; i++) { g.Begin("head", 1.5 + .2 * i); g.Release(c, 1.55 + .2 * i); }
        g.Begin("head", 2.2); Assert.Equal("pout", g.Release(c, 2.25));
    }
    [Fact]
    public void MealOnce()
    {
        Care c = new(); Feeding f = new(); Assert.Equal("meal", f.Offer(c, 1)); Assert.Null(f.Offer(c, 1.1)); Assert.Equal("pout", f.Offer(c, 6)); Assert.Equal(92, c.Food);
        Desktop d = new([new(new(0, 0, 1000, 1000), new(0, 0, 1000, 960), 1, "A")], null, 0, 0, 0);
        var e = new PetEngine(new Seeded(0)); Motion m = new(600, 960); List<string> poses = [];
        for (int i = 0; i < 225; i++) { m = e.Step(m, new(Touch: i == 0 ? "meal" : null, Auto: false), d); if (poses.LastOrDefault() != m.Pose) poses.Add(m.Pose); }
        Assert.Equal(new[] { "sniff", "eat", "lick", "wash" }, poses);
        m = e.Step(m, new(Drag: true), d); Assert.Null(m.Scene);
    }
}
