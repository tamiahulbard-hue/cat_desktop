using MiliDesk.Core;
namespace MiliDesk.Tests;

public class ArtTests
{
    public static string Cats => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../assets/cats/mili"));
    [Fact]
    public void BlinkTimingAndMirror()
    {
        var a = ActionSet.Load(Path.Combine(Cats, "actions.json"))["blink"];
        Assert.Equal(1, a.Frame(55));
        Assert.True(a.Hit(0, 70, 40, false));
        Assert.True(a.Hit(0, 25, 40, true));
        Assert.False(a.Hit(0, 1, 1, false));
    }
}
