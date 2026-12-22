using MiliDesk.Core;
namespace MiliDesk.Tests;

public class MeetingTests
{
    readonly Desktop d = new([new(new(0, 0, 1600, 900), new(0, 0, 1600, 860), 1, "a")], null, 0, 0, 0);
    readonly Meeting session = new();
    readonly Participant a = new(new(), new(400, 860)), b = new(new(), new(517, 860)), c = new(Care.Create(2), new(634, 860));
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void Interrupt(int mode)
    {
        Assert.Equal(2, session.Update([a, b], d, 3, 12, true).Count);
        Participant[] next = mode switch { 0 => [a], 1 => [a, b with { Busy = true }], _ => [a, b] };
        Assert.Empty(session.Update(next, d with { Locked = mode == 2 }, 3, 13, mode != 3));
        Assert.False(session.Active); Assert.Empty(a.Pet.Friends); Assert.Empty(b.Pet.Friends);
    }
    [Fact]
    public void PairRotationAndTrust()
    {
        Assert.Equal("sniff", session.Update([a, b, c], d, 3, 15, true)[a.Pet.Id].Pose);
        Assert.Equal("wave", session.Update([a, b, c], d, 3, 16.5, true)[a.Pet.Id].Pose);
        Assert.Empty(session.Update([a, b, c], d, 3, 20, true));
        Assert.Equal(1, a.Pet.Friends[b.Pet.Id]); Assert.Equal(1, b.Pet.Friends[a.Pet.Id]);
        Assert.Empty(session.Update([a, b, c], d, 3, 28, true));
        var next = session.Update([a, b, c], d, 3, 55, true);
        Assert.DoesNotContain(a.Pet.Id, next.Keys);
        Assert.Contains(c.Pet.Id, next.Keys);
        Assert.Equal(2, next.Count);
    }
    [Fact]
    public void ApproachInSteps()
    {
        var e = new PetEngine(new Seeded(10)); Motion l = new(400, 860), r = new(950, 860);
        for (int i = 0; i < 510; i++)
        {
            var social = session.Update([a with { State = l }, b with { State = r }], d, 3, 15 + i / 60d, true);
            var next = e.Step(l, new(Social: social.GetValueOrDefault(a.Pet.Id)), d);
            Assert.InRange(Math.Abs(next.X - l.X), 0, 1.51);
            l = next; r = e.Step(r, new(Social: social.GetValueOrDefault(b.Pet.Id)), d);
            Assert.True(r.X - l.X >= 114);
        }
        Assert.Single(a.Pet.Friends);
    }
    [Fact]
    public void NoCrossScreen()
    {
        var other = new ScreenInfo(new(1600, 0, 2600, 900), new(1600, 0, 2600, 860), 1, "other");
        Assert.Empty(session.Update([a with { State = new(1480, 860) }, b with { State = new(1720, 860) }], d with { Screens = [d.Screens[0], other] }, 3, 20, true));
    }
}
