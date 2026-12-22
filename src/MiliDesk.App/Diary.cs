using System.Windows;
using System.Windows.Controls;
namespace MiliDesk.App;

public sealed partial class Pet
{
    void UpdateJournal()
    {
        var day = DateOnly.FromDateTime(DateTime.Today);
        var j = cat.Journal;
        bool first = !j.Pages.ContainsKey(day);
        j.Visit(day);
        cat.Home.Remember(j.Pages.Count);
        if (cat.Home.Celebrate(cat.Birthday, day))
        {
            j.Mark("生日蛋糕", day); if (!Silent && !focus) touch = "gift"; Save();
        }
        if (desktop.Idle >= 600) away = true;
        if (away && desktop.Idle < 10 && !Silent && !focus && auto && !paused && !motion.Moving)
        {
            away = false; returned = clock.Seconds + 90;
            if (!j.Badges.ContainsKey("藏在窗边的叶子")) { j.Mark("藏在窗边的叶子", day); cat.Home.Fish++; touch = "gift"; Say(english ? "A leaf and a snack for you!" : "回来啦，给你留了一片叶子和一条小鱼干。"); Save(); }
            else touch = "sketch";
        }
        var earned = cat.Home.Reward(day, plan.Rounds);
        if (cat.Home.Fish >= 30) j.Mark("小鱼干收藏家", day);
        if (!Silent && !focus && touch == null && !motion.Moving && cat.CheckGift(day) is string msg)
        {
            touch = cat.Bond == 100 ? "dance" : "gift"; Say(cat.Bond == 100 ? "最好的伙伴，今天也要一起玩！ " + msg : msg); Save();
        }
        else if (first || earned > 0) Save();
    }
    void ShowJournal()
    {
        UpdateJournal();
        var j = cat.Journal;
        var body = new StackPanel { Margin = new(16) };
        var window = new Window
        {
            Title = english ? "Journal" : "成长手账",
            Owner = panel,
            Background = Paper,
            Foreground = Ink,
            Width = 370,
            Height = Math.Min(550, SystemParameters.WorkArea.Height),
            Content = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto },
            WindowStartupLocation = WindowStartupLocation.CenterOwner,
            FontSize = panel!.FontSize
        };
        Label(body, $"{prefs.Name}  ·  Lv.{j.Level}  {Tr(cat.Relationship)}", true);
        Label(body, english ? $"{j.Pages.Count} days · {j.FocusMinutes} focus minutes · {j.Climbs} climbs" : $"相伴 {j.Pages.Count} 天   ·   专注 {j.FocusMinutes} 分钟   ·   爬窗 {j.Climbs} 次");
        Label(body, english ? $"XP {j.Xp} / {12 * j.Level * j.Level}" : $"成长值 {j.Xp} / {12 * j.Level * j.Level}");
        Add(body, new ProgressBar { Minimum = 0, Maximum = 12 * j.Level * j.Level, Value = j.Xp, Height = 8, Foreground = Accent });
        Label(body, "足迹", true);
        if (j.Badges.Count == 0) Label(body, "摸摸头，点亮第一枚徽章吧。");
        foreach (var badge in j.Badges.OrderByDescending(a => a.Value)) Label(body, $"{badge.Value:yyyy-MM-dd}   {Tr(badge.Key)}");
        Label(body, "每日小记", true);
        foreach (var day in j.Pages.OrderByDescending(a => a.Key))
        {
            Label(body, day.Key.ToString("yyyy-MM-dd"), true);
            var original = day.Value.Entry(prefs.Name, english);
            var entry = Label(body, original);
            if (prefs.Online) Btn(body, "发送本条到 " + prefs.Provider + " 润色（可能计费）", async () =>
            {
                if (sending != null) return;
                int version = generation;
                using var cancel = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
                sending = cancel;
                entry.Text = original + "\n正在润色…";
                var result = await service.ReplyAsync(new("请用猫咪口吻润色这篇日记，保留所有数字：" + original, [], [], prefs.Name, (int)cat.Mood), prefs, cancel.Token);
                sending = null;
                if (window.IsVisible && version == generation) entry.Text = original + "\n" + result.Text;
            });
        }
        window.Closed += (_, _) => CancelChat(); window.ShowDialog();
    }
}
