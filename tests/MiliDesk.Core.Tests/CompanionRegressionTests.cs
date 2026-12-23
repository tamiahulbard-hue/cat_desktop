using MiliDesk.Core;
namespace MiliDesk.Tests;

public class CompanionRegressionTests
{
    readonly Desktop desk = new([new(new(0,0,1600,900),new(0,0,1600,860),1,"primary"),
      new(new(-1250,0,0,900),new(-1250,0,0,860),1.5,"secondary")], null, 10, 10, 0);
    [Fact]
    public void OutlyingPetDoesNotBlockOtherPair()
    {
        Participant a = new(new(), new(-200, 860)), b = new(new(), new(280, 860)), c = new(new(), new(530, 860));
        Meeting group = new();
        var steps = group.Update([a, b, c], desk, 3, 16, true);
        Assert.Equal(2, steps.Count); Assert.DoesNotContain(a.Pet.Id, steps.Keys);
        Assert.Contains(b.Pet.Id, steps.Keys); Assert.Contains(c.Pet.Id, steps.Keys);
    }
    [Fact]
    public void RespectRestingAndManualInteractions()
    {
        Participant a = new(new(), new(380, 860)), b = new(new(), new(640, 860));
        var between = new Participant(new(), new(470, 860), true);
        Meeting group = new();
        Assert.Empty(group.Update([a, b, between], desk, 3, 16, true));
        Assert.Empty(group.Update([a, b with { State = new(640, 860) { Hold = .5, Pose = "wave" } }], desk, 3, 19, true));
        Assert.Equal(2, group.Update([a, b], desk, 3, 22, true).Count);
    }
    [Fact]
    public void SwitchingKeepsFoodCooldownPerIndividual()
    {
        Profile p = new(); var first = p.Pets[0]; first.Food = 22;
        Assert.Equal("meal", first.Feeding.Offer(first, 30));
        p.Change(0, 1); var second = p.Pets[0];
        Assert.Equal("meal", second.Feeding.Offer(second, 31));
        p.Change(0, 0); Assert.Same(first, p.Pets[0]);
        Assert.Null(first.Feeding.Offer(first, 32)); Assert.Equal(44, first.Food);
        Assert.Equal("meal", first.Feeding.Offer(first, 35));
    }
    [Fact]
    public void DreamPlaysBeforeReturningToSleep()
    {
        Motion state = new(450, 860) { Sleeping = true, Pose = "sleep", Age = 10.2 };
        var engine = new PetEngine(new Seeded(7));
        for (int i = 0; i < 55; i++)
        {
            state = engine.Step(state, new(Night: true), desk);
            Assert.Equal("dream", state.Pose);
        }
        for (int i = 0; i < 8; i++) state = engine.Step(state, new(Night: true), desk);
        Assert.Equal("sleep", state.Pose);
    }
    [Fact]
    public void SameKindRequiresExplicitInviteForReplacement()
    {
        Profile p = new();
        var original = p.Pets[0]; original.Name = "南瓜";
        Assert.False(p.Change(0, 0));
        Assert.True(p.Change(1, 0)); var other = p.Pets[1];
        Assert.True(p.Rest(1)); Assert.False(p.Change(0, 0));
        Assert.Same(original, p.Pets[0]); Assert.True(p.Invite(0, other.Id));
        Assert.Same(other, p.Pets[0]); Assert.Equal("南瓜", Assert.Single(p.Resting).Name);
    }
}
