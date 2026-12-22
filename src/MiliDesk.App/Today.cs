using System.Net.Http;
using System.Windows;
using System.Windows.Controls;
using MiliDesk.Core;
using MiliDesk.Infrastructure;
namespace MiliDesk.App;

public sealed partial class Pet
{
    Planner plan = null!;
    readonly HttpClient http = new(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false }) { Timeout = TimeSpan.FromSeconds(15) };
    readonly CancellationTokenSource stop = new();
    Forecast forecast = null!;
    Weather? weather;
    DateTimeOffset retry;
    TextBlock countdown = null!, sky = null!, pending = null!;
    StackPanel tasks = null!, cityList = null!;
    WrapPanel buttons = null!;
    bool filtering = true, fetching;
    int cityEpoch;
    readonly DateTimeOffset launched = DateTimeOffset.UtcNow;
    DateTimeOffset Tomorrow => new DateTimeOffset(DateTime.Today.AddDays(1)).ToUniversalTime();
    void LoadTools()
    {
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"MiliDesk/{typeof(Pet).Assembly.GetName().Version?.ToString(3)}");
        plan = db.LoadPlan(); forecast = new(http, clock); weather = db.Get<Weather>("weather_cache");
        LoadChat();
    }
    void StopTools() { stop.Cancel(); CancelChat(); http.Dispose(); }
    void Changed()
    {
        Save();
        focus = plan.Focused;
        if (panel != null) { RenderTasks(); RenderClock(); }
    }
    void TickTools()
    {
        var now = clock.UtcNow;
        var local = now.ToLocalTime();
        if (prefs.City != null && !fetching && now >= retry) _ = Refresh();
        if (weather != null && prefs.City == weather.City)
        {
            if (weather.Date != Forecast.LocalDay(weather.City, now))
            {
                weather = null; retry = now; plan.Queue.Pending.Remove("sky"); UpdateWeather();
            }
            else if (TimeOnly.FromDateTime(local.DateTime) >= prefs.WeatherAt)
                plan.Queue.Push(new("sky", 4, weather.Summary.Replace('\n', ' '), Tomorrow));
        }
        int before = plan.Rounds;
        bool active = plan.Current is { Finished: false };
        int waiting = plan.Queue.Pending.Count;
        bool due = plan.Alerts.Any(a => a.Next <= now);
        prefs.Work.CheckTimer(plan, now, Tomorrow); if (panel != null) UpdateGoal();
        var n = plan.Tick(now, Silent, Tomorrow);
        if (plan.Rounds > before)
        {
            if (buddies.Count > 0) finishedTogether = clock.Seconds + 90;
            prefs.Forest.Plant(plan.History[^1], cat, clock.Zone); if (panel != null) RefreshLayout();
            cat.Bond = Math.Min(100, cat.Bond + 2); cat.Home.Reward(DateOnly.FromDateTime(local.Date), plan.Rounds);
        }
        focus = plan.Focused;
        TickTravel(now, plan.Rounds > before ? plan.History[^1] : null);
        if (n != null)
        {
            if (n.Rank == 1) { Play("bell"); touch = "stretch"; }
            if (n.Rank != 5) Say(n.Text);
            else if (!focus && prefs.Talk && prefs.Activity.Skip != DateOnly.FromDateTime(local.DateTime)) Say(english ? "Your companion left a note in Chat." : "伙伴在聊天页留了一条问候。");
        }
        if (active && plan.Current!.Finished || n != null || due || waiting != plan.Queue.Pending.Count) Changed();
        if (panel != null) UpdateClock();
        ChatPulse();
    }
    void UpdateClock()
    {
        int sec = plan.Left(clock.UtcNow);
        countdown.Text = plan.Current is { } c ? $"{Tr(c.Phase)}    {sec / 60:D2} : {sec % 60:D2}   {Tr(c.Finished ? "完成" : c.End == null ? "已暂停" : "")}" : english ? "Focus 25 min" : "专注 25 分钟";
        pending.Text = english ? $"{plan.Queue.Pending.Count} pending  ·  {plan.Rounds} completed\n{plan.Last}" : $"待提醒 {plan.Queue.Pending.Count}   ·   已完成 {plan.Rounds} 轮\n{plan.Last}";
    }
    void Begin(Guid? id = null, bool rest = false)
    {
        if (plan.Current is { Finished: false }) { Say("请先结束当前计时"); return; }
        plan.Start(clock.UtcNow, rest, id);
        if (!rest) { Wake(); prefs.AwakeUntil = plan.Current!.End!.Value; Save(); }
        Changed(); bubble?.Hide();
    }
    void RenderClock()
    {
        buttons.Children.Clear(); UpdateClock();
        if (plan.Current is { Finished: false } c)
        {
            Btn(buttons, c.End == null ? "继续" : "暂停", () => { plan.Pause(clock.UtcNow); Changed(); }, true);
            Btn(buttons, "取消", () => { plan.Current = null; Changed(); });
            if (c.TaskId != null) Label(buttons, plan.Todos.FirstOrDefault(t => t.Id == c.TaskId)?.Title ?? "原待办已删除");
        }
        else
        {
            Btn(buttons, "开始专注", () => Begin(), true);
            Btn(buttons, english ? $"Break {plan.Break} min" : $"休息 {plan.Break} 分钟", () => Begin(rest: true));
            if (plan.Current != null) Btn(buttons, "结束", () => { plan.Current = null; Changed(); });
        }
    }
    void RenderTasks()
    {
        tasks.Children.Clear();
        foreach (var group in plan.Todos.Where(t => !filtering || t.Due == null || t.Due < Tomorrow)
            .OrderBy(t => t.Done != null).ThenBy(t => t.Due).GroupBy(t => t.Due == null ? "无截止时间" : "有截止时间"))
        {
            Label(tasks, group.Key, true);
            foreach (var t in group)
            {
                var line = Check(tasks, t.Title + "  " + t.Due?.ToLocalTime().ToString("MM/dd HH:mm"), t.Done != null, v =>
                {
                    plan.Todos[plan.Todos.IndexOf(t)] = t with { Done = v ? clock.UtcNow : null }; Changed();
                });
                line.Content = new TextBlock { Text = (string)line.Content, TextWrapping = TextWrapping.Wrap };
                var r = Row(tasks);
                if (t.Done == null) Btn(r, "专注", () => Begin(t.Id));
                Btn(r, "编辑", () => Editor(tasks, t));
                Btn(r, "删除", () => { plan.Remove(t); Changed(); });
            }
        }
        if (plan.Deleted != null) Btn(tasks, "撤销删除", () => { plan.Undo(); Changed(); });
    }
    void Editor(Panel parent, Todo? old = null)
    {
        var group = Add(parent, new StackPanel());
        Label(group, old == null ? "新增待办" : "修改待办", true);
        var title = Field(group, old?.Title ?? "", "待办内容"); title.MaxLength = 150;
        Label(group, "截止时间可留空，格式为 yyyy-MM-dd HH:mm");
        var due = Field(group, old?.Due?.ToLocalTime().ToString("yyyy-MM-dd HH:mm") ?? "", "截止时间");
        Btn(group, old == null ? "添加" : "保存", () =>
        {
            DateTimeOffset? date = null;
            if (!string.IsNullOrWhiteSpace(due.Text))
            {
                if (!DateTimeOffset.TryParse(due.Text, out var t)) { Say("时间格式不对"); return; }
                date = t.ToUniversalTime();
            }
            if (string.IsNullOrWhiteSpace(title.Text)) { Say("写下待办内容吧"); return; }
            if (old == null) plan.Todos.Add(new(Guid.NewGuid(), title.Text.Trim(), date));
            else
            {
                plan.Todos[plan.Todos.IndexOf(old)] = old with { Title = title.Text.Trim(), Due = date };
                plan.Queue.Seen.Remove("due" + old.Id);
            }
            title.Clear(); due.Clear(); Changed();
        }, true);
    }
    void BuildToday()
    {
        TodayTools();
        Btn(today, english ? "Focus forest" : "专注森林", Forest, true);
        countdown = Label(today, "", true); buttons = Row(today); pending = Label(today, ""); RenderClock();
        Editor(today); Check(today, "只看今天、逾期与无期限", filtering, v => { filtering = v; RenderTasks(); });
        tasks = Add(today, new StackPanel()); RenderTasks();
        Label(today, "喝水与休息", true);
        foreach (var a in plan.Alerts)
        {
            Label(today, a.Name + "间隔（分钟）");
            var line = Row(today); var value = Field(line, a.Minutes.ToString(), a.Name);
            void Delay(DateTimeOffset next) { a.Next = next; plan.Queue.Pending.Remove(a.Name); Changed(); Say($"下次{a.Name} {next.ToLocalTime():MM-dd HH:mm}"); }
            Btn(line, "保存", () => { if (int.TryParse(value.Text, out int m) && m is >= 1 and <= 1440) { a.Minutes = m; Delay(clock.UtcNow.AddMinutes(m)); } else Say("请输入 1 到 1440"); });
            Btn(line, "推迟 10 分", () => Delay(clock.UtcNow.AddMinutes(10))); Btn(line, "今天关闭", () => Delay(Tomorrow.AddMinutes(a.Minutes)));
        }
        Label(today, "城市天气", true);
        sky = Label(today, ""); UpdateWeather();
        Label(today, "搜索会向 Open-Meteo 发送城市名。选定后自动更新。");
        var city = Field(today, "", "城市名"); var row = Row(today);
        Btn(row, "查找城市", async () =>
        {
            int token = ++cityEpoch;
            try
            {
                var found = await forecast.FindAsync(city.Text, stop.Token);
                if (panel == null || token != cityEpoch) return;
                cityList.Children.Clear();
                if (found.Length == 0) Say("没有匹配的城市");
                foreach (var place in found) Btn(cityList, place.Name, () => { SetCity(place); cityList.Children.Clear(); });
            }
            catch { if (panel != null && token == cityEpoch) Say("城市查询失败，请稍后重试"); }
        });
        Btn(row, "取消城市", () => SetCity(null));
        Btn(row, "更新", () => _ = Refresh());
        cityList = Add(today, new StackPanel());
        Label(today, "本机提醒时间");
        var at = Field(today, prefs.WeatherAt.ToString("HH:mm"));
        Btn(today, "保存提醒时间", () => { if (TimeOnly.TryParse(at.Text, out var time)) { prefs.WeatherAt = time; Save(); Say("提醒时间已更新"); } });
        Btn(today, "天气数据来自 Open-Meteo ↗", () => System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo("https://open-meteo.com/") { UseShellExecute = true }));
    }
    void SetCity(City? city)
    {
        cityEpoch++; prefs.City = city; weather = null; retry = default; Save();
        plan.Queue.Pending.Remove("sky"); plan.Queue.Seen.Remove("sky");
        _ = db.Write(("weather_cache", "1", null)); UpdateWeather();
    }
    void UpdateWeather()
    {
        if (panel != null) sky.Text = prefs.City == null ? Tr("尚未选择城市") : weather?.City == prefs.City && weather.Date == Forecast.LocalDay(weather.City, clock.UtcNow) ?
            weather.Summary + (clock.UtcNow - weather.Updated >= TimeSpan.FromHours(3) ? " · 同日缓存" : "") : Tr("暂无今日数据");
    }
    async Task Refresh()
    {
        if (fetching || prefs.City == null) return;
        fetching = true;
        var city = prefs.City;
        try
        {
            var result = await forecast.ForecastAsync(city, weather, stop.Token);
            if (exiting || city != prefs.City) return;
            weather = result;
            if (weather != null) _ = db.Write(("weather_cache", "1", weather));
        }
        catch (Exception) { if (!exiting && panel != null) note.Text = "天气暂时不可用"; }
        finally
        {
            fetching = false;
            if (!exiting && city == prefs.City)
            {
                retry = weather != null && weather.Updated.AddHours(3) > clock.UtcNow ? weather.Updated.AddHours(3) : clock.UtcNow.AddMinutes(15);
                UpdateWeather();
            }
        }
    }

}
