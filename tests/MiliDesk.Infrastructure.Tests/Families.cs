using MiliDesk.Core;
using MiliDesk.Infrastructure;
namespace MiliDesk.Tests;

public class Families
{
    [Fact]
    public async Task RoundTrip()
    {
        using var db = new Store(":memory:");
        var p = new Preferences { Name = "旧伙伴" }; var f = p.Family;
        var orig = new Care { Bond = 77 }; orig.Journal.Visit(new(2026, 1, 1));
        for (int i = 1; i <= 3; i++) Assert.True(f.Adopt(i, Family.Names[i], new(2026, 1, 2), 3));
        Assert.True(f.Invite(1) && f.Invite(2)); Assert.False(f.Invite(3));
        f.Meet(1, false, false);
        var next = f.Switch(1, orig, p, 4);
        Assert.Equal(4, next.Home.PaidRounds); Assert.Equal(1, f.Bond(0));
        await db.SaveAsync(next, p);
        (next, p) = db.Restore(new Clock());
        Assert.Equal("雪团", p.Name); Assert.Equal(2, p.Family.Outside.Count);
        var old = p.Family.Switch(0, next, p, 6); Assert.Equal("旧伙伴", p.Name);
        Assert.Equal(77, old.Bond); Assert.Single(old.Journal.Pages); Assert.Empty(next.Journal.Pages);
    }
    [Fact]
    public void AllLooks()
    {
        string path = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../assets"));
        var basis = ActionSet.Load(Path.Combine(path, "cats/mili/actions.json"));
        for (int j = 2; j < Family.Names.Length; j++)
        {
            var pack = ResourcePack.Read(File.ReadAllBytes(Path.Combine(path, $"workshop/friend{j}.milipack")), basis);
            Assert.Equal(j < 6 ? 82 : 38, pack.Poses.Count); Assert.Equal(Family.Names[j], pack.Info.Name);
        }
    }
}
