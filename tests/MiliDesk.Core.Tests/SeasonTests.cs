using MiliDesk.Core;
namespace MiliDesk.Tests;

public class SeasonTests
{
    [Theory]
    [InlineData(1, Season.Winter)]
    [InlineData(3, Season.Spring)]
    [InlineData(7, Season.Summer)]
    [InlineData(9, Season.Autumn)]
    public void Calendar(int month, Season season)
    {
        Landscape p = new();
        var when = new DateTimeOffset(2026, month, 14, 22, 0, 0, TimeSpan.Zero);
        Assert.Equal(season, p.Resolve(when, null, null, null));
        Assert.Equal(Effect.Moon, Landscape.Pick(season, 22, 3, null));
        p.Scene = Season.Puddle;
        Assert.Equal(Season.Puddle, p.Resolve(when, null, null, null));
    }
    [Fact]
    public void NoLocationAndStaleRain()
    {
        Landscape p = new();
        City city = new("Demo", 0, 0, "UTC");
        var when = new DateTimeOffset(2026, 5, 1, 12, 0, 0, TimeSpan.Zero);
        Weather w = new(city, new(2026, 5, 1), 0, 0, 85, null, when);
        Assert.Equal(Season.Rain, p.Resolve(when, w, city, w.Date));
        Assert.Equal(Season.Puddle, p.Resolve(when.AddMinutes(13), w, city, w.Date));
        Assert.Equal(Season.Spring, p.Resolve(when, w, null, null));
        Assert.Equal(Season.Spring, p.Resolve(when.AddHours(3), w, city, w.Date));
        Assert.Equal(Season.Spring, p.Resolve(when, w, city, w.Date.AddDays(1)));
    }
    [Fact]
    public void HolidaySwitch()
    {
        Landscape p = new(); var day = new DateOnly(2024, 2, 10);
        Assert.Equal(Effect.Lantern, p.Holiday(day)); Assert.Null(p.Holiday(day.AddDays(1)));
        Assert.Equal(Effect.Cake, p.Holiday(new(2024, 9, 17)));
        Assert.Equal(Effect.Pumpkin, p.Holiday(new(2024, 10, 31)));
        Assert.Equal(Effect.Stocking, p.Holiday(new(2024, 12, 25)));
        p.Calendar[day] = Effect.Cake; Assert.Equal(Effect.Cake, p.Holiday(day));
        p.Holidays = false; Assert.Null(p.Holiday(day));
    }
}
