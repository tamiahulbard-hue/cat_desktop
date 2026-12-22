using MiliDesk.Infrastructure;
namespace MiliDesk.Tests;

public class MotionArt
{
    [Theory]
    [InlineData("idle", 20)]
    [InlineData("pet", 16)]
    [InlineData("walk", 16)]
    [InlineData("land", 9)]
    [InlineData("jump", 14)]
    [InlineData("turn", 9)]
    public void MiliClips(string id, int length)
    {
        using var a = new Atlas(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../")), 0);
        var c = a.Clips[id];
        Assert.Equal(length, c.Frames.Length); Assert.Equal(length, c.Frames.Distinct().Count());
        Assert.Equal(length, c.Paws.Length);
        for (int n = 0; n < length; n++)
        {
            var h = c.Heads[n]; Assert.True(c.Hit(n, h[0] + h[2] / 2, h[1] + h[3] / 2, false));
            Assert.All(c.Paws[n], p => Assert.InRange(p[1], 0, 88));
        }
        Assert.Equal(c.Loop ? 0 : length - 1, c.Frame(c.DurationMs.Sum()));
    }
}
