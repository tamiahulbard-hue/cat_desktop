using MiliDesk.Core;
namespace MiliDesk.Tests;

public class HouseTests
{
    [Fact]
    public void WalletNeverDuplicates()
    {
        var h = new House(); var day = new DateOnly(2026, 5, 2);
        Assert.Equal(5, h.Reward(day, 2)); Assert.Equal(0, h.Reward(day, 2));
        Assert.True(h.Equip(10)); Assert.Equal(2, h.Fish); Assert.True(h.Equip(10));
        Assert.False(h.Equip(11)); Assert.False(h.Equip(-1)); Assert.Equal(2, h.Fish);
        Assert.Equal(1, h.Reward(day.AddDays(1), 2));
    }
    [Fact]
    public void WardrobeAndRoomAreComplete()
    {
        var root = Path.Combine(ArtTests.Cats, "../../studio");
        foreach (var f in new[] { "day", "night", "rain", "bed0", "bed1", "bed2" }.Concat(Enumerable.Range(1, 8).Select(i => "wear" + i)))
            Assert.True(File.Exists(Path.Combine(root, f + ".png")), f);
    }
}
