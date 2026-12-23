using MiliDesk.Windows;
namespace MiliDesk.Tests;

public class Desktop
{
    [Fact]
    public void ProbeReflectsLockAndRelease()
    {
        var probe = new Probe { Locked = true };
        var locked = probe.Sample();
        Assert.True(locked.Locked);
        Assert.NotEmpty(locked.Screens);
        probe.Locked = false;
        Assert.False(probe.Sample().Locked);
        Assert.False(Native.IsWindowVisible(0));
    }
    [Fact] public void Win32PointLayout() => Assert.Equal(8, System.Runtime.InteropServices.Marshal.SizeOf<Native.Point>());
}
