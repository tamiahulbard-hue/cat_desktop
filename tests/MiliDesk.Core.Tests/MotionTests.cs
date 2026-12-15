using MiliDesk.Core;
namespace MiliDesk.Tests;

public class MotionTests
{
    readonly PetEngine e = new(new Seeded(123));
    static readonly ScreenInfo primary = new(new(0, 0, 1200, 840), new(0, 0, 1200, 800), 1, "A", true);
    static readonly ScreenInfo second = new(new(-1600, 0, 0, 940), new(-1600, 0, 0, 900), 1.5, "B");
    readonly Desktop d = new([second, primary], null, 0, 0, 0);
    [Fact]
    public void T01_TenMinutes()
    {
        Motion m = new(-800, 900);
        for (int i = 0; i < 36000; i++)
        {
            m = e.Step(m, new(), d);
            Assert.InRange(m.X, -1504, -96);
            Assert.Equal(900, m.Y);
        }
        Assert.True(m.Stride > 500);
    }
    [Fact]
    public void T02_Sweep()
    {
        var a = new Platform(1, new(120, 305, 440, 700));
        var b = new Platform(2, new(0, 350, 440, 800));
        Assert.Equal(a, PetEngine.First(200, 300, 210, 400, 72, b, a, new(3, new(0, 290, 440, 600)), new(4, new(180, 302, 240, 800))));
        Assert.Null(PetEngine.First(200, 310, 210, 400, 72, a));
    }
    [Fact]
    public void T03_ClimbAndRelease()
    {
        var room = d with { Front = new(1, new(400, 350, 950, 790)) };
        Motion m = new(328, 800) { Wait = 0 };
        m = e.Step(m, new(), room); Assert.Equal("climb", m.Pose);
        bool vault = false;
        for (int i = 0; i < 600; i++) { m = e.Step(m, new(), room); vault |= m.Pose == "vault"; }
        Assert.True(vault); Assert.Equal(350, m.Y);
        m = e.Step(m, new(), room with { Front = new(1, new(410, 355, 960, 795)) });
        Assert.Equal(482, m.X); Assert.Equal(355, m.Y);
        Assert.Equal("fall", e.Step(m, new(), d).Pose);
    }
    [Fact]
    public void T05_DragLostAndUnplug()
    {
        Motion m = new(600, 800);
        m = e.Step(m, new(true, -500, 400), d);
        Assert.Equal("lift", m.Pose);
        Assert.Equal("fall", e.Step(m, new(), d).Pose);
        m = e.Step(m, new(), d with { Screens = [primary] });
        Assert.True(m.X >= 72);
        for (int i = 0; i < 180; i++) m = e.Step(m, new(), d);
        Assert.Equal(800, m.Y);
    }
    [Fact]
    public void T06_Interact()
    {
        Motion m = new(500, 800);
        Assert.Equal("pet", e.Step(m, new(Touch: "pet"), d).Pose);
        Assert.Equal("look", e.Step(m, new(), d with { MouseX = 600, MouseY = 755 }).Pose);
        Assert.Equal("read", e.Step(m, new(Focus: true), d).Pose);
        Assert.True(Schedule.Asleep(new(0, 5), new(23, 30), new(7, 30)));
        m = e.Step(m, new(Night: true), d); Assert.Equal("sleep", m.Pose);
        Assert.Equal("stretch", e.Step(m, new(), d).Pose);
    }
    [Fact]
    public void T06_FollowAndPlay()
    {
        Motion m = new(500, 800);
        bool play = false;
        for (int i = 0; i < 3600; i++) m = e.Step(m, new(), d with { MouseX = 680, MouseY = 740 });
        Assert.InRange(m.X, 614, 617);
        for (int i = 0; i < 18000; i++) { m = e.Step(m, new(), d with { Idle = 100 }); play |= m.Pose is "lick" or "ball"; }
        Assert.True(play);
    }
}
