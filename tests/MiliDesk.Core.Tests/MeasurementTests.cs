using MiliDesk.Core;
namespace MiliDesk.Tests;

public class MeasurementTests
{
    [Fact]
    public void NormalLaunchIsNotMeasured()
    {
        Assert.Null(Measurement.Parse([]));
        Assert.Null(Measurement.Parse(["--smoke"]));
        Assert.Equal(new Measurement(370, 1, 0), Measurement.Parse(["--measure"]));
        Assert.Equal(new Measurement(7200, 3, 50), Measurement.Parse(["--measure", "--pets=3", "--seconds=7200", "--cycles=50"]));
    }
    [Theory]
    [InlineData("--smoke")]
    [InlineData("--pets=0")]
    [InlineData("--pets=6")]
    [InlineData("--seconds=4")]
    [InlineData("--cycles=101")]
    [InlineData("--seconds=oops")]
    public void RejectInvalidOptions(string value) => Assert.Throws<ArgumentException>(() => Measurement.Parse(["--measure", value]));
}
