using MiliDesk.Core;
using MiliDesk.Infrastructure;
namespace MiliDesk.Tests;

public sealed class Friends
{
    [Fact]
    public async Task LegacyScoresAndIndividualKeys()
    {
        using var db = new Store(":memory:");
        Preferences prefs = new();
        var f = prefs.Family;
        f.Adopt(1, "B", default, 0); f.Adopt(2, "C", default, 0); f.Invite(2);
        f.Bonds[12] = 70; f.Bonds[1] = 17;
        await db.SaveAsync(new Care { Bond = 61 }, prefs);
        var (original, old) = db.Restore(new Clock());
        f = old.Family;
        Assert.Equal(70, f.Bond(2, 1)); Assert.Equal(17, f.Bond(1));
        int clone = f.AdoptAnother(0, "D", default, 2)!.Value;
        var copy = f.Switch(clone, original, old, 5); copy.Bond = 5;
        Assert.Equal("101", f.Key);
        f.Connect(2, 1, false, false, DateTimeOffset.UtcNow);
        await db.SaveAsync(copy, old);
        var (returned, after) = db.Restore(new Clock());
        Assert.Equal(5, returned.Bond); var g = after.Family;
        Assert.Equal(0, g.Kind(clone)); Assert.Equal(71, g.Bond(1, 2)); Assert.Equal(61, g.Others[0].Pet.Bond);
        Assert.Equal(5, returned.Home.PaidRounds);
        Assert.Equal(2, Assert.Single(g.Outside));
        g.Switch(0, returned, after, 5); Assert.Equal("1", g.Key);
    }
    [Fact]
    public void NoPairCollisions()
    {
        Assert.Equal(Family.Pair(1, 112), Family.Pair(112, 1));
        Assert.NotEqual(Family.Pair(1, 112), Family.Pair(11, 12));
        Assert.Equal(5, Enumerable.Range(0, 101).Select(i => Family.Level(i, true)).Distinct().Count());
    }
    [Fact]
    public void OneParticipantOneToy()
    {
        var f = new Family(); f.Adopt(1, "b", default, 0); f.Adopt(2, "c", default, 0);
        var g = new Gathering();
        int[] ids = [0, 1, 2];
        for (int j = 0; j < 3; j++) g.Begin(f, ids, 0, default, true, false);
        Assert.Equal(0, Assert.Single(f.Encounters).ToyOwner);
        Assert.Equal(0, g.Owner);
        var pair = g.Begin(f, ids, 35, default, false, false)!;
        Assert.Equal((1, 2), (pair.A, pair.B));
        g.Stop(); Assert.Null(g.Owner); Assert.Null(g.Participants);
        Assert.Equal(Interaction.Dispute, f.Connect(1, 0, false, false, default).Kind);
        Assert.Equal(Interaction.Gift, f.Connect(0, 1, false, false, default).Kind);
    }
    [Fact]
    public void OldScoreCannotPointAtStranger()
    {
        var f = new Family(); f.Bonds[15] = 32; Assert.Throws<InvalidDataException>(f.Upgrade);
        Assert.Throws<ArgumentException>(() => f.Connect(0, 0, true, false, default));
    }
}
