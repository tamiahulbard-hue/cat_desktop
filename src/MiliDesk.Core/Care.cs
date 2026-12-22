namespace MiliDesk.Core;

public sealed partial class Preferences
{
    public string Name { get; set; } = "米粒";
    public int Size { get; set; } = 3;
    public TimeOnly Bed { get; set; } = new(23, 30);
    public TimeOnly Rise { get; set; } = new(7, 30);
    public bool Mute { get; set; }
    public bool HideFullscreen { get; set; } = true;
    public bool Quiet { get; set; }
    public bool Still { get; set; }
    public bool Climb { get; set; } = true;
    public bool Large { get; set; }
    public bool First { get; set; } = true;
    public DateTimeOffset AwakeUntil { get; set; }
    public bool Sleeping(DateTimeOffset utc, TimeZoneInfo zone) => utc >= AwakeUntil && Schedule.Asleep(TimeOnly.FromDateTime(TimeZoneInfo.ConvertTime(utc, zone).DateTime), Bed, Rise);
}
public sealed partial class Care
{
    public double Food { get; set; } = 80;
    public double Mood { get; set; } = 75;
    public bool Hungry { get; set; }
    public DateTimeOffset Last { get; set; }
    public DateTimeOffset StrokeTime { get; set; }
    public double? X { get; set; }
    public double Y { get; set; }
    public string? Monitor { get; set; }
    public void Advance(DateTimeOffset now, Preferences p, TimeZoneInfo zone, double? liveSeconds = null)
    {
        if (Last == default) { Last = now; return; }
        double seconds = liveSeconds ?? (now - Last).TotalSeconds;
        seconds = Math.Clamp(seconds, 0, 8 * 3600);
        double hours = 0; double sleeping = 0; Boredom = Math.Min(100, Boredom + seconds / 25);
        while (seconds > 0)
        {
            double part = Math.Min(60, seconds);
            bool asleep = p.Sleeping(now.AddSeconds(-seconds + part / 2), zone);
            if (asleep) sleeping += part / 3600;
            hours += part / 3600 * (asleep ? .5 : 1);
            seconds -= part;
        }
        Energy = Math.Clamp(Energy + sleeping * 15 - (hours - .5 * sleeping) * 4, 0, 100);
        Last = now;
        Food = Math.Max(0, Food - hours * 3); Mood = Math.Max(0, Mood - hours);
        if (Food < 25) Hungry = true;
    }
    public bool Feed()
    {
        if (Food >= 90) return false;
        Food = Math.Min(100, Food + 22); Mood = Math.Min(100, Mood + 3);
        if (Food >= 35) Hungry = false;
        return true;
    }
    public void Stroke(DateTimeOffset now)
    {
        if ((now - StrokeTime).TotalSeconds < 30) return;
        if (Habits.Enabled) Habits.Pats = Math.Min(100, Habits.Pats + 1);
        Loneliness -= 15; Excitement += 6;
        Journal.Record("pet", now.ToLocalTime());
        Bond = Math.Min(100, Bond + 1); Boredom = 0; StrokeTime = now; Mood = Math.Min(100, Mood + 3);
    }
}
public interface IPetStore
{
    Task SaveAsync(Care care, Preferences settings, string? action = null);
    (Care, Preferences) Restore(IClock clock);
}
