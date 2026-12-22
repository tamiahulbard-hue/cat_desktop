using System.Buffers.Binary;
using MiliDesk.Core;
namespace MiliDesk.Tests;

public class ReleaseTests
{
    [Fact]
    public void InterfaceArt()
    {
        var studio = Path.GetFullPath(Path.Combine(ArtTests.Cats, "../../studio"));
        void Check(string file, int x, int y)
        {
            byte[] png = File.ReadAllBytes(Path.Combine(studio, file + ".png"));
            Assert.Equal(x, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16, 4)));
            Assert.Equal(y, BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20, 4)));
        }
        for (int i = 0; i < 6; i++)
        {
            Check("portrait" + i, 96, 96); Check("toy" + i, 32, 32);
            foreach (var t in new[] { "day", "night", "rain" }) Check(i == 0 ? t : $"room{i}{t}", 192, 116);
        }
        for (int i = 0; i < 7; i++) Check("nav" + i, 24, 24);
        for (int i = 0; i <= 10; i++) Check("item" + i, 40, 40);
        Check("cake", 48, 48);
    }
    [Fact]
    public void EmptyDayAndRecordedZero()
    {
        var c = new Care(); DateOnly day = new(2026, 4, 1);
        Assert.Null(c.Highlights(day).Yesterday);
        c.Journal.Visit(day.AddDays(-1)); Assert.Equal(0, c.Highlights(day).Yesterday);
        Assert.Contains("0 focus minutes", c.Journal.Pages.Values.Single().Entry("Mili", true));
        Assert.False(c.ShareStats);
    }
    [Fact]
    public void IdlePlayAndWandCancel()
    {
        var s = new ScreenInfo(new(0, 0, 1200, 900), new(0, 0, 1200, 860), 1, "demo");
        var d = new Desktop([s], null, 0, 0, 120);
        var e = new PetEngine(new Seeded(7)); var c = new Care { Temper = Temper.Playful };
        var m = new Motion(500, 860) { Wait = 0 };
        bool seen = false;
        for (int j = 0; j < 60 * 180; j++)
        {
            m = e.Step(m, new(Needs: c), d);
            if (m.Scene != null)
            {
                seen = true;
                var w = e.Step(m, new(Needs: c, Wand: true), d);
                Assert.Null(w.Scene);
                break;
            }
        }
        Assert.True(seen);
    }
    [Fact]
    public void FriendshipIsPairSpecific()
    {
        var f = new Family();
        Assert.True(f.Adopt(1, "兔", new(2026, 1, 1), 0));
        Assert.True(f.Adopt(2, "猫", new(2026, 1, 1), 0));
        Assert.Equal(("reel", "spar"), f.Meet(1, true, false));
        Assert.Equal(("doze", "curl"), f.Meet(1, false, true));
        Assert.Equal(0, f.Bond(2)); Assert.Equal(2, f.Bond(1));
        f.Switch(1, new(), new(), 0);
        Assert.Equal(2, f.Bond(0)); Assert.Equal(0, f.Bond(2));
    }
}
