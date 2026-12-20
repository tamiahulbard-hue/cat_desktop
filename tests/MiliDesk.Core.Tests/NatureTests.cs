using MiliDesk.Core;
namespace MiliDesk.Tests;

public class NatureTests
{
    readonly PetEngine engine = new(new Seeded(9));
    static readonly Desktop desk = new([new(new(0, 0, 1400, 900), new(0, 0, 1400, 860), 1, "demo")], new(2, new(560, 320, 1100, 700)), 0, 0, 0);
    [Fact]
    public void ContactAndTrust()
    {
        var c = new Care(); Assert.Equal("startle", c.React("belly", 1)); c.Bond = 61;
        Assert.Equal("belly", c.React("belly", 1)); Assert.Equal("pout", c.React("head", 6));
        Assert.Equal("tailtap", c.React("tail", 1));
        Assert.Equal("chase", engine.Step(new(700, 860), new(Needs: c, Wand: true), desk).Pose);
    }
    [Fact]
    public void PlayAnimationIsNotInterruptedByTheNextTick()
    {
        var m = engine.Step(new(400, 860), new(Touch: "butterfly"), desk);
        for (int i = 0; i < 45; i++) m = engine.Step(m, new(Auto: false), desk);
        Assert.Equal("butterfly", m.Pose);
        for (int i = 0; i < 20; i++) m = engine.Step(m, new(Auto: false), desk);
        Assert.Equal("idle", m.Pose);
    }
    [Fact]
    public void TransferOrMiss()
    {
        var m = new Motion(450, 350) { Anchor = new(1, new(120, 350, 530, 640)) };
        var input = new Input(Needs: new());
        var start = engine.Step(m, input, desk);
        Assert.Equal("jump", start.Pose); m = start;
        for (int i = 0; i < 50; i++) m = engine.Step(m, input, desk);
        Assert.Equal(2, m.Anchor!.Handle); Assert.Equal(320, m.Y);
        var lost = engine.Step(start, input, desk with { Front = null }); Assert.True(lost.Missed); Assert.Equal("fall", lost.Pose);
    }
    [Fact]
    public void NapAndClock()
    {
        var t = DateTimeOffset.UtcNow;
        var c = new Care { Energy = 12, Last = t };
        Assert.Equal("nap", c.Choose(0, false));
        c.Advance(t.AddHours(1), new() { Bed = default, Rise = default }, TimeZoneInfo.Utc);
        Assert.Equal(8, c.Energy, 5);
    }
}
