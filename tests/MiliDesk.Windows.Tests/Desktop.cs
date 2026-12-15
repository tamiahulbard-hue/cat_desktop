using MiliDesk.Windows;
namespace MiliDesk.Tests;

public class Desktop
{
    [Fact] public void Win32PointLayout() => Assert.Equal(8, System.Runtime.InteropServices.Marshal.SizeOf<Native.Point>());
}
