using MiliDesk.Core;

namespace MiliDesk.Tests;

public class TheatreTests
{
    static readonly string assets = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../assets"));
    static readonly Story[] catalog = Story.Load(Path.Combine(assets, "stories.json"));
    [Theory]
    [MemberData(nameof(Scripts))]
    public void Replay(int id)
    {
        var art = ActionSet.Load(Path.Combine(assets, "cats/mili/actions.json")).Keys.ToHashSet();
        var props = Directory.GetFiles(Path.Combine(assets, "studio"), "*.png").Select(p => Path.GetFileNameWithoutExtension(p)).ToHashSet();
        var s = Assert.Single(catalog, a => a.Id == id);
        Assert.True(s.Available(2, art, props));
        Assert.False(s.Available(2, art, new HashSet<string>()));
        Assert.False(s.Available(2, new HashSet<string>(), props));
        Assert.Equal(s.Guest.Length == 0, s.Available(1, art, props));
        var t = new Theatre();
        var r = new ShowRecord(Guid.NewGuid(), s.Id, 0, s.Guest.Length > 0 ? 1 : null, DateTimeOffset.UnixEpoch, 123);
        var p = new Performance(s, r, 0);
        Assert.True(p.Advance(1, false, t)); Assert.False(p.Advance(2, true, t));
        Assert.False(p.Advance(s.Seconds, false, t)); Assert.Empty(t.Album);
        Assert.False(t.Finish(r, s, true));
        p = new(s, r, 0);
        for (int i = 0; i < 60; i++)
        {
            Assert.True(p.Advance(i * .1, false, t));
            Assert.Contains(s.At(i * .1).Lead, art);
            var cue = s.PropAt(i * .1);
            Assert.Contains(cue.Sprite, props);
            Assert.InRange(cue.Right, -38, 26);
            Assert.InRange(cue.Up, 0, 42);
            Assert.InRange(s.PoseMilliseconds(i * .1), 0, s.Seconds * 1000d / s.Lead.Length);
        }
        Assert.False(p.Advance(s.Seconds, false, t)); Assert.Equal(r, Assert.Single(t.Album));
        Assert.False(t.CanShow(s, r.Utc.AddHours(23)));
        Assert.True(t.CanShow(s, r.Utc.AddHours(24)));
    }
    public static IEnumerable<object[]> Scripts() => Enumerable.Range(1, 30).Select(i => new object[] { i });
    [Fact]
    public void MaxTwoAndSkipResume()
    {
        Assert.Equal(30, catalog.Length);
        Theatre t = new(); var now = DateTimeOffset.UtcNow;
        for (int i = 1; i <= 3; i++) t.Finish(new(Guid.NewGuid(), i, 1, 2, now, i), catalog[i - 1]);
        Assert.Equal(2, t.Album.Count);
        var p = new Performance(catalog[3], new(Guid.NewGuid(), 4, 1, null, now.AddDays(2), 2), 20);
        Assert.False(p.Advance(120, false, t)); Assert.Equal(2, t.Album.Count);
    }
}
