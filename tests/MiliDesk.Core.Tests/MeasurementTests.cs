using MiliDesk.Core;
namespace MiliDesk.Tests;

public class MeasurementTests
{
    [Fact]
    public void MoveToOtherMonitorAndRecover()
    {
        var primary = new ScreenInfo(new(0, 0, 1920, 1080), new(0, 0, 1920, 1040), 1, "main", true);
        var other = new ScreenInfo(new(-1920, 0, 0, 1080), new(-1920, 0, 0, 1040), 1.5, "second");
        var d = new Desktop([primary, other], null, 0, 0, 0);
        var m = Exclusion.Avoid(new(700, 1040), d, 3, primary.Work);
        Assert.InRange(m.X, -1920, -1); Assert.False(m.NoSpace);
        d = d with { Screens = [primary] };
        var engine = new PetEngine(new Seeded(1));
        m = engine.Step(m, new(Zone: primary.Work), d); Assert.True(m.NoSpace);
        m = engine.Step(m, new(), d); Assert.False(m.NoSpace);
        Assert.InRange(m.X, 72, 1848);
    }
    [Fact]
    public void IsolatedModes()
    {
        Assert.Equal(6, Measurement.Parse(["--measure", "--pets=6"])!.Pets);
        Assert.Null(Measurement.Parse(["--seconds=15"]));
        Assert.Equal(new Measurement(), Measurement.Parse(["--measure"]));
        Assert.Equal(new Measurement(7260, 3, 50), Measurement.Parse(["--measure", "--seconds=7260", "--pets=3", "--cycles=50"]));
    }
    [Theory]
    [InlineData("--pets=0")]
    [InlineData("--pets=7")]
    [InlineData("--seconds=-1")]
    [InlineData("--smoke")]
    public void Invalid(string option) => Assert.Throws<ArgumentException>(() => Measurement.Parse(["--measure", option]));
}
