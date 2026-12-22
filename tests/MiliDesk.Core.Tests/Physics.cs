using MiliDesk.Core;
namespace MiliDesk.Tests;

public class Physics
{
    readonly PetEngine e = new(new Seeded(7));
    static readonly Desktop work = new([new(new(0, 0, 1600, 950), new(0, 0, 1600, 900), 1, "main")], null, 0, 0, 0);
    [Fact]
    public void TurnAtEdgeWithoutTeleport()
    {
        Motion m = new(1500, 900) { Walking = true, EdgeVisit = true, Target = 1528 };
        bool peek = false;
        for (int i = 0; i < 170; i++)
        {
            var next = e.Step(m, new(), work);
            Assert.InRange(Math.Abs(next.X - m.X), 0, 1);
            peek |= next.Pose == "peek"; m = next;
        }
        Assert.True(peek); Assert.True(m.X < 1500);
    }
    [Fact]
    public void AccelerateThenBrake()
    {
        Motion m = new(100, 900) { Walking = true, Target = 300 }; double first = 0, peak = 0; bool slows = false;
        for (int i = 0; i < 300; i++)
        {
            m = e.Step(m, new(), work); if (i == 0) first = m.Pace;
            if (m.Pace > 0 && m.Pace < peak) slows = true;
            peak = Math.Max(m.Pace, peak);
        }
        Assert.Equal(300, m.X); Assert.True(first < peak && slows);
    }
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void CrossWindow(bool lose)
    {
        var d = work with { Front = new(2, new(490, 330, 930, 700)) };
        var input = new Input(Needs: new Care());
        Motion m = new(400, 350) { Anchor = new(1, new(200, 350, 510, 720)) };
        m = e.Step(m, input, d); Assert.Equal("crouch", m.Pose);
        double top = m.Y;
        for (int i = 0; i < 120; i++)
        {
            m = e.Step(m, input, lose && i >= 20 ? work : d);
            top = Math.Min(top, m.Y);
        }
        Assert.True(top < 330);
        Assert.Equal(lose ? 900 : 330, m.Y);
        Assert.Equal(lose, m.Anchor == null);
    }
    [Fact]
    public void MovingWindowCarriesTarget()
    {
        Motion m = new(420, 360) { Walking = true, Anchor = new(1, new(300, 360, 850, 720)), Target = 630 };
        var moved = work with { Front = new(1, new(330, 363, 880, 723)) };
        m = e.Step(m, new(), moved);
        Assert.Equal(660, m.Target); Assert.Equal(363, m.Y);
        Assert.InRange(m.X, 450, 451);
    }
    [Fact]
    public void NarrowTopAndDisableClimb()
    {
        var d = work with { Front = new(1, new(300, 360, 850, 890)) };
        Motion m = new(228, 900) { Wait = 0 };
        m = e.Step(m, new(), d); Assert.Equal("climb", m.Pose);
        for (int i = 0; i < 100; i++) m = e.Step(m, new(), d);
        m = e.Step(m, new(Climb: false), d); Assert.Null(m.Anchor);
        d = d with { Front = new(1, new(200, 850, 252, 900)) };
        for (int i = 0; i < 120; i++) m = e.Step(m, new(), d);
        Assert.Equal(900, m.Y);
    }
}
