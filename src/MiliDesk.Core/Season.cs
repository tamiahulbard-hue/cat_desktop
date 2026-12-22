namespace MiliDesk.Core;

public enum Season { Automatic, Spring, Summer, Autumn, Winter, Rain, Puddle }
public enum Effect { Sprout, Butterfly, Sun, Moon, Glow, Leaf, Snow, Umbrella, Puddle, Lantern, Cake, Pumpkin, Stocking, Print }
public sealed partial class Preferences
{
    public Landscape Landscape { get; set; } = new();
}
public sealed class Landscape
{
    public bool Enabled { get; set; }
    public Season Scene { get; set; }
    public bool Lite { get; set; }
    public bool Holidays { get; set; } = true;
    public Dictionary<DateOnly, Effect> Calendar { get; set; } = [];
    public Effect? Holiday(DateOnly date)
    {
        if (!Holidays) return null;
        if (Calendar != null && Calendar.TryGetValue(date, out var custom) && custom is >= Effect.Lantern and <= Effect.Stocking) return custom;
        if (date.Month == 12 && date.Day == 25) return Effect.Stocking;
        if (date.Month == 10 && date.Day == 31) return Effect.Pumpkin;
        var lunar = new System.Globalization.ChineseLunisolarCalendar();
        var d = date.ToDateTime(TimeOnly.MinValue);
        if (d < lunar.MinSupportedDateTime || d > lunar.MaxSupportedDateTime) return null;
        int leap = lunar.GetLeapMonth(lunar.GetYear(d));
        int month = lunar.GetMonth(d);
        if (month == leap) return null;
        if (leap > 0 && month > leap) month--;
        return (month, lunar.GetDayOfMonth(d)) switch { (1, 1) => Effect.Lantern, (8, 15) => Effect.Cake, _ => null };
    }
    public static Season Local(int month) => month switch { >= 3 and <= 5 => Season.Spring, >= 6 and <= 8 => Season.Summer, >= 9 and <= 11 => Season.Autumn, _ => Season.Winter };
    public Season Resolve(DateTimeOffset local, Weather? cache, City? chosen, DateOnly? cityDate)
    {
        if (Scene != Season.Automatic && Enum.IsDefined(Scene)) return Scene;
        if (cache != null && chosen == cache.City && cache.Date == cityDate && cache.Updated <= local && (local - cache.Updated).TotalHours < 3 && cache.Rain >= 60)
            return local.Minute % 15 < 12 ? Season.Rain : Season.Puddle;
        return Local(local.Month);
    }
    public static Effect Pick(Season scene, int hour, int beat, Effect? holiday)
    {
        if (holiday is { } festive && beat % 3 == 0) return festive;
        if (beat % 4 == 3 && scene is not (Season.Rain or Season.Puddle)) return hour < 6 || hour >= 19 ? Effect.Moon : Effect.Sun;
        return scene switch
        {
            Season.Spring => beat % 2 == 0 ? Effect.Sprout : Effect.Butterfly,
            Season.Autumn => Effect.Leaf,
            Season.Winter => Effect.Snow,
            Season.Rain => Effect.Umbrella,
            Season.Puddle => Effect.Puddle,
            _ => hour >= 18 || hour < 6 ? Effect.Glow : Effect.Butterfly
        };
    }
    public static string? Response(Effect fx, int beat) => fx switch
    {
        Effect.Glow or Effect.Butterfly => "chase",
        Effect.Leaf => "pounce",
        Effect.Umbrella => "shade",
        Effect.Puddle => beat % 2 == 0 ? "sidestep" : "shake",
        Effect.Sprout => "sniff",
        Effect.Snow => "curious",
        _ => "wave"
    };
}
