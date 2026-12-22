using System.Text.Json.Serialization;
namespace MiliDesk.Core;

public sealed partial class Care
{
    public Journal Journal { get; set; } = new();
    [JsonIgnore]
    public string Relationship => Bond switch
    {
        < 20 => "初识",
        < 40 => "熟悉",
        < 60 => "朋友",
        < 80 => "信赖",
        < 100 => "依赖",
        _ => "最好的伙伴"
    };
    public string? CheckGift(DateOnly day)
    {
        if (Journal.LastGift >= day) return null;
        if (day.Month == 12 && day.Day == 25 || day.Month == 1 && day.Day == 1 || Bond >= 80)
        {
            if (day.Month == 12 && day.Day == 25 || day.Month == 1 && day.Day == 1) Journal.Mark("节日惊喜", day);
            Journal.LastGift = day; Home.Fish += 3; Journal.Mark("第一份礼物", day);
            return "给你藏了三条小鱼干，收好呀。";
        }
        return null;
    }
}
public class Page
{
    public int Feed { get; set; }
    public int Stroke { get; set; }
    public int Climb { get; set; }
    public int Minutes { get; set; }
    public int Play { get; set; }
    public string Entry(string name, bool english = false)
    {
        if (english) return $"{name}'s day\n{Minutes} focus minutes · {Feed} meals · {Play} games · {Stroke} pats · {Climb} climbs";
        string start = Minutes > 0 ? $"今天陪你专注了 {Minutes} 分钟。" : "今天的时间过得慢悠悠的。";
        string food = Feed > 0 ? $"吃了 {Feed} 顿点心。" : "";
        string play = Play > 0 ? $"一起玩了 {Play} 次。" : "";
        string hugs = Stroke > 0 ? $"收到了 {Stroke} 次摸摸。" : "";
        string end = Climb > 0 ? $"今天爬上了 {Climb} 次窗沿，窗边的风正好。" : "明天也给我留个靠窗的位置吧。";
        return $"{name}的小记\n{start}{food}{play}{hugs}{end}";
    }
}
public class Journal
{
    public Dictionary<DateOnly, Page> Pages { get; set; } = [];
    public Dictionary<string, DateOnly> Badges { get; set; } = [];
    public int Xp { get; set; }
    public int Climbs { get; set; }
    public int FocusMinutes { get; set; }
    public DateOnly LastGift { get; set; }
    public DateTimeOffset LastPlay { get; set; }
    [JsonIgnore] public int Level => 1 + (int)Math.Sqrt(Xp / 12d);
    public void Mark(string name, DateOnly day) => Badges.TryAdd(name, day);
    public Page Visit(DateOnly day)
    {
        if (!Pages.TryGetValue(day, out var page))
        {
            page = new(); Pages[day] = page; Xp += 3;
            if (Pages.Count >= 100) Mark("相伴百日", day);
        }
        return page;
    }
    public void Record(string action, DateTimeOffset local, int value = 1)
    {
        var day = DateOnly.FromDateTime(local.DateTime); var p = Visit(day);
        if (local.Hour >= 23 || local.Hour < 5) Mark("深夜相伴", day);
        switch (action)
        {
            case "eat": p.Feed++; Xp += 2; break;
            case "pet": p.Stroke++; Xp++; Mark("第一次摸摸", day); break;
            case "climb": p.Climb++; if (++Climbs >= 20) Mark("爬窗大师", day); break;
            case "play": if ((local - LastPlay).TotalSeconds >= 60) { p.Play++; Xp += 2; LastPlay = local; } break;
            case "focus":
                p.Minutes += value; FocusMinutes += value; Xp += 5;
                if (FocusMinutes >= 60000) Mark("专注一千小时", day);
                if (FocusMinutes >= 6000) Mark("专注百小时", day); break;
        }
    }
}
