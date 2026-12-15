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
    void LoadChat()
    {
        vault = new(folder); service = new(http, vault, db, clock);
        try { memories = db.Memories(vault); } catch { unreadable = true; }
        prefs.Activity.Interaction = clock.UtcNow;
    }
    void CancelChat()
    {
        generation++; sending?.Cancel();
    }
    void PanelClosed()
    {
        draft = message.Text; CancelChat(); cityEpoch++;
    }
    void Forget()
    {
        CancelChat(); recent.Clear();
        foreach (var key in plan.Queue.Pending.Keys.Where(k => k.StartsWith("talk")).ToArray()) plan.Queue.Pending.Remove(key);
        bubble?.Hide(); greeting = "今天想从哪件小事开始？";
        if (panel != null) RenderChat();
    }
    void ChatPulse()
    {
        var now = clock.UtcNow.ToLocalTime();
        var a = prefs.Activity;
        if (sending != null || plan.Queue.Pending.Count > 0 || plan.Queue.Next > now) return;
        var topic = a.Choose(now, prefs.Talk && !Silent && !focus && desktop.Idle < 90 && panel == null && now - launched >= TimeSpan.FromMinutes(45));
        if (topic == null) return;
        Save();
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
        var result = await service.ReplyAsync(new(text, test ? [] : recent.ToArray(), test ? [] : memories.ToArray(), prefs.Name, (int)cat.Mood), prefs, cancel.Token);
        sending = null;
        if (version != generation || exiting) return;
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
        var local = Row(chat);
        Btn(local, "摸摸头", Stroke); Btn(local, "喂食", Feed);
        Btn(local, "今天先别说话", () => { prefs.Activity.Skip = DateOnly.FromDateTime(DateTime.Today); CancelChat(); Save(); Say("好，今天不主动搭话。"); });
        Label(chat, "我的记忆", true);
        Label(chat, "选择类别，可修改文字后确认。请勿填写密码、密钥或其他凭证。");
        Btn(chat, "记住这句", () => EditMemory(null, message.Text));
        Btn(chat, "清空全部记忆", () =>
        {
            if (MessageBox.Show(panel!, "确认删除全部记忆并清空近期对话？", "米粒", MessageBoxButton.YesNo) == MessageBoxResult.Yes)
            {
                unreadable = false; memories.Clear(); PersistMemories();
            }
        });
        memoryList = Add(chat, new StackPanel()); RenderChat();
    }
    void RenderChat()
    {
        var u = service.Usage();
        mode.Text = (prefs.Online ? $"联网 · {prefs.Model}" : "本地互动模式 · 自由聊天请在设置启用") + "\n" +
            $"今日 {u.Count}/{prefs.Daily} 次   本月约 {u.Total:F6} 美元\n其中 {u.Estimated} 次保留预估";
        transcript.Children.Clear();
        Label(transcript, greeting);
        foreach (var turn in recent)
        {
            Label(transcript, "我   " + turn.User, true); Label(transcript, prefs.Name + "   " + turn.Reply);
        }
        memoryList.Children.Clear();
        if (unreadable) { Label(memoryList, "无法解密旧记忆，已停止读写。可在原账户恢复或确认清空。"); return; }
        foreach (var m in memories)
        {
            Label(memoryList, m.Kind + "  ·  " + m.Text);
            var r = Row(memoryList);
            Check(r, "允许云端", m.Cloud, v => { memories[memories.IndexOf(m)] = m with { Cloud = v, Modified = clock.UtcNow }; PersistMemories(); });
            Btn(r, "改写", () => EditMemory(m, m.Text)); Btn(r, "删除", () => { memories.Remove(m); PersistMemories(); });
        }
    }
    void PersistMemories()
    {
        Forget(); _ = db.SaveMemories(memories, vault);
    }
    void EditMemory(Memory? old, string text)
    {
        if (unreadable) return;
        var body = new StackPanel { Margin = new(16) };
        var dialog = new Window { Title = "确认长期记忆", Width = 320, Height = 280, Owner = panel, WindowStartupLocation = WindowStartupLocation.CenterOwner, Content = body, Background = Paper };
        var kind = Add(body, new ComboBox { ItemsSource = new[] { "称呼", "喜好", "学习目标", "作息" }, SelectedItem = old?.Kind ?? "喜好" });
        var field = Field(body, text); field.TextWrapping = TextWrapping.Wrap; field.MaxHeight = 84;
        var cloud = Check(body, "允许用于云端对话", old?.Cloud ?? false, _ => { });
        var error = Label(body, "仅限非敏感偏好，最多 120 字。");
        Btn(body, "确认记住", () =>
        {
            if (!Memory.Allowed(field.Text)) { error.Text = "内容为空、太长或可能含有凭证"; return; }
            var m = new Memory(old?.Id ?? Guid.NewGuid(), (string)kind.SelectedItem, field.Text.Trim(), cloud.IsChecked == true, old?.Created ?? clock.UtcNow, clock.UtcNow);
            if (old == null) memories.Add(m); else memories[memories.IndexOf(old)] = m;
            PersistMemories(); dialog.Close();
        }, true);
        dialog.ShowDialog();
    }
    void ServiceSettings()
    {
        Label(settings, "对话与费用", true);
        Label(settings, "启用后，OpenAI 将收到提问、最多六轮对话、猫名与心情及最多三条获准记忆。请求 store=false，服务商仍可能保留数据。API 与 ChatGPT Plus 分开计费。测试和主动对话也计费。");
        Check(settings, "使用确认过的记忆", prefs.MemoryOn, v => { prefs.MemoryOn = v; Forget(); Save(); });
        Check(settings, "允许主动搭话", prefs.Talk, v => { prefs.Talk = v; CancelChat(); Save(); });
        Check(settings, "主动搭话也允许联网（收费）", prefs.CloudTalk, v => { prefs.CloudTalk = v; CancelChat(); Save(); });
        Label(settings, "个人 API 密钥   ·   留空沿用本机密钥");
        var key = Add(settings, new PasswordBox { Padding = new(6) });
        Label(settings, "模型");
        var model = Add(settings, new ComboBox { ItemsSource = Responses.Prices.Keys, SelectedItem = prefs.Model });
        Label(settings, "每日次数与每月美元上限（本机估算，以平台账单为准）");
        var limits = Row(settings); var daily = Field(limits, prefs.Daily.ToString(), "每日次数");
        var budget = Field(limits, prefs.Budget.ToString(), "每月美元");
        Btn(settings, "同意并保存，启用联网", () =>
        {
            if (model.SelectedItem == null || !int.TryParse(daily.Text, out var count) || count < 1 || !decimal.TryParse(budget.Text, out var usd) || usd <= 0)
            {
                Say("请检查模型和预算"); return;
            }
            try
            {
                if (!string.IsNullOrWhiteSpace(key.Password)) vault.Put(key.Password.Trim());
                key.Clear();
                if (string.IsNullOrEmpty(vault.Read())) { Say("请先填写自己的 API 密钥"); return; }
            }
            catch { Say("密钥保护失败，请检查当前 Windows 账户"); return; }
            CancelChat(); prefs.Daily = count; prefs.Budget = usd; prefs.Model = (string)model.SelectedItem;
            prefs.Online = true; Save(); RenderChat(); Say("联网已启用");
        }, true);
        Btn(settings, "测试连接（消耗一次请求）", async () => await Send("请回答你好", test: true));
        Btn(settings, "断开 API", () => { prefs.Online = false; Forget(); Save(); Say("已切换到本地互动"); });
        Btn(settings, "断开并删除本机密钥", () =>
        {
            prefs.Online = false; Forget(); Save(); key.Clear();
            try { vault.Clear(); Say("已清除密钥"); } catch { Say("本机密钥文件删除失败"); }
        });
    }
}

