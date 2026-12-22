namespace MiliDesk.Core;

public record Todo(Guid Id, string Title, DateTimeOffset? Due, DateTimeOffset? Done = null, bool Private = false);
public record Session(string Phase, int Remaining, DateTimeOffset? End, Guid? TaskId, bool Finished = false)
{
    public Guid Id { get; init; } = Guid.NewGuid();
}
public record Notice(string Key, int Rank, string Text, DateTimeOffset Until);
public interface INoticeQueue { void Push(Notice n); Notice? Pop(DateTimeOffset now, bool quiet, bool focused); }
public sealed class Notices : INoticeQueue
{
    public Dictionary<string, Notice> Pending { get; set; } = [];
    public Dictionary<string, DateTimeOffset> Seen { get; set; } = [];
    public DateTimeOffset Next { get; set; }
    public void Push(Notice n)
    {
        if (!Seen.ContainsKey(n.Key)) Pending[n.Key] = n;
    }
    public Notice? Pop(DateTimeOffset now, bool quiet, bool focused)
    {
        foreach (var key in Seen.Where(p => p.Value <= now).Select(p => p.Key).ToList()) Seen.Remove(key);
        foreach (var key in Pending.Where(p => p.Value.Until <= now).Select(p => p.Key).ToList()) Pending.Remove(key);
        if (quiet) return null;
        var list = Pending.Values.Where(n => n.Rank <= 1 || (!focused && now >= Next)).OrderBy(n => n.Rank).ToList();
        if (list.Count == 0) return null;
        var first = list[0];
        if (first.Rank <= 1) list = [first]; else Next = now.AddMinutes(1);
        foreach (var n in list) { Pending.Remove(n.Key); Seen[n.Key] = n.Until; }
        return first with { Text = string.Join(" · ", list.Select(n => n.Text)) };
    }
}
public class Reminder(string name, int minutes)
{
    public string Name { get; set; } = name;
    public int Minutes { get; set; } = minutes;
    public DateTimeOffset Next { get; set; }
}
public sealed class Planner
{
    public List<Todo> Todos { get; set; } = [];
    public Todo? Deleted { get; set; }
    public List<Session> History { get; set; } = [];
    public List<Reminder> Alerts { get; set; } = [new("喝水", 60), new("休息", 50)];
    public Notices Queue { get; set; } = new();
    public Session? Current { get; set; }
    public int Rounds { get; set; }
    public bool Focused => Current is { Phase: "专注", Finished: false, End: not null };
    public int Break => Rounds > 0 && Rounds % 4 == 0 ? 15 : 5;
    public string Last { get; set; } = "";
    public void Start(DateTimeOffset now, bool rest = false, Guid? id = null, int minutes = 25)
    {
        int sec = 60 * (rest ? Break : minutes);
        Current = new(rest ? "休息" : "专注", sec, now.AddSeconds(sec), id);
        Queue.Pending.Remove("timer");
    }
    public int Left(DateTimeOffset now) => Current?.End is { } t ? Math.Max(0, (int)Math.Ceiling((t - now).TotalSeconds)) : Current?.Remaining ?? 0;
    public void Pause(DateTimeOffset now)
    {
        if (Current is not { Finished: false } c) return;
        Current = c.End == null ? c with { End = now.AddSeconds(c.Remaining) } : c with { Remaining = Left(now), End = null };
    }
    public void Remove(Todo todo)
    {
        Deleted = todo; Todos.Remove(todo);
        Queue.Pending.Remove("due" + todo.Id);
    }
    public void Undo() { if (Deleted != null) { Todos.Add(Deleted); Deleted = null; } }
    public Notice? Tick(DateTimeOffset now, bool quiet, DateTimeOffset tomorrow)
    {
        if (Current is { Finished: false, End: { } end } c && end <= now)
        {
            Current = c with { Finished = true, Remaining = 0, End = null };
            History.Add(c with { Finished = true, Remaining = 0 });
            if (c.Phase == "专注") Rounds++;
            Queue.Seen.Remove("timer");
            Queue.Push(new("timer", 1, c.Phase == "专注" ? $"这一轮到啦，休息 {Break} 分钟吗？" : "休息结束啦，要再来一轮吗？", DateTimeOffset.MaxValue));
        }
        foreach (var a in Alerts)
        {
            if (a.Next == default) a.Next = now.AddMinutes(a.Minutes);
            if (a.Next > now) continue;
            string key = a.Name;
            Queue.Seen.Remove(key);
            Queue.Push(new(key, 3, $"该{key}啦", tomorrow));
            a.Next = now.AddMinutes(a.Minutes);
        }
        foreach (var t in Todos)
        {
            string key = "due" + t.Id;
            if (t.Done == null && t.Due <= now) Queue.Push(new(key, 2, t.Private ? "有一条日程到期了" : t.Title + " 到期了", tomorrow));
            else Queue.Pending.Remove(key);
        }
        var notice = Queue.Pop(now, quiet, Focused);
        if (notice != null) Last = notice.Text;
        return notice;
    }
}
public interface ITodoStore { Planner LoadPlan(); Task SavePlan(Planner plan); }
public record City(string Name, double Lat, double Lon, string Zone);
public record Weather(City City, DateOnly Date, double Low, double High, int? Rain, int? Code, DateTimeOffset Updated)
{
    public string Summary => $"{City.Name}  {Date:MM-dd}  {Low:g}–{High:g}°C\n降雨概率 {(Rain.HasValue ? Rain + "%" : "暂无数据")} {(Rain >= 60 ? "记得带伞" : "")}\n{City.Zone} · 本机更新 {Updated.ToLocalTime():MM-dd HH:mm}";
}
public interface IWeatherProvider
{
    Task<City[]> FindAsync(string name, CancellationToken cancel);
    Task<Weather?> ForecastAsync(City? city, Weather? previous, CancellationToken cancel);
}
public partial class Preferences { public City? City { get; set; } public TimeOnly WeatherAt { get; set; } = new(8, 0); }
