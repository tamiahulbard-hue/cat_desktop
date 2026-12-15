using MiliDesk.Core;
namespace MiliDesk.Tests;

public class ArtTests
{
    public static string Cats => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../assets/cats/mili"));
    [Fact]
    public void BlinkTimingAndMirror()
    {
        var a = ActionSet.Load(Path.Combine(Cats, "actions.json"))["blink"];
        Assert.Equal(1, a.Frame(110));
        Assert.True(a.Hit(0, 35, 18, false));
        Assert.True(a.Hit(0, 12, 18, true));
        Assert.False(a.Hit(0, 1, 1, false));
    }
}
