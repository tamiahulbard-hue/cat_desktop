using MiliDesk.Core;
using MiliDesk.Infrastructure;
namespace MiliDesk.Tests;

public class ProfileTests
{
    [Fact]
    public void RoundTripRetainsIdentity()
    {
        var dir = Directory.CreateTempSubdirectory(); var store = new ProfileStore(dir.FullName);
        try
        {
            var p = store.Load(); var first = Assert.Single(p.Pets);
            Assert.True(p.Change(1, 0)); Assert.NotEqual(first.Id, p.Pets[1].Id);
            store.Save(p); Assert.True(p.Rest(0)); store.Save(p);
            Assert.True(File.Exists(store.FilePath + ".bak"));
            Assert.Equal(first.Id, Assert.Single(store.Load().Resting).Id);
        }
        finally { foreach (var f in dir.GetFiles()) f.Delete(); dir.Delete(); }
    }
    public static IEnumerable<object[]> Kinds() => Enumerable.Range(0, 12).Select(k => new object[] { k });
    [Theory]
    [MemberData(nameof(Kinds))]
    public void CheckFrames(int kind)
    {
        using var atlas = new Atlas(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../")), kind);
        foreach (string name in new[] { "idle", "walk", "pet", "lift", "fall", "climb", "jump", "eat", "sleep" }) Assert.True(atlas.Clips.ContainsKey(name), name);
        foreach (var c in atlas.Clips.Values)
        {
            Assert.NotEmpty(c.Frames); Assert.Equal(c.DurationMs.Length, c.Frames.Length); Assert.Equal(c.Heads.Length, c.Frames.Length);
            for (int j = 0; j < c.Frames.Length; j++)
            {
                Assert.InRange(c.DurationMs[j], 25, 3000);
                using var f = atlas.Read(c.Frames[j]); var h = new byte[24]; f.ReadExactly(h);
                Assert.Equal(96, h[19]); Assert.Equal(96, h[23]); Assert.Equal(137, h[0]);
            }
        }
    }
}
