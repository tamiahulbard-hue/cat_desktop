using System.Text.Json;
namespace MiliDesk.Core;

public record Story(int Id, string Title, string En, string Prop, string[] Lead, string[] Guest, string Condition, int Seconds, int CooldownHours, string Fallback)
{
    public static Story[] Load(string path) => JsonSerializer.Deserialize<Story[]>(File.ReadAllText(path), JsonSerializerOptions.Web) ?? [];
    public bool Available(int count, ISet<string> actions, ISet<string> props) => count >= (Guest.Length == 0 ? 1 : 2) &&
        Id is >= 1 and <= 30 && Seconds is > 0 and <= 10 && CooldownHours >= 24 && Lead.Length is >= 1 and <= 6 &&
        (Guest.Length == 0 || Guest.Length == Lead.Length) && Lead.Concat(Guest).Append(Fallback).All(actions.Contains) && props.Contains(Prop);
    // Offsets use a 48-unit actor. The desktop and GIF both anchor to the floor.
    public (string Sprite, double Right, double Up) PropAt(double seconds)
    {
        double t = Math.Clamp(seconds / Seconds, 0, 1);
        double wave = Math.Sin(t * Math.Tau);
        double arc = Math.Sin(t * Math.PI);
        double drop = Math.Max(0, 1 - t * 6) * 24;
        (double x, double y) = Condition switch
        {
            "yarn" or "relay" => (16 * Math.Cos(3 * Math.PI * t), Math.Abs(5 * Math.Sin(6 * Math.PI * t))),
            "fed" or "cake" => (8 * wave, 0),
            "dispute" or "return" => (-12 + 24 * Math.Clamp(2 * t - .5, 0, 1), arc * 4),
            "spring" => (0, 4 * t),
            "butterfly" => (-13 + 20 * wave, 17 + 9 * Math.Sin(3 * Math.PI * t)),
            "glow" or "dream" => (-22 + 14 * wave, 31 + 6 * Math.Cos(2 * Math.Tau * t)),
            "stars" or "lantern" => (-8 + 7 * wave, 25 + 10 * arc),
            "rain" => (3 * wave, 34 + 2 * arc),
            "leaf" => (-26 * Math.Min(1, t * 3) + 26 * Math.Max(0, 3 * t - 2), 30 + 9 * Math.Max(0, 1 - t * 3) - 30 * Math.Max(0, 3 * t - 2)),
            "snow" => (-21 + 15 * wave, 3 - 3 * Math.Cos(t * Math.Tau)),
            "puddle" or "dry" or "idle" => (0, 0),
            _ => (0, drop)
        };
        var frame = Prop.StartsWith("fx", StringComparison.Ordinal)
            ? Prop[..^1] + ((Prop[^1] - '0' + (int)(t * Seconds * 5)) % 4) : Prop;
        return (frame, x, y);
    }
    public double PoseMilliseconds(double elapsed)
    {
        double length = (double)Seconds / Lead.Length;
        return Math.Max(0, elapsed) % length * 1000;
    }
    public (string Lead, string? Guest) At(double elapsed)
    {
        var i = Math.Clamp((int)(elapsed * Lead.Length / Seconds), 0, Lead.Length - 1);
        return (Lead[i], Guest.Length == 0 ? null : Guest[i]);
    }
}
public record ShowRecord(Guid Id, int StoryId, int Lead, int? Guest, DateTimeOffset Utc, int Seed);
public sealed partial class Preferences
{
    public Theatre Theatre { get; set; } = new();
}
public sealed class Theatre
{
    public bool Enabled { get; set; } = true;
    public bool Dreams { get; set; }
    public List<ShowRecord> Album { get; set; } = [];
    public bool CanShow(Story story, DateTimeOffset utc)
        => Enabled && Album.Count(e => e.Utc > utc.AddHours(-1)) < 2 && !Album.Any(e => e.StoryId == story.Id && e.Utc > utc.AddHours(-story.CooldownHours));
    public bool Finish(ShowRecord record, Story story, bool preview = false)
    {
        if (preview || record.StoryId != story.Id || Album.Any(r => r.Id == record.Id) || !CanShow(story, record.Utc)) return false;
        Album.Add(record);
        if (Album.Count > 120) Album.RemoveAt(0); return true;
    }
}

public sealed class Performance(Story story, ShowRecord record, double started)
{
    public Story Story => story;
    public ShowRecord Record => record;
    public double Age(double now) => Math.Max(0, now - started);
    public bool Stopped { get; private set; }
    public bool Advance(double now, bool blocked, Theatre history)
    {
        if (Stopped) return false;
        if (!blocked && Age(now) < story.Seconds) return true;
        Stopped = true;
        if (!blocked && Age(now) < story.Seconds + 1) history.Finish(record, story);
        return false;
    }
}
