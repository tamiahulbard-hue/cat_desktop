using System.Windows;
using System.Windows.Controls;
using MiliDesk.Core;
using MiliDesk.Windows;
using MiliDesk.Infrastructure;
namespace MiliDesk.App;

public sealed partial class Pet
{
    Vault vault = null!;
    Responses service = null!;
    List<Memory> memories = [];
    readonly List<Turn> recent = [];
    string draft = "", greeting = "今天想从哪件小事开始？";
    TextBox message = null!;
    TextBlock mode = null!;
    StackPanel transcript = null!, memoryList = null!;
    CancellationTokenSource? sending;
    bool unreadable;
    int generation;
    string Hello() => prefs.Character switch
    {
        "傲娇" => "才没有在等你呢，刚好路过。",
        "高冷" => "来了？坐。",
        "活泼" => "今天的第一场探险，想去哪儿？",
        "治愈" => "这里给你留了一个暖暖的位置，慢慢来。",
        "学习搭子" => "把今天的第一件事写进待办吧。",
        _ => "今天想从哪件小事开始？"
    };
    void LoadChat()
    {
        greeting = skin?.Data.Info.Greeting ?? Hello(); vault = new(folder); service = new(http, vault, db, clock);
        try { memories = db.Memories(vault, prefs.Family.Key); } catch { unreadable = true; }
        prefs.Activity.Interaction = clock.UtcNow;
    }
    void CancelChat()
    {
        generation++; sending?.Cancel();
    }
    void PanelClosed()
    {
        StopVoice(); consent.Allow(false); draft = message.Text; CancelChat(); cityEpoch++;
    }
    void Forget()
    {
        StopVoice(); CancelChat(); recent.Clear();
        foreach (var key in plan.Queue.Pending.Keys.Where(k => k.StartsWith("talk")).ToArray()) plan.Queue.Pending.Remove(key);
        bubble?.Hide(); greeting = Hello();
        if (panel != null) RenderChat();
    }
    void ChatPulse()
    {
        var now = clock.UtcNow.ToLocalTime();
        var a = prefs.Activity;
        if (sending != null || plan.Queue.Pending.Count > 0 || plan.Queue.Next > now) return;
        var topic = a.Choose(now, prefs.Talk && !prefs.Work.Working && !Silent && !focus && desktop.Idle < 90 && panel == null && now - launched >= TimeSpan.FromMinutes(45));
        if (topic == null) return;
        Save();
        var due = Memory.Due(memories, DateOnly.FromDateTime(now.DateTime), prefs.MemoryOn);
        if (due != null)
        {
            memories[memories.IndexOf(due)] = due with { Notified = true };
            _ = db.SaveMemories(memories, vault, prefs.Family.Key);
            Greet(english ? "A little check-in is waiting in Chat." : "还记得我们的小约定吗？聊天页里等你。");
            return;
        }
        if (prefs.Online && prefs.CloudTalk) _ = Send(topic, true);
        else Greet(topic);
    }
    void Greet(string text)
    {
        if (Silent || focus || !prefs.Talk || desktop.Idle >= 90 || panel != null) return;
        greeting = text;
        // Only keep the notification label in the persistent queue.
        plan.Queue.Push(new("talk" + prefs.Activity.Count, 5, "有一条新问候", clock.UtcNow.AddMinutes(1)));
        if (panel != null) RenderChat();
    }
    async Task Send(string text, bool proactive = false, bool test = false)
    {
        if (string.IsNullOrWhiteSpace(text)) return;
        if (sending != null) { if (panel != null) note.Text = "正在等上一条回复"; return; }
        int version = generation;
        using var cancel = CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        sending = cancel;
        if (!proactive) { prefs.Activity.Interaction = clock.UtcNow; note.Text = "正在等回复…"; }
        var result = await service.ReplyAsync(new(text, test ? [] : recent.ToArray(), test ? [] : memories.ToArray(), prefs.Name, (int)cat.Mood,
            !test && cat.ShareStats && prefs.MemoryOn ? cat.Highlights(DateOnly.FromDateTime(DateTime.Today)) : null), prefs, cancel.Token);
        sending = null;
        if (version != generation || exiting) return;
        if (result.Ok && result.Emotion != null && !test && !Silent && !focus) touch = result.Emotion;
        if (proactive) { Greet(result.Ok ? result.Text : text); return; }
        if (panel == null) return;
        note.Text = result.Ok ? test ? "测试成功，已计入用量。" : "收到回复啦。" : result.Text;
        if (!test && result.Ok)
        {
            recent.Add(new(text, result.Text)); if (recent.Count > 6) recent.RemoveAt(0);
            if (message.Text.Trim() == text) message.Clear();
        }
        RenderChat();
    }
    void BuildChat()
    {
        mode = Label(chat, "", true);
        transcript = Add(chat, new StackPanel());
        message = Field(chat, draft, "输入聊天内容"); message.TextWrapping = TextWrapping.Wrap; message.MaxHeight = 140;
        message.AcceptsReturn = true; message.VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
        var row = Row(chat);
        Btn(row, "发送", async () => await Send(message.Text.Trim()), true);
        Btn(row, "取消", () => { CancelChat(); note.Text = "已取消。"; });
        Btn(row, "清空会话", () => { message.Clear(); draft = ""; Forget(); });
        VoiceControls();
        var local = Row(chat);
        Btn(local, "摸摸头", Stroke); Btn(local, "喂食", Feed);
        Btn(local, "今天先别说话", () => { prefs.Activity.Skip = DateOnly.FromDateTime(DateTime.Today); CancelChat(); Save(); Say("好，今天不主动搭话。"); });
        Label(chat, "我的记忆", true);
        Label(chat, "选择类别，可修改文字后确认。请勿填写密码、密钥或其他凭证。");
        Btn(chat, "记住这句", () => EditMemory(null, message.Text));
        Btn(chat, "清空全部记忆", () =>
        {
            if (MessageBox.Show(panel!, english ? "Delete all memories for this pet and clear its chat?" : "确认删除本宠的全部记忆并清空近期对话？", "MiliDesk", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                unreadable = false; memories.Clear(); PersistMemories();
            }
        });
        memoryList = Add(chat, new StackPanel()); RenderChat();
    }
    void RenderChat()
    {
        var u = service.Usage();
        mode.Text = english ? (prefs.Online ? $"{prefs.Provider} · {prefs.Model}" : "Local mode · enable chat in Settings") + $"\nToday {u.Count}/{prefs.Daily}   Month ${u.Total:F6}   Estimated {u.Estimated}" : (prefs.Online ? $"{prefs.Provider} · {prefs.Model}" : "本地互动模式 · 自由聊天请在设置启用") + "\n" +
            $"今日 {u.Count}/{prefs.Daily} 次   本月约 {u.Total:F6} 美元\n其中 {u.Estimated} 次保留预估";
        transcript.Children.Clear();
        Label(transcript, greeting);
        var day = DateOnly.FromDateTime(DateTime.Today);
        Label(transcript, cat.Highlights(day).Describe(english));
        if (prefs.MemoryOn) foreach (var m in memories.Where(x => x.CheckOn <= day))
        {
            Label(transcript, english ? $"How did it go?  {m.Text}" : $"你之前提到「{m.Text}」，进展怎么样了？", true);
            Btn(transcript, english ? "Dismiss" : "结束回访", () => { memories[memories.IndexOf(m)] = m with { CheckOn = null, Notified = false }; PersistMemories(); });
        }
        foreach (var turn in recent)
        {
            Label(transcript, "我   " + turn.User, true); Label(transcript, prefs.Name + "   " + turn.Reply);
        }
        memoryList.Children.Clear();
        if (unreadable) { Label(memoryList, "无法解密旧记忆，已停止读写。可在原账户恢复或确认清空。"); return; }
        foreach (var m in memories)
        {
            Label(memoryList, Tr(m.Kind) + $"  ·  {m.Created.ToLocalTime():d}  ·  " + m.Text);
            if (m.CheckOn is { } check) Label(memoryList, (english ? "Check in " : "回访 ") + check.ToString("yyyy-MM-dd"));
            var r = Row(memoryList);
            Check(r, "允许云端", m.Cloud, v => { memories[memories.IndexOf(m)] = m with { Cloud = v, Modified = clock.UtcNow }; PersistMemories(); });
            Btn(r, "改写", () => EditMemory(m, m.Text)); Btn(r, "删除", () => { memories.Remove(m); PersistMemories(); });
        }
    }
    void PersistMemories()
    {
        Forget(); _ = db.SaveMemories(memories, vault, prefs.Family.Key);
    }
    void EditMemory(Memory? old, string text)
    {
        if (unreadable) return;
        var body = new StackPanel { Margin = new(16) };
        var dialog = new Window { Title = english ? "Confirm memory" : "确认长期记忆", Width = 360, Height = 440, Owner = panel, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = new ScrollViewer { Content = body, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }, Background = Paper };
        var kind = Add(body, new ComboBox { ItemsSource = new[] { "称呼", "喜好", "学习目标", "作息", "纪念日" }.Select(k => new { Key = k, Title = Tr(k) }), DisplayMemberPath = "Title", SelectedValuePath = "Key", SelectedValue = old?.Kind ?? "喜好" });
        var field = Field(body, text); field.TextWrapping = TextWrapping.Wrap; field.MaxHeight = 84;
        var cloud = Check(body, "允许用于云端对话", old?.Cloud ?? false, _ => { });
        Label(body, english ? "Local check-in · clear date to cancel" : "本地回访日期 · 留空取消，不自动发送事件");
        var date = Add(body, new DatePicker { SelectedDate = old?.CheckOn?.ToDateTime(TimeOnly.MinValue) });
        Btn(body, english ? "Remove date" : "取消回访", () => date.SelectedDate = null);
        var error = Label(body, "仅限非敏感偏好，最多 120 字。");
        Btn(body, "确认记住", () =>
        {
            if (!Memory.Allowed(field.Text)) { error.Text = "内容为空、太长或可能含有凭证"; return; }
            var m = new Memory(old?.Id ?? Guid.NewGuid(), (string)kind.SelectedValue, field.Text.Trim(), cloud.IsChecked == true, old?.Created ?? clock.UtcNow, clock.UtcNow, date.SelectedDate is { } at ? DateOnly.FromDateTime(at) : null);
            if (old == null) memories.Add(m); else memories[memories.IndexOf(old)] = m;
            PersistMemories(); dialog.Close();
        }, true);
        dialog.ShowDialog();
    }
    void ServiceSettings()
    {
        Label(settings, "对话与费用", true);
        Label(settings, "选中的服务将收到提问、最多六轮对话、猫名、心情、性格及最多三条授权记忆。仅 OpenAI 发送 store=false。服务可能留存数据。云端调用单独计费，包含测试、日记润色和主动对话。");
        Label(settings, "性格");
        var personality = Add(settings, new ComboBox { ItemsSource = Models.Personas.Keys.Select(k => new { Key = k, Name = Tr(k) }), DisplayMemberPath = "Name", SelectedValuePath = "Key", SelectedValue = prefs.Character });
        personality.SelectionChanged += (_, _) => { if (personality.SelectedValue is string who) { prefs.Character = who; Forget(); Save(); } };
        Label(settings, "模型服务");
        var providers = Add(settings, new ComboBox { ItemsSource = Models.Routes.Keys, SelectedItem = prefs.Provider });
        var destination = Field(settings, Models.Route(prefs.Provider, prefs.Endpoint) ?? "", "完整的 HTTPS chat/completions 地址");
        destination.IsReadOnly = prefs.Provider != "兼容接口";
        Label(settings, "Ollama 仅访问本机 11434 端口，无需密钥。请自行确保本机模型不转发云端。兼容接口填写可信 HTTPS 完整地址。切换服务需重新输入对应密钥，替换旧密钥。");
        Check(settings, english ? "Share this pet's days, focus minutes and furniture count" : "发送本宠相伴天数、累计与昨日专注分钟、家具数量", cat.ShareStats, v => { cat.ShareStats = v; Forget(); Save(); });
        Check(settings, "使用确认过的记忆", prefs.MemoryOn, v => { prefs.MemoryOn = v; Forget(); Save(); });
        Check(settings, "允许主动搭话", prefs.Talk, v => { prefs.Talk = v; CancelChat(); Save(); });
        Check(settings, "主动搭话也允许联网（收费）", prefs.CloudTalk, v => { prefs.CloudTalk = v; CancelChat(); Save(); });
        Label(settings, "个人 API 密钥   ·   留空沿用本机密钥");
        var key = Add(settings, new PasswordBox { Padding = new(6) });
        Label(settings, "模型");
        var model = Add(settings, new ComboBox { ItemsSource = Responses.Prices.Keys, IsEditable = true, Text = prefs.Model });
        var rates = Add(settings, new StackPanel());
        Label(rates, "每百万输入 / 输出 token 美元价（按服务商最新价填写）");
        var pair = Row(rates);
        var rateIn = Field(pair, prefs.InputRate.ToString(), "输入价格"); var rateOut = Field(pair, prefs.OutputRate.ToString(), "输出价格");
        void Rates() { rates.Visibility = providers.SelectedItem is "OpenAI" or "Ollama" ? Visibility.Collapsed : Visibility.Visible; }
        Rates();
        providers.SelectionChanged += (_, _) =>
        {
            if (providers.SelectedItem is not string provider) return;
            key.Clear(); Rates(); destination.IsReadOnly = provider != "兼容接口";
            destination.Text = Models.Routes[provider];
            model.Text = provider switch { "OpenAI" => "gpt-5.4-mini", "DeepSeek" => "deepseek-flash", "通义千问" => "qwen-plus", "智谱" => "glm-4.5-flash", _ => "" };
            rateIn.Clear(); rateOut.Clear();
        };
        Label(settings, "每日次数与每月美元上限（本机估算，以平台账单为准）");
        var limits = Row(settings); var daily = Field(limits, prefs.Daily.ToString(), "每日次数");
        var budget = Field(limits, prefs.Budget.ToString(), "每月美元");
        Btn(settings, "同意并启用所选服务", () =>
        {
            if (string.IsNullOrWhiteSpace(model.Text) || providers.SelectedItem is not string provider || !int.TryParse(daily.Text, out var count) || count < 1 || !decimal.TryParse(budget.Text, out var usd) || usd <= 0)
            {
                Say("请检查模型和预算"); return;
            }
            var path = Models.Route(provider, destination.Text.Trim());
            if (path == null) { Say("请核对 HTTPS 接口路径"); return; }
            decimal input = 0, output = 0;
            if (provider == "OpenAI" && !Responses.Prices.ContainsKey(model.Text.Trim())) { Say("请从下拉框选择已有计价的模型。"); return; }
            if (provider is not ("OpenAI" or "Ollama") && (!decimal.TryParse(rateIn.Text, out input) || !decimal.TryParse(rateOut.Text, out output) || input <= 0 || output <= 0)) { Say("需填写有效的美元单价"); return; }
            if (provider == "兼容接口" && MessageBox.Show(panel!, $"请确认信任此服务并向它发送凭据及聊天数据。\n{path}", "确认接收方", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) != MessageBoxResult.Yes) return;
            try
            {
                if (provider != "Ollama")
                {
                    if (!string.IsNullOrWhiteSpace(key.Password)) vault.PutFor(path, key.Password.Trim());
                    if (string.IsNullOrEmpty(vault.ReadFor(path))) { Say("请填写此服务的专用密钥"); return; }
                }
                key.Clear();
            }
            catch { Say("密钥保护失败，请检查当前 Windows 账户"); return; }
            Forget(); prefs.Provider = provider; prefs.Endpoint = provider == "兼容接口" ? path : "";
            prefs.Daily = count; prefs.Budget = usd; prefs.Model = model.Text.Trim(); prefs.InputRate = input; prefs.OutputRate = output;
            prefs.Online = true; Save(); RenderChat(); Say(provider + " 已启用");
        }, true);
        Btn(settings, "测试已保存的服务（可能计费）", async () => await Send("请回答你好", test: true));
        Btn(settings, "断开 API", () => { prefs.Online = false; Forget(); Save(); Say("已切换到本地互动"); });
        Btn(settings, "断开并删除本机密钥", () =>
        {
            prefs.Online = false; Forget(); Save(); key.Clear();
            try { vault.Clear(); Say("已清除密钥"); } catch { Say("本机密钥文件删除失败"); }
        });
    }
}
