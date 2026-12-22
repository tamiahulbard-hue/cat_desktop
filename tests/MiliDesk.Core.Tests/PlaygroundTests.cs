using MiliDesk.Core;
namespace MiliDesk.Tests;

public class PlaygroundTests
{
    readonly Desktop d = new([new(new(-1280, 0, 0, 900), new(-1280, 0, 0, 860), 1, "L")], null, 0, 0, 0);
    [Fact]
    public void Bounce()
    {
        var ball = new Plaything(ToyKind.Yarn, -30, 830) { Vx = 900, Vy = 300 };
        ball.Tick(d.Screens[0].Work, 26, .04, 1);
        Assert.True(ball.Vx < 0 && ball.Vy < 0);
        for (int i = 0; i < 400; i++) ball.Tick(d.Screens[0].Work, 26, .03, 1);
        Assert.InRange(Math.Abs(ball.Vx), 0, .1); Assert.Equal(834, ball.Y);
    }
    [Fact]
    public void Safe()
    {
        Assert.Equal(-672, Exclusion.Avoid(new(-550, 860), d, 3, new(-600, 610, -200, 900)).X);
        Assert.True(Exclusion.Avoid(new(-700, 860), d, 3, new(-1280, 0, 0, 900)).NoSpace);
        Assert.False(Exclusion.Avoid(new(-100, 860) { NoSpace = true }, d, 3, null).NoSpace);
    }
    [Fact]
    public void Play()
    {
        var engine = new PetEngine(new Seeded(1)); var toy = new Plaything(ToyKind.Box, -680, 825);
        Assert.Equal("boxin", engine.Step(new(-700, 860), new(Toy: toy), d).Pose);
        Assert.Equal("read", engine.Step(new(-700, 860), new(Toy: toy, Focus: true), d).Pose);
    }
}
