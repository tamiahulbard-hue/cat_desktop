namespace MiliDesk.Core;

public sealed partial class Preferences
{
    public WorkDay Work { get; set; } = new();
}
public sealed class WorkDay
{
    public string Note { get; set; } = "";
    public bool Working { get; set; }
    public int Goal { get; set; } = 50;
    public DateTimeOffset? Timer { get; set; }
    public void CheckTimer(Planner plan, DateTimeOffset now, DateTimeOffset tomorrow)
    {
        if (Timer is not { } end || end > now) return;
        Timer = null;
        plan.Queue.Push(new("countdown" + end.UtcTicks, 2, "倒计时结束", tomorrow));
    }
}
public record Summary(int Days, int Meals, int Pats, int Focus, int Trips)
{
    public string Text(bool en) => Days == 0 && Trips == 0 ? (en ? "No records for this period" : "这段时间暂无记录") :
        en ? $"{Days} days together, {Meals} meals, {Pats} pats, {Focus} focus minutes, {Trips} trips." :
        $"相伴 {Days} 天，吃了 {Meals} 顿点心，摸头 {Pats} 次，一起专注 {Focus} 分钟，完成 {Trips} 次旅行。";
    public static Summary For(Care pet, int id, Expeditions trips, DateOnly start, DateOnly until, TimeZoneInfo zone)
    {
        bool InRange(DateOnly d) => d >= start && d < until;
        var pages = pet.Journal.Pages.Where(p => InRange(p.Key)).Select(p => p.Value).ToArray();
        int count = trips.Cards.Count(c => c.Trip.Members.Contains(id) && InRange(DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(c.Time, zone).DateTime)));
        return new(pages.Length, pages.Sum(d => d.Feed), pages.Sum(d => d.Stroke), pages.Sum(d => d.Minutes), count);
    }
}

public sealed class VoiceGate
{
    public bool Enabled { get; private set; }
    public bool Holding { get; private set; }
    int ticket;
    public void Allow(bool enabled) { Cancel(); Enabled = enabled; }
    public void Cancel() { Holding = false; ticket++; }
    public bool Press(bool active)
    {
        if (!Enabled || Holding || !active) return false;
        ticket++; Holding = true; return true;
    }
    public int Release() { if (!Holding) return -1; Holding = false; return ticket; }
    public bool Accept(int token) => Enabled && !Holding && token == ticket;
}
