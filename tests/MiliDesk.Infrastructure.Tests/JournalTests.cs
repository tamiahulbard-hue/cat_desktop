using MiliDesk.Core;
using MiliDesk.Infrastructure;
namespace MiliDesk.Tests;

public class JournalTests
{
    [Fact]
    public void VisitsAndGifts()
    {
        var c = new Care { Bond = 80 }; var d = new DateOnly(2026, 5, 1);
        Assert.NotNull(c.CheckGift(d)); Assert.Null(c.CheckGift(d));
        for (int i = 0; i < 100; i++) { c.Journal.Visit(d.AddDays(i)); c.Journal.Visit(d.AddDays(i)); }
        Assert.Equal(100, c.Journal.Pages.Count); Assert.Contains("相伴百日", c.Journal.Badges.Keys);
        Assert.True(c.Journal.Level > 1); Assert.Equal("依赖", c.Relationship);
    }
    [Fact]
    public void MidnightAndHoliday()
    {
        var c = new Care(); var t = new DateTimeOffset(2026, 12, 24, 23, 59, 0, TimeSpan.FromHours(8));
        c.Journal.Record("play", t); c.Journal.Record("play", t.AddMinutes(1));
        Assert.Equal(2, c.Journal.Pages.Count);
        Assert.Null(c.CheckGift(new(2026, 12, 24)));
        Assert.NotNull(c.CheckGift(new(2026, 12, 25))); Assert.Contains("节日惊喜", c.Journal.Badges.Keys);
        Assert.Null(c.CheckGift(new(2026, 12, 25)));
    }
    [Fact]
    public async Task DiarySurvivesRestart()
    {
        var time = new FakeClock(); var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        using (var store = new Store(path))
        {
            var (cat, p) = store.Restore(time);
            cat.Journal.Record("focus", time.UtcNow, 25);
            cat.Stroke(time.UtcNow); cat.Stroke(time.UtcNow);
            await store.SaveAsync(cat, p);
        }
        using (var store = new Store(path))
        {
            var (cat, _) = store.Restore(time);
            var page = Assert.Single(cat.Journal.Pages.Values);
            Assert.Contains("25 分钟", page.Entry("米粒")); Assert.Equal(1, page.Stroke);
        }
        File.Delete(path);
    }
}
