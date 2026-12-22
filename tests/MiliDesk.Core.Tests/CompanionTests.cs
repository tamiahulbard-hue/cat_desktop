using MiliDesk.Core;
namespace MiliDesk.Tests;

public class CompanionTests
{
    [Fact]
    public void CrossYearNoInventedMemories()
    {
        Care c = new(); var p = new Preferences();
        c.Journal.Visit(new(2026, 12, 31)).Stroke = 5;
        c.Journal.Visit(new(2027, 1, 1));
        Summary Year(int y) => Summary.For(c, 0, p.Trips, new(y, 1, 1), new(y + 1, 1, 1), TimeZoneInfo.Utc);
        Assert.Equal(5, Year(2026).Pats); Assert.Equal(0, Year(2027).Pats);
        Assert.Contains("0 次", Year(2027).Text(false)); Assert.Contains("暂无记录", Year(2025).Text(false));
    }
    [Fact]
    public void RevocationAndFocusLoss()
    {
        VoiceGate gate = new();
        Assert.False(gate.Press(true)); gate.Allow(true); Assert.False(gate.Press(false));
        Assert.True(gate.Press(true)); var t = gate.Release(); Assert.True(gate.Accept(t));
        gate.Allow(false); Assert.False(gate.Accept(t));
        gate.Allow(true); gate.Press(true); gate.Cancel();
        Assert.False(gate.Holding); Assert.False(gate.Accept(gate.Release()));
    }
    [Fact]
    public void ScheduleStaysPrivate()
    {
        Planner p = new();
        var now = DateTimeOffset.UnixEpoch; var tomorrow = now.AddDays(1);
        p.Todos.Add(new(Guid.NewGuid(), "PRIVATE", now, Private: true));
        WorkDay w = new() { Timer = now, Note = "PRIVATE" };
        for (int i = 0; i < 3; i++) w.CheckTimer(p, now, tomorrow);
        Assert.Single(p.Queue.Pending);
        var result = p.Tick(now, false, tomorrow)!;
        Assert.DoesNotContain("PRIVATE", result.Text); Assert.Contains("倒计时", result.Text);
        Assert.Null(p.Tick(now, false, tomorrow));
    }
}
