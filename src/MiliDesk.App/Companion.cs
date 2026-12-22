using System.Windows;
using System.Windows.Controls;
using MiliDesk.Core;
using MiliDesk.Infrastructure;
namespace MiliDesk.App;

public sealed partial class Pet
{
    TextBlock? workProgress;
    void TodayTools()
    {
        var w = prefs.Work;
        var bar = Row(today);
        Check(bar, english ? "Work mode" : "工作模式", w.Working, v =>
        {
            w.Working = v;
            if (v) { Cut(); ClearAir(); Forget(); StopVoice(); bubble?.Hide(); wand = false; }
            Save();
        });
        Btn(bar, english ? "Notes & schedule" : "便签与日程", Notebook);
        workProgress = Label(today, ""); UpdateGoal();
    }
    void UpdateGoal()
    {
        if (workProgress == null) return;
        var now = clock.UtcNow;
        var today = DateTime.Today;
        var w = prefs.Work;
        int minutes = prefs.Forest.Trees.Values.Count(x => x.ToLocalTime().Date == today) * 25;
        string time = w.Timer is { } end ? $"   ·   {Math.Max(0, (int)(end - now).TotalSeconds)} s" : "";
        workProgress.Text = (english ? $"Daily focus   {minutes} / {w.Goal} min" : $"今日专注   {minutes} / {w.Goal} 分钟") + time;
    }
    void Notebook()
    {
        var p = new StackPanel { Margin = new(16) }; var w = Sheet(english ? "Daily tools" : "日常工具", p, 440); w.Owner = panel;
        var work = prefs.Work;
        Label(p, english ? "Quick note · local database, never sent to chat" : "快速便签 · 保存在本机数据库，不发给聊天服务", true);
        var field = Field(p, work.Note); field.MaxLength = 2000; field.TextWrapping = TextWrapping.Wrap; field.AcceptsReturn = true; field.Height = 105;
        Label(p, english ? "Daily goal in minutes" : "每日专注目标（分钟）");
        var goal = Field(p, work.Goal.ToString());
        var msg = Label(p, "");
        Btn(p, english ? "Save note & goal" : "保存便签与目标", () =>
        {
            if (!int.TryParse(goal.Text, out int g) || g is < 1 or > 1440) { msg.Text = "1 – 1440"; return; }
            work.Note = field.Text; work.Goal = g; Save(); UpdateGoal(); msg.Text = english ? "Saved" : "已保存";
        }, true);
        Label(p, english ? "Countdown · minutes" : "倒计时（分钟）", true);
        var row = Row(p); var minutes = Field(row, "10");
        Btn(row, english ? "Start" : "开始", () =>
        {
            if (!int.TryParse(minutes.Text, out int n) || n is < 1 or > 1440) { msg.Text = "1 – 1440"; return; }
            work.Timer = clock.UtcNow.AddMinutes(n); Save(); UpdateGoal(); w.Close();
        });
        Btn(row, english ? "Cancel" : "取消", () => { work.Timer = null; Save(); UpdateGoal(); w.Close(); });
        Check(p, english ? "Stretch reminder every hour" : "久坐提醒 · 每小时起身一次", plan.Alerts.Any(a => a.Name == "起身"), v =>
        {
            plan.Alerts.RemoveAll(a => a.Name == "起身"); plan.Queue.Pending.Remove("起身");
            if (v) plan.Alerts.Add(new("起身", 60)); Changed();
        });
        Label(p, english ? "Add a class or appointment to Today" : "课程或日程 · 添加到今日", true);
        var title = Field(p, "", english ? "Title" : "名称");
        var when = Field(p, DateTime.Now.AddHours(1).ToString("yyyy-MM-dd HH:mm"));
        Btn(p, english ? "Add event" : "添加日程", () =>
        {
            if (string.IsNullOrWhiteSpace(title.Text) || !DateTimeOffset.TryParse(when.Text, out var start) || start <= clock.UtcNow) { msg.Text = english ? "Enter a title and a future date." : "请填写名称和未来时间。"; return; }
            plan.Todos.Add(new(Guid.NewGuid(), title.Text, start.ToUniversalTime(), Private: true)); Changed(); w.Close();
        });
        if (smoke) w.Loaded += (_, _) => w.Close();
        w.ShowDialog();
    }
    void Letter()
    {
        var p = new StackPanel { Margin = new(14) }; var w = Sheet(english ? "A letter" : "伙伴来信", p, 480); w.Owner = panel;
        var id = prefs.Family.Active;
        var period = Add(p, new DatePicker { SelectedDate = DateTime.Today });
        var text = Label(p, "");
        var row = Row(p);
        void Report(bool year)
        {
            var day = period.SelectedDate ?? DateTime.Today;
            if (day.Year == 9999) return;
            var start = new DateOnly(day.Year, year ? 1 : day.Month, 1);
            var summary = Summary.For(cat, id, prefs.Trips, start, year ? start.AddYears(1) : start.AddMonths(1), clock.Zone);
            string date = start.ToString(year ? "yyyy" : "yyyy-MM");
            text.Text = (english ? $"From {prefs.Name} · {date}\n" : $"{prefs.Name}的信 · {date}\n") + summary.Text(english);
            if (summary.Days > 0) text.Text += english ? "\nThanks for spending time with me." : "\n谢谢你，和我度过了这些日子。";
        }
        Btn(row, english ? "Month" : "月报", () => Report(false)); Btn(row, english ? "Year" : "年报", () => Report(true));
        Btn(row, english ? "Stop" : "停止朗读", StopVoice);
        Btn(row, english ? "Read aloud" : "朗读", () => ReadAloud(text.Text));
        if (prefs.Online) Btn(row, english ? "Preview polishing" : "预览润色请求", async () =>
        {
            if (sending != null) return;
            var question = "润色伙伴来信，只保留真实记录。" + text.Text;
            var rate = prefs.Provider == "OpenAI" ? Responses.Prices.GetValueOrDefault(prefs.Model) : (In: prefs.InputRate, Out: prefs.OutputRate);
            var reserve = prefs.Provider == "Ollama" ? 0 : (1500 * rate.In + 256 * rate.Out) / 1000000;
            string review = $"{prefs.Provider} · {prefs.Model} · USD {reserve:F6}\n{prefs.Name} · {cat.Mood:F0} · {prefs.Character}\n{question}";
            if (MessageBox.Show(w, review, english ? "Send for polishing?" : "按本机费率预估，发送润色？", MessageBoxButton.OKCancel) != MessageBoxResult.OK) return;
            int v = generation;
            using var cancel = CancellationTokenSource.CreateLinkedTokenSource(stop.Token); sending = cancel;
            var result = await service.ReplyAsync(new(question, [], [], prefs.Name, (int)cat.Mood), prefs, cancel.Token);
            sending = null; if (v == generation && w.IsVisible) text.Text = result.Text;
        });
        Label(p, english ? "Firsts · journal" : "纪念日 · 成长手账", true);
        foreach (var key in new[] { "第一次摸摸", "第一次结伴探险", "相伴百日", "专注一千小时" })
            if (cat.Journal.Badges.TryGetValue(key, out var day)) Label(p, $"{day:d}  {Tr(key)}");
        Label(p, english ? "Events · theatre and trips" : "伙伴事件 · 剧场和旅行", true);
        foreach (var e in prefs.Theatre.Album.Where(x => x.Lead == id || x.Guest == id).TakeLast(6))
            if (scripts.FirstOrDefault(x => x.Id == e.StoryId) is { } s) Label(p, $"{e.Utc.ToLocalTime():d}   {(english ? s.En : s.Title)}");
        foreach (var c in prefs.Trips.Cards.Where(c => c.Trip.Members.Contains(id)).TakeLast(6))
            Label(p, $"{c.Time.ToLocalTime():d}   {Destination(c.Trip.Route)}");
        foreach (string category in new[] { "喜好", "回访", "纪念日" })
        {
            Label(p, Tr(category), true);
            foreach (var m in memories.Where(m => category == "回访" ? m.CheckOn != null : m.Kind == category))
                Label(p, $"{m.Created.ToLocalTime():d} · {m.Text}   {m.CheckOn:d}");
        }
        Label(p, english ? "Edit or remove entries and change sharing in Chat." : "在聊天页的「我的记忆」下可编辑、删除或调整单条云端授权。");
        Report(false); w.Closed += (_, _) => { CancelChat(); StopVoice(); };
        if (smoke) w.Loaded += (_, _) => { Report(true); w.Close(); };
        w.ShowDialog();
    }
}
