using MiliDesk.Core;
namespace MiliDesk.Tests;

public class GamesTests
{
    [Theory]
    [InlineData(Game.Fishing)]
    [InlineData(Game.Catch)]
    [InlineData(Game.Jump)]
    [InlineData(Game.Hide)]
    public void Play(Game type)
    {
        var round = new GameRound(type, new Seeded(29)); House home = new();
        double next = 0;
        round.Pause(true); round.Tick(25); round.Press(1); Assert.Equal(0, round.Time); round.Pause(false);
        for (int n = 0; n < 2710; n++)
        {
            if (type == Game.Catch) round.AimAt(round.FishX);
            if (type == Game.Fishing && round.Bite) round.Press();
            if (type == Game.Hide && !round.Hint) round.Press(round.Slot);
            if (type == Game.Jump && round.Time >= next)
            {
                round.Press(); round.AimAt(GameRound.Ledges[round.Platform + 1].X); next = round.Time + 1;
            }
            round.Tick(1d / 60);
        }
        Assert.True(round.Finished); Assert.True(round.Won, $"{round.Points}"); Assert.True(home.Pay(round)); Assert.False(home.Pay(round));
        Assert.Equal(6, home.Fish);
        round = new(type, new Seeded(31)); round.Quit(); round.Tick(120); Assert.False(home.Pay(round));
    }
    [Fact]
    public void LowFrameRate()
    {
        var a = new GameRound(Game.Catch, new Seeded(0)); var b = new GameRound(Game.Catch, new Seeded(0));
        for (int i = 0; i < 1800; i++) a.Tick(1d / 60);
        for (int i = 0; i < 120; i++) b.Tick(.25);
        Assert.Equal(a.Points, b.Points); Assert.Equal(a.FishY, b.FishY, 6);
        b.Tick(17); Assert.True(b.Finished);
    }
    [Fact]
    public void OneTreeAndOneWatering()
    {
        var grove = new Grove(); var pet = new Care(); var s = new Session("专注", 0, DateTimeOffset.UtcNow, null, true);
        for (int i = 0; i < 10; i++) grove.Plant(s, pet, TimeZoneInfo.Utc);
        Assert.Equal(25, pet.Journal.FocusMinutes); Assert.Single(grove.Trees); Assert.Equal(1, pet.Home.Water);
        Assert.False(grove.Plant(s with { Phase = "休息", Id = Guid.NewGuid() }, pet, TimeZoneInfo.Utc));
    }
}
