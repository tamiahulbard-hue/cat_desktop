using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using MiliDesk.Core;
using Microsoft.Win32;
namespace MiliDesk.App;

public sealed partial class Pet
{
    void BuildHub(StackPanel dashboard, StackPanel pets, StackPanel gallery)
    {
        var art = Add(dashboard, new Grid { Height = 210, ClipToBounds = true });
        var backdrop = new Image { Source = Sprite(DateTime.Now.Hour is >= 19 or < 6 ? "night" : "day"), Stretch = Stretch.UniformToFill };
        art.Children.Add(backdrop);
        var hero = new Image { Source = FrameSource(skin, ActiveActions["idle"].Frames[0]), Height = 136, VerticalAlignment = VerticalAlignment.Bottom };
        art.Children.Add(hero);
        RenderOptions.SetBitmapScalingMode(art, BitmapScalingMode.NearestNeighbor);

        Label(dashboard, english ? $"A day with {prefs.Name}" : $"和{prefs.Name}在一起", true).FontSize = 22;
        daySummary = Label(dashboard, "");
        dailyIntent = Label(dashboard, ""); ShowAim();
        var actionsRow = Row(dashboard);
        Btn(actionsRow, "摸摸头", Stroke, true); Btn(actionsRow, "喂食", Feed);
        Btn(actionsRow, english ? "Focus timer" : "专注计时", () => Open(1));
        Btn(actionsRow, "成长 · 日记与成就", ShowJournal);
        Label(dashboard, english ? "Today's moments" : "今日趣事", true);
        dayEvents = Label(dashboard, "");
        var links = Row(dashboard);
        Btn(links, english ? "Trips" : "旅行明信片", TravelMenu);
        Btn(links, english ? "Theatre" : "像素小剧场", TheatreAlbum);
        Btn(links, english ? "Letter" : "伙伴来信", Letter);
        Btn(links, english ? "Play" : "小游戏", Arcade);
        Label(dashboard, english ? "Right-click your pet for quick actions. Click the tray icon to bring your pet back." : "右键打开快捷菜单，左键托盘图标可以取消穿透并找回伙伴。");
        Label(pets, english ? "Your companions" : "伙伴家庭", true).FontSize = 20;
        Label(pets, english ? "Adoption adds a separate save. Switching looks preserves your current pet." : "领养后独立成长，切换外观时保留当前伙伴的经历。");
        var row = Row(pets);
        Btn(row, english ? "Family" : "领养与同屏", FamilyMenu, true);
        Btn(row, english ? "Expeditions" : "外出探险", TravelMenu, true);
        Btn(row, english ? "Relationships" : "关系与共同经历", Relationships);
        Btn(row, english ? "Certificate" : "领养证", Certificate);
        Btn(row, english ? "Toys" : "玩具与禁入区", Playground);
        var portraits = Add(pets, new System.Windows.Controls.Primitives.UniformGrid { Columns = 3 });
        for (int j = 0; j < Family.Names.Length; j++)
        {
            int id = j;
            var card = Add(portraits, new StackPanel { Background = Brush("#F8E9D5") });
            var portrait = Add(card, new Image { Source = Sprite("portrait" + j), Height = 92 });
            RenderOptions.SetBitmapScalingMode(portrait, BitmapScalingMode.NearestNeighbor);
            Btn(card, english ? Family.English[j] : Family.Names[j], FamilyMenu, prefs.Family.Kind(prefs.Family.Active) == id);
        }
        Label(gallery, english ? "Make your own pet" : "创意工坊", true).FontSize = 20;
        Label(gallery, english ? "Start with an idle frame, copy it and paint a blink. Preview the animation and export a .milipack." : "从 idle 开始，复制一帧，画一次眨眼。预览满意后导出 .milipack，再到工坊选择资源包并应用。");
        var options = Row(gallery);
        Btn(options, english ? "Make a companion" : "专属伙伴 · 本地取色", Designer, true);
        Btn(options, english ? "Community" : "社区工坊", Community);
        Btn(options, english ? "New artwork" : "新建像素作品", () => PixelStudio(panel!, null), true);
        Btn(options, english ? "Open workshop" : "导入、预览与更新", Workshop);
        tabs.SelectionChanged += (_, e) =>
        {
            if (e.Source != tabs) return;
            TodaySummary();
            hero.Source = FrameSource(skin, ActiveActions["idle"].Frames[0]);
        };
        TodaySummary();
    }
    TextBlock? daySummary, dayEvents;
    void TodaySummary()
    {
        if (panel == null || daySummary == null || dayEvents == null || tabs.SelectedIndex != 0) return;
        var id = prefs.Family.Active; var now = clock.UtcNow.ToLocalTime();
        daySummary.Text = cat.Highlights(DateOnly.FromDateTime(now.Date)).Describe(english);
        var entries = new List<(DateTimeOffset At, string Text)>();
        void AddLine(DateTimeOffset t, string line) { if (t.ToLocalTime().Date == now.Date) entries.Add((t.ToLocalTime(), line)); }
        foreach (var e in prefs.Family.Encounters.Where(x => x.A == id || x.B == id).TakeLast(4))
            AddLine(e.Utc, $"{PetName(e.A)} × {PetName(e.B)} · {e.Label(english)}");
        foreach (var e in prefs.Theatre.Album.Where(x => x.Lead == id || x.Guest == id).TakeLast(4))
            if (scripts.FirstOrDefault(s => s.Id == e.StoryId) is { } s) AddLine(e.Utc, (english ? "Show · " : "剧场 · ") + (english ? s.En : s.Title));
        foreach (var e in prefs.Trips.Cards.Where(x => x.Trip.Members.Contains(id)).TakeLast(4))
            AddLine(e.Time, Destination(e.Trip.Route) + " · " + Route.All[e.Trip.Route].Item(e.Item, english));
        var lines = entries.OrderByDescending(e => e.At).Take(4).Select(e => $"{e.At:HH:mm}    {e.Text}").ToList();
        if (prefs.Trips.Current is { } trip && trip.Members.Contains(id)) lines.Insert(0, (english ? "Away in " : "正在探险 · ") + Destination(trip.Route) + $" · {trip.Due.ToLocalTime():HH:mm}");
        dayEvents.Text = lines.Count == 0 ? (english ? "Nothing recorded yet. Try a walk or invite a friend." : "今天还没有新记录。可以去森林走走，或邀请一位伙伴。") : string.Join("\n", lines);
    }
    void Certificate()
    {
        var p = new StackPanel { Margin = new(24) };
        var w = Sheet(english ? "Adoption" : "领养证", p, 365); w.Owner = panel;
        p.Background = Brush("#FFE4BA");
        var title = Label(p, "M I L I D E S K    /    " + (english ? "ADOPTION" : "领养证书"), true); title.HorizontalAlignment = HorizontalAlignment.Center;
        var icon = Add(p, new Image { Source = Sprite("portrait" + prefs.Family.Kind(prefs.Family.Active)), Height = 148 });
        RenderOptions.SetBitmapScalingMode(icon, BitmapScalingMode.NearestNeighbor);
        var who = Label(p, prefs.Name, true); who.HorizontalAlignment = HorizontalAlignment.Center; who.FontSize = 26;
        Label(p, $"♥   {cat.Birthday:yyyy.MM.dd}    ·    {(english ? "Together from this day" : "从这一天起，一起长大")}").HorizontalAlignment = HorizontalAlignment.Center;
        Btn(p, english ? "Done" : "收好", w.Close); if (smoke) w.Loaded += (_, _) => w.Close(); w.ShowDialog();
    }
    Window? onboarding;
    void Welcome(bool skip = false)
    {
        var p = new StackPanel { Margin = new(18) };
        var w = Sheet(english ? "Meet your pet" : "初次见面", p, 390); onboarding = w; w.ShowActivated = false;
        var hero = Add(p, new Image { Height = 155, Source = Sprite("toy1") });
        RenderOptions.SetBitmapScalingMode(hero, BitmapScalingMode.NearestNeighbor);
        var select = Add(p, new ComboBox { ItemsSource = english ? Family.English : Family.Names, SelectedIndex = 0, Padding = new(6) });
        var name = Field(p, "米粒"); name.MaxLength = 12;
        var t = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(105) }; int count = 0;
        void Reveal() { t.Stop(); hero.Source = Sprite("portrait" + select.SelectedIndex); }
        t.Tick += (_, _) =>
        {
            if (count >= 15) { Reveal(); return; }
            hero.Source = FrameSource(null, actions[count < 8 ? "boxin" : "leap"].Frames[count % 8]); count++;
        };
        select.SelectionChanged += (_, _) => { name.Text = (string)select.SelectedItem; Reveal(); };
        Check(p, english ? "Reduce motion" : "减少动画", prefs.Still, v => { prefs.Still = v; auto = !v; Reveal(); });
        bool adopted = false;
        var row = Row(p);
        void Adopt()
        {
            if (string.IsNullOrWhiteSpace(name.Text)) return;
            int id = select.SelectedIndex;
            if (id != 0)
            {
                prefs.Family.Active = id;
                cat.Temper = Family.DefaultTemper(id);
                skin = Look(id); frame = -1; Draw();
            }
            prefs.Name = name.Text.Trim(); adopted = true; w.Close();
        }
        Btn(row, english ? "Adopt" : "一起回家", Adopt, true);
        Btn(row, english ? "Skip" : "跳过，使用米粒", w.Close);
        w.Closed += (_, _) => { onboarding = null; t.Stop(); prefs.First = false; Save(); if (adopted && !exiting) Certificate(); };
        if (prefs.Still) Reveal(); else t.Start();
        w.Show();
        if (smoke) { if (skip) w.Close(); else Adopt(); }
    }
    const string RunLocation = @"Software\Microsoft\Windows\CurrentVersion\Run";
    static void DisableOwnStartup()
    {
        if (smoke) return;
        using var key = Registry.CurrentUser.OpenSubKey(RunLocation, true);
        if (key != null && key.GetValue("MiliDesk") as string == "\"" + Environment.ProcessPath + "\"") key.DeleteValue("MiliDesk", false);
    }
    void DeviceSettings()
    {
        Label(settings, english ? "Windows & backups" : "Windows 与备份", true);
        if (!smoke && Environment.ProcessPath is { } exe)
        {
            try
            {
                string command = "\"" + exe + "\"";
                using var existing = Registry.CurrentUser.OpenSubKey(RunLocation);
                bool enabled = existing?.GetValue("MiliDesk") as string == command;
                CheckBox? startup = null;
                startup = Check(settings, english ? "Start this version when I sign in" : "登录 Windows 后启动此版本", enabled, on =>
                {
                    try
                    {
                        using var key = Registry.CurrentUser.CreateSubKey(RunLocation);
                        if (on) key.SetValue("MiliDesk", command);
                        else DisableOwnStartup();
                    }
                    catch { if (startup != null) startup.IsChecked = !on; Say(english ? "Windows denied this change" : "Windows 未允许修改启动设置"); }
                });
            }
            catch { Label(settings, english ? "Startup unavailable" : "登录启动不可用"); }
        }
        Btn(settings, english ? "Back up database" : "备份数据库", async () =>
        {
            string path = Path.Combine(folder, $"mili.db.{DateTime.UtcNow.Ticks}.bak");
            try
            {
                Save(); await db.BackupAsync(path);
                if (!exiting) Say(english ? "Backup saved to data folder" : "备份已保存到存档目录");
            }
            catch { if (!exiting) Say(english ? "Backup failed" : "备份失败"); }
        });
        Label(settings, english ? "Backups exclude keys and artwork. Exit before restoring a backup as mili.db." : "备份不含密钥和外观。恢复前退出程序，保留原档，将备份副本命名为 mili.db。");
    }
}
