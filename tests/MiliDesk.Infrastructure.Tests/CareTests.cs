using MiliDesk.Core;
using MiliDesk.Infrastructure;
namespace MiliDesk.Tests;

public class CareTests
{
    sealed class Time : IClock
    {
        public DateTimeOffset UtcNow { get; set; } = new(2026, 1, 1, 18, 0, 0, TimeSpan.Zero);
        public TimeZoneInfo Zone => TimeZoneInfo.Utc;
        public double Seconds => 0;
    }
    [Fact]
    public async Task T07_Offline()
    {
        string path = Path.GetTempFileName();
        var time = new Time();
        using (var db = new Store(path)) { var (cat, p) = db.Restore(time); await db.SaveAsync(cat, p); }
        time.UtcNow = time.UtcNow.AddDays(3);
        using (var db = new Store(path))
        {
            var (cat, p) = db.Restore(time);
            Assert.Equal(56, cat.Food, 6);
            Assert.Equal(56, db.Restore(time).Item1.Food, 6);
            time.UtcNow = time.UtcNow.AddHours(-2);
            Assert.Equal(56, db.Restore(time).Item1.Food, 6);
            cat.Feed(); await db.SaveAsync(cat, p, "eat");
        }
        using (var db = new Store(path)) Assert.Equal(78, db.Restore(time).Item1.Food, 6);
        File.Delete(path);
        foreach (var backup in Directory.GetFiles(Path.GetDirectoryName(path)!, Path.GetFileName(path) + ".*.bak")) File.Delete(backup);
    }
    [Fact]
    public void NightAndReward()
    {
        var c = new Care { Last = new Time().UtcNow.AddHours(5) };
        c.Advance(c.Last.AddHours(2), new(), TimeZoneInfo.Utc);
        Assert.Equal(76.25, c.Food, 6);
        c.Stroke(c.Last); c.Stroke(c.Last.AddSeconds(29)); Assert.Equal(76.75, c.Mood, 6);
        Assert.True(c.Feed()); Assert.False(c.Feed());
    }
}
