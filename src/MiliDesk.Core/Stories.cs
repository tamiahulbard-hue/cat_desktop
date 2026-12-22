using System.Text.Json;
namespace MiliDesk.Core;

public record Story(int Id, string Title, string En, string Prop, string[] Lead, string[] Guest, string Condition, int Seconds, int CooldownHours, string Fallback)
{
    public static Story[] Load(string path) => JsonSerializer.Deserialize<Story[]>(File.ReadAllText(path), JsonSerializerOptions.Web) ?? [];
    public bool Available(int count, ISet<string> actions, ISet<string> props) => count >= (Guest.Length == 0 ? 1 : 2) &&
        Id is >= 1 and <= 30 && Seconds is > 0 and <= 10 && CooldownHours >= 24 && Lead.Length is >= 1 and <= 6 &&
        (Guest.Length == 0 || Guest.Length == Lead.Length) && Lead.Concat(Guest).Append(Fallback).All(actions.Contains) && props.Contains(Prop);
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
