using System.IO;
using System.Media;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Interop;
using MiliDesk.Core;
using MiliDesk.Windows;
using MiliDesk.Infrastructure;
namespace MiliDesk.App;

public sealed partial class Pet
{
    static bool smoke;
    readonly string folder = Path.Combine(smoke ? Path.GetTempPath() : Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), smoke ? Guid.NewGuid().ToString() : "MiliDesk");
    CompanionViewModel model = null!;
    Care cat = null!;
    Preferences prefs = null!;
    Store db = null!;
    readonly Dictionary<string, SoundPlayer> sounds = new();
    double settled, lastLand = -10, second;
    Window? panel, bubble;
    TabControl tabs = null!;
    TextBlock status = null!, note = null!;
    StackPanel chat = null!, today = null!, settings = null!;
    bool erase;
    static SolidColorBrush Brush(string s) => new((Color)ColorConverter.ConvertFromString(s));
    static readonly Brush Ink = Brush("#513D32"), Accent = Brush("#AC491A"), Paper = Brush("#FFF8EE");
    void LoadData()
    {
        Directory.CreateDirectory(folder);
        db = new(Path.Combine(folder, "mili.db"));
        (cat, prefs) = db.Restore(clock);
        english = prefs.English; model = new(cat, prefs);
        size = prefs.Size; auto = !prefs.Still; climb = prefs.Climb;
        foreach (var name in new[] { "land", "pet", "eat", "bell" })
        {
            var player = new SoundPlayer(Path.Combine(Assets, "audio", name + ".wav"));
            player.Load(); sounds.Add(name, player);
        }
        if (cat.Birthday == default) cat.Birthday = cat.Journal.Pages.Keys.DefaultIfEmpty(DateOnly.FromDateTime(DateTime.Today)).Min();
        RestoreSkin(); LoadTools();
    }
    void Save(string? action = null)
    {
        model.Refresh();
        if (motion.X != 0 || motion.Y != 0)
        {
            cat.X = motion.X; cat.Y = motion.Y; cat.Monitor = desktop.Nearest(motion.X, motion.Y).Id;
        }
        _ = db.SaveWorld(cat, prefs, plan, action);
    }
    void CloseData()
    {
        StopVoice(); StopTools();
        bubble?.Close(); panel?.Close();
        foreach (var s in sounds.Values) s.Dispose();
        if (!erase) { Settle(); Save(); }
        try { db.Dispose(); } catch { MessageBox.Show("存档写入失败，请检查磁盘空间。"); }
        if (erase)
        {
            try
            {
                try { DisableOwnStartup(); } catch { MessageBox.Show(english ? "Check startup in Windows settings." : "请在 Windows 设置中检查登录启动项。"); }
                foreach (var file in Directory.GetFiles(folder))
                {
                    var name = Path.GetFileName(file);
                    if (name == "catalog.json" || name.StartsWith("mili.db", StringComparison.Ordinal) || name.StartsWith("companion-") && (name.EndsWith(".milipack") || name.EndsWith(".milipack.tmp")) || name is "secrets.bin" or "secrets.tmp" or "active.milipack" or "active.milipack.tmp") File.Delete(file);
                }
            }
            catch { MessageBox.Show("部分文件无法删除，请检查本地数据目录。"); }
        }
    }
    void Settle()
    {
        double dt = clock.Seconds - settled;
        cat.Advance(clock.UtcNow, prefs, clock.Zone, dt > 30 ? null : dt); settled = clock.Seconds;
    }
    void Pulse(double now)
    {
        if (desktop.Locked || desktop.Full || hidden || consent.Holding && now >= microphoneUntil) StopVoice();
        if (desktop.Locked || desktop.Full || hidden || Traveling) bubble?.Hide();
        if (now - second < 1) return;
        second = now;
        if (now - settled >= 15) { Settle(); Save(); }
        TickTools();
        UpdateJournal(); ShowAim(); TodaySummary();
        UpdateHome();
        if (panel != null)
        {
            model.Refresh();
            if (db.Fault != null) note.Text = "保存失败，请检查磁盘。";
        }
    }
    bool Silent => night || prefs.Quiet || desktop.Full || desktop.Locked || hidden;
    void Play(string id)
    {
        if (Silent || prefs.Mute || smoke || !sounds.ContainsKey(id)) return;
        if (id == "land") { if (clock.Seconds - lastLand < 2) return; lastLand = clock.Seconds; }
        sounds[id].Play();
    }
    void Feed()
    {
        prefs.Activity.Interaction = clock.UtcNow;
        Settle();
        if (!cat.Feed()) { Say("已经吃饱啦"); return; }
        prefs.AwakeUntil = clock.UtcNow.AddMinutes(10); justFed = clock.Seconds + 60; touch = "eat"; cat.Journal.Record("eat", clock.UtcNow.ToLocalTime());
        cat.Bond = Math.Min(100, cat.Bond + 2); Save("eat"); Say("好香呀，给你留一口。");
    }
    void Say(string text, bool force = false)
    {
        if (panel != null) note.Text = Tr(text);
        if (Silent && !force) return;
        bubble?.Close();
        var box = new Border
        {
            CornerRadius = new(12),
            Background = Paper,
            BorderBrush = Brush("#E0BA8C"),
            BorderThickness = new(1),
            Padding = new(12, 7, 12, 7),
            Child = new TextBlock
            {
                Text = Tr(text),
                Foreground = Ink,
                FontSize = 14,
                TextWrapping = TextWrapping.Wrap,
                TextTrimming = TextTrimming.CharacterEllipsis,
                MaxHeight = 42,
                LineHeight = 20
            }
        };
        var win = bubble = new Window
        {
            Content = box,
            Background = Brushes.Transparent,
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
            Topmost = true,
            Width = 235,
            SizeToContent = SizeToContent.Height
        };
        win.SourceInitialized += (_, _) => Native.Pass(new WindowInteropHelper(win).Handle, true);
        win.Show();
        var s = desktop.Nearest(motion.X, motion.Y);
        int width = (int)(235 * s.Dpi), height = (int)(win.ActualHeight * s.Dpi) + 2;
        int x = Math.Clamp(left + 24 * scale - width / 2, s.Work.L, Math.Max(s.Work.L, s.Work.R - width));
        int y = top - height < s.Work.T ? top + 46 * scale : top - height;
        Native.Position(new WindowInteropHelper(win).Handle, x, y, width, height);
        var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(350)) { BeginTime = TimeSpan.FromSeconds(4.65) };
        fade.Completed += (_, _) => { if (bubble == win) { win.Close(); bubble = null; } };
        win.BeginAnimation(OpacityProperty, fade);
    }

    static T Add<T>(Panel p, T element) where T : FrameworkElement
    {
        element.Margin = new(3, 4, 3, 4); p.Children.Add(element); return element;
    }
    static TextBlock Label(Panel p, string text, bool title = false) => Add(p, new TextBlock
    {
        Text = Tr(text),
        TextWrapping = TextWrapping.Wrap,
        FontWeight = title ? FontWeights.Bold : FontWeights.Normal,
        Foreground = title ? Accent : Ink
    });
    static TextBox Field(Panel p, string text = "", string? hint = null)
    {
        var field = Add(p, new TextBox { Text = text, Padding = new(7), BorderBrush = Brush("#D7B997"), ToolTip = hint, MinWidth = 62 });
        if (hint != null) System.Windows.Automation.AutomationProperties.SetName(field, hint);
        return field;
    }
    static WrapPanel Row(Panel p) => Add(p, new WrapPanel());
    static Button Btn(Panel p, string text, Action action, bool strong = false)
    {
        var b = Add(p, new Button
        {
            Content = Tr(text),
            Padding = new(10, 6, 10, 6),
            Background = strong ? Accent : Brush("#FFDEB6"),
            Foreground = strong ? Brushes.White : Ink,
            BorderThickness = new(0),
            Cursor = Cursors.Hand
        });
        b.Click += (_, _) => action(); return b;
    }
    static CheckBox Check(Panel p, string label, bool value, Action<bool> changed)
    {
        var b = Add(p, new CheckBox { Content = Tr(label), IsChecked = value, Foreground = Ink });
        b.Click += (_, _) => changed(b.IsChecked == true); return b;
    }
    void Open(int tab)
    {
        prefs.Activity.Interaction = clock.UtcNow;
        if (panel == null)
        {
            var root = new DockPanel { Margin = new(14) };
            panel = new Window
            {
                Title = "米粒   /   MiliDesk",
                Width = Math.Min(SystemParameters.WorkArea.Width, english ? 720 : 675),
                Height = Math.Min(714, SystemParameters.WorkArea.Height),
                MinWidth = 480,
                MinHeight = 320,
                Background = Paper,
                Foreground = Ink,
                Content = root,
                FontFamily = new("Microsoft YaHei UI"),
                FontSize = prefs.Large ? 17 : 14,
                WindowStartupLocation = WindowStartupLocation.CenterScreen
            };
            var head = new StackPanel(); DockPanel.SetDock(head, Dock.Top); root.Children.Add(head);
            panel.DataContext = model;
            panel.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Theme.xaml") });
            var banner = Row(head);
            var icon = Add(banner, new Image { Source = FrameSource(skin, ActiveActions["idle"].Frames[0]), Width = 42, Height = 42 });
            RenderOptions.SetBitmapScalingMode(icon, BitmapScalingMode.NearestNeighbor);
            status = Label(banner, "", true); status.VerticalAlignment = VerticalAlignment.Center;
            status.SetBinding(TextBlock.TextProperty, nameof(CompanionViewModel.Caption));
            note = Label(head, prefs.Quiet ? "安静模式已开启" : "今天也一起慢慢来。");
            note.MaxHeight = 52; note.TextTrimming = TextTrimming.CharacterEllipsis;
            tabs = new TabControl { TabStripPlacement = Dock.Left, Background = Paper, BorderThickness = new(0), Margin = new(0, 8, 0, 0) };
            root.Children.Add(tabs);
            StackPanel Tab(string title)
            {
                var p = new StackPanel { Margin = new(0, 8, 5, 10) };
                var header = new StackPanel { Orientation = Orientation.Horizontal };
                var art = Add(header, new Image { Source = Sprite("nav" + tabs.Items.Count), Width = 26, Height = 26 });
                RenderOptions.SetBitmapScalingMode(art, BitmapScalingMode.NearestNeighbor);
                Add(header, new TextBlock { Text = Tr(title), VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeights.SemiBold });
                tabs.Items.Add(new TabItem { Header = header, Padding = new(7, 5, 9, 5), Content = new ScrollViewer { Content = p, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } });
                return p;
            }
            var dashboard = Tab("首页"); var pets = Tab("伙伴"); home = Tab("家园"); today = Tab("今日"); chat = Tab("聊天"); var gallery = Tab("工坊"); settings = Tab("设置");
            BuildHub(dashboard, pets, gallery);
            BuildHome(); BuildChat(); BuildToday(); BuildSettings();
            panel.KeyDown += (_, e) => { if (e.Key == Key.Escape) panel.Close(); };
            bool closing = false;
            panel.Closing += (_, e) =>
            {
                StopVoice(); if (closing || exiting || switching || prefs.Still) return;
                e.Cancel = true; closing = true;
                var fade = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(140));
                fade.Completed += (_, _) => panel?.Close();
                panel.BeginAnimation(OpacityProperty, fade);
            };
            panel.Closed += (_, _) => { PanelClosed(); panel = null; Outside(); };
            panel.Show();
        }
        tabs.SelectedIndex = tab switch { 0 => 4, 1 => 3, 2 => 6, 3 => 2, 5 => 1, 6 => 5, _ => 0 }; panel.Activate();
    }
    void BuildSettings()
    {
        Btn(settings, english ? "简体中文" : "English", () =>
        {
            english = prefs.English = !english; Save(); panel!.Close();
        });
        Label(settings, "米粒的生活", true);
        Label(settings, english ? "Offline temperament" : "日常性格 · 离线生效", true);
        var nature = Add(settings, new ComboBox { ItemsSource = english ? new[] { "Clingy", "Aloof", "Foodie", "Timid", "Playful", "Lazy" } : new[] { "黏人", "高冷", "贪吃", "胆小", "调皮", "慵懒" }, SelectedIndex = (int)cat.Temper });
        nature.SelectionChanged += (_, _) => { cat.Temper = (Temper)nature.SelectedIndex; motion.Interrupt(); Save(); };
        Check(settings, english ? "Learn times, toys, petting and preferred side" : "学习互动时段、玩具偏好、摸头和摆放位置", cat.Habits.Enabled, v => { cat.Habits.Enabled = v; Save(); });
        Btn(settings, english ? "Forget habits" : "清除已学的习惯", () => { cat.Habits = new() { Enabled = cat.Habits.Enabled }; Save(); Say(english ? "Habits cleared" : "习惯已清除"); });
        Label(settings, "名字");
        var name = Field(settings, prefs.Name); name.MaxLength = 12;
        Label(settings, "睡觉与起床时间   ·   24 小时制");
        var times = Row(settings);
        var bed = Field(times, prefs.Bed.ToString("HH:mm"), "睡觉"); var rise = Field(times, prefs.Rise.ToString("HH:mm"), "起床");
        Label(settings, "显示大小   ·   2 至 6 倍");
        var zoom = Add(settings, new Slider { Minimum = 2, Maximum = 6, Value = size, TickFrequency = 1, IsSnapToTickEnabled = true });
        Btn(settings, "保存名字、作息和大小", () =>
        {
            if (string.IsNullOrWhiteSpace(name.Text) || !TimeOnly.TryParse(bed.Text, out var a) || !TimeOnly.TryParse(rise.Text, out var b)) { Say("请填写名字和有效时间"); return; }
            Settle(); prefs.Name = name.Text.Trim(); prefs.Bed = a; prefs.Rise = b; size = prefs.Size = (int)zoom.Value; Save(); Say("保存好啦");
        }, true);
        Check(settings, "静音", prefs.Mute, v => { prefs.Mute = v; Save(); });
        Check(settings, "安静模式", prefs.Quiet, v => { prefs.Quiet = v; Save(); });
        Check(settings, "减少动态，停止自主走动", prefs.Still, v => { auto = !(prefs.Still = v); Save(); });
        Check(settings, english ? "Automatic mini theatre" : "偶遇小剧场", prefs.Theatre.Enabled, v => { prefs.Theatre.Enabled = v; Cut(); Save(); });
        Check(settings, english ? "Dream scenes during sleep" : "睡眠时允许梦境小剧场", prefs.Theatre.Dreams, v => { prefs.Theatre.Dreams = v; Cut(); Save(); });
        AirSettings();
        Check(settings, "全屏时自动隐藏", prefs.HideFullscreen, v => { prefs.HideFullscreen = v; sampled = 0; Save(); });
        Check(settings, "攀爬窗口", climb, v => { climb = prefs.Climb = v; Save(); });
        Check(settings, "大字模式", prefs.Large, v => { prefs.Large = v; panel!.FontSize = v ? 17 : 14; Save(); });
        Label(settings, "精力和好感度", true);
        Label(settings, $"精力 {cat.Energy:F0}   好感 {cat.Bond}   好奇心 {cat.Curiosity:F0}");
        Btn(settings, "一起玩逗猫棒", () => { wand = true; Wake(); panel!.Close(); });
        Btn(settings, "创意工坊", Workshop);
        ServiceSettings();
        DeviceSettings();
        Label(settings, "本机存档", true); Label(settings, folder);
        Btn(settings, "清除本机数据并退出", () =>
        {
            if (MessageBox.Show(panel!, english ? "Permanently delete local data, backups, cache, memories and keys? Remote copies are unaffected." : "删除本机存档、备份、缓存、记忆和密钥？无法撤回，已发往服务商的内容不受影响。", english ? "Erase data" : "清除数据", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes) { erase = true; Exit(); }
        });
    }





}
