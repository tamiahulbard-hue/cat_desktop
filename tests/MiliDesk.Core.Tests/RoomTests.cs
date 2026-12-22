using MiliDesk.Core;
namespace MiliDesk.Tests;

public class RoomTests
{
    [Fact]
    public void Move()
    {
        House h = new() { Fish = 3 }; Assert.True(h.Place(4, -8, 400));
        Assert.Equal(new Position(0, 76), h.Rooms[0][4]);
        Assert.True(h.Place(4, 2, 3)); Assert.False(h.Place(6, 10, 10));
        h.Room = 1; Assert.True(h.Place(4, 23, 30)); Assert.Equal(2, h.Rooms[0][4].X);
        Assert.Equal(0, h.Fish); Assert.False(h.Place(4, double.NaN, 1));
    }
    [Fact]
    public void Anniversary()
    {
        var h = new House(); h.Grow(25); h.Grow(25); Assert.Equal(1, h.Water);
        h.Remember(6); Assert.Empty(h.Cards); h.Remember(7); h.Remember(100); Assert.Equal(3, h.Cards.Count);
        DateOnly day = new(2026, 1, 1);
        Assert.False(h.Celebrate(day, day)); Assert.True(h.Celebrate(day, day.AddYears(1))); Assert.False(h.Celebrate(day, day.AddYears(1)));
    }
}
