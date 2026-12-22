namespace MiliDesk.Core;

public sealed partial class Care
{
    public bool ShareStats { get; set; }
    public Highlights Highlights(DateOnly day)
    {
        var yesterday = Journal.Pages.GetValueOrDefault(day.AddDays(-1));
        return new(Journal.Pages.Count, Journal.FocusMinutes, yesterday?.Minutes, Home.Furniture.Count);
    }
}
public record Highlights(int Days, int Focus, int? Yesterday, int Items)
{
    public string Describe(bool english = false)
    {
        var prior = Yesterday is null ? (english ? "no record" : "无记录") : Yesterday + (english ? " min" : " 分钟");
        return english ? $"{Days} days together · {Focus} focus min · Yesterday {prior} · {Items} furnishings" :
            $"相伴 {Days} 天，累计专注 {Focus} 分钟，昨日专注 {prior}，拥有 {Items} 件家具。";
    }
}
