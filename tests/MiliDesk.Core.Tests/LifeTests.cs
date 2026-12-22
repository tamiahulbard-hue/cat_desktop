using MiliDesk.Core;
namespace MiliDesk.Tests;

public class LifeTests
{
    readonly Desktop d = new([new(new(0, 0, 1400, 1000), new(0, 0, 1400, 960), 1, "A")], null, 10, 10, 300);
    [Fact]
    public void HourRepeatable()
    {
        List<string> Sim()
        {
            Motion m = new(610, 960); var e = new PetEngine(new Seeded(76)); Care pet = new();
            var input = new Input(Needs: pet, Hour: 14);
            List<string> events = [];
            for (int i = 0; i < 216000; i++)
            {
                var prev = m; m = e.Step(m, input, d);
                if (m.Scene != prev.Scene && m.Scene != null) events.Add(m.Scene);
                Assert.InRange(m.X, 72, 1328);
            }
            Assert.InRange(pet.Lived, 3599, 3601);
            Assert.InRange(pet.Energy, 0, 100); Assert.InRange(pet.Food, 0, 100); Assert.InRange(pet.Mood, 0, 100);
            Assert.True(events.Distinct().Count() >= 4);
            return events;
        }
        Assert.Equal(Sim(), Sim());
    }
    [Theory]
    [InlineData(Temper.Playful, "hunt")]
    [InlineData(Temper.Lazy, "pillow")]
    [InlineData(Temper.Timid, "listen")]
    public void NoRepeat(Temper style, string wanted)
    {
        var c = new Care { Temper = style };
        Assert.Equal(wanted, c.Activity(6, false, 13));
        Assert.NotEqual(wanted, c.Activity(6, false, 13)); Assert.NotEqual(wanted, c.Activity(6, false, 13));
    }
    [Fact]
    public void NightInterrupt()
    {
        var c = new Care(); Motion m = new(500, 960); var e = new PetEngine(new Seeded(4));
        for (int i = 0; i < 4200; i++) m = e.Step(m, new(Needs: c, Auto: false), d);
        Assert.Equal("idle", m.Pose);
        Assert.True(c.Bedtime(23)); Assert.True(c.Bedtime(0)); Assert.False(c.Bedtime(7));
        for (int i = 0; i < 400; i++) m = e.Step(m, new(Needs: c, Night: true), d);
        Assert.True(m.Sleeping);
        m = e.Step(m, new(Needs: c, Touch: "pet"), d);
        Assert.Equal("pet", m.Pose); Assert.False(c.Bedtime(0));
        double food = c.Food;
        for (int i = 0; i < 1000; i++) m = e.Step(m, new(Needs: c), d with { Locked = true });
        Assert.Equal(food, c.Food);
    }
}
