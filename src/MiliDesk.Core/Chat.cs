using System.Text.RegularExpressions;
namespace MiliDesk.Core;

public partial class Preferences
{
    public bool Online { get; set; }
    public bool MemoryOn { get; set; } = true;
    public bool Talk { get; set; } = true;
    public bool CloudTalk { get; set; }
    public string Model { get; set; } = "gpt-5.4-mini";
    public int Daily { get; set; } = 20;
    public decimal Budget { get; set; } = 2;
    public Chatter Activity { get; set; } = new();
}
public sealed class Chatter
{
    public DateOnly Day { get; set; }
    public DateOnly Skip { get; set; }
    public DateTimeOffset Last { get; set; }
    public DateTimeOffset Interaction { get; set; }
    public int Count { get; set; }
    public string? Choose(DateTimeOffset local, bool available)
    {
        var day = DateOnly.FromDateTime(local.DateTime);
        if (Day != day) { Day = day; Count = 0; }
        if (!available || Skip == day || Count >= 3 || (local - Last).TotalHours < 2 || (local - Interaction).TotalMinutes < 45) return null;
        Last = local;
        return new[] { "要不要和我一起伸个懒腰？", "今天有什么小收获想和我分享吗？", "我给你留了个暖暖的位置。" }[Count++];
    }
}
public record Memory(Guid Id, string Kind, string Text, bool Cloud, DateTimeOffset Created, DateTimeOffset Modified, DateOnly? CheckOn = null, bool Notified = false)
{
    public static Memory? Due(IEnumerable<Memory> items, DateOnly today, bool enabled) =>
        !enabled ? null : items.Where(m => m.CheckOn <= today && !m.Notified).OrderBy(m => m.CheckOn).FirstOrDefault();
    public static bool Allowed(string text) => text.Trim().Length is > 0 and <= 120 && !Regex.IsMatch(text,
        @"(?i)sk-|密钥|口令|密码|凭证|cookie|bearer|token|api.?key|secret|passw|private key|[a-z0-9_+/=-]{24,}");
    public static Memory[] Pick(IEnumerable<Memory> all, string question) => all.Where(x => x.Cloud && Allowed(x.Text))
        .OrderByDescending(x => (question.Contains(x.Kind) ? 100 : 0) + x.Text.Distinct().Count(c => !char.IsWhiteSpace(c) && question.Contains(c)))
        .ThenByDescending(x => x.Modified).Take(3).ToArray();
}
public interface ISecretStore
{
    string? ReadFor(string route) => route == Models.Routes["OpenAI"] ? Read() : null;
    void Put(string key); string? Read(); void Clear();
    string Seal(string text); string Open(string data);
}
public interface IMemoryStore { List<Memory> Memories(ISecretStore vault); Task SaveMemories(IEnumerable<Memory> list, ISecretStore vault); }
public record Turn(string User, string Reply);
public record ChatInput(string Text, Turn[] Recent, Memory[] Memories, string Name, int Mood, Highlights? Highlights = null);
public record Answer(bool Ok, string Text, string? Emotion = null);
public record Charge(Guid Id, DateOnly Day, string Model, int Input, int Output, decimal Reserved, decimal MicroUsd, string Status);
public interface IChatProvider { Task<Answer> ReplyAsync(ChatInput input, Preferences p, CancellationToken cancel); }
