using System.Windows;
using System.Windows.Input;
using Microsoft.Win32;
using MiliDesk.Windows;
using MiliDesk.Core;
namespace MiliDesk.App;

public sealed partial class Pet
{
    readonly Probe probe = new();
    readonly IClock clock = new Clock();
    readonly PetEngine engine = new(new Seeded(Random.Shared.Next()));
    Motion motion;
    Desktop desktop = null!;
    bool paused, drag, wand;
    string area = "";
    int taps;
    double tapped, speed;
    Native.Point lastPointer;
    Point start;
    double last, sampled, accum;
    string? touch;
    int size = 3;
    bool night, focus = false, auto = true, climb = true;
    Dictionary<string, Action> Options()
    {
        if (onboarding != null) return new() { [english ? "Choose a companion" : "选择伙伴"] = () => onboarding?.Activate(), ["退出"] = Exit };
        Dictionary<string, Action> items = new()
        {
            [english ? model.Caption : $"{prefs.Name}   心情 {cat.Mood:F0}   饱腹 {cat.Food:F0}"] = () => Open(4),
            [wand ? "收起逗猫棒" : "逗猫棒"] = () => { wand = !wand; Wake(); Say(wand ? "在我附近移动鼠标，右键可以收起逗猫棒" : "下次再玩吧！"); },
            [english ? "Family" : "伙伴家庭"] = FamilyMenu,
            [english ? "Expeditions" : "外出探险"] = TravelMenu,
            [english ? "Toys and boundaries" : "玩具与禁入区"] = Playground,
            ["米粒的小屋"] = EnterRoom,
            ["创意工坊"] = () => { Open(6); Workshop(); },
            ["聊天"] = () => Open(0),
            ["喂食"] = Feed,
            ["唤醒十分钟"] = Wake,
            ["今日 · 待办与专注"] = () => Open(1),
            ["开始专注"] = () => Begin(),
            ["天气"] = () => { Open(1); sky.BringIntoView(); },
            ["设置"] = () => Open(2),
            [prefs.Quiet ? "关闭安静模式" : "安静模式"] = () => { prefs.Quiet = !prefs.Quiet; Save(); },
            [prefs.Mute ? "打开声音" : "静音"] = () => { prefs.Mute = !prefs.Mute; Save(); },
            ["找回米粒"] = Recall,
            [hidden ? "显示" : "隐藏"] = Toggle,
            [pass ? "取消穿透" : "完全穿透"] = () => SetPass(!pass),
            [paused ? "继续活动" : "暂停活动"] = () => paused = !paused
        };
#if DEBUG
        items["动作预览"] = Preview;
        items["模拟双屏与攀窗"] = () =>
        {
            var sim = new Desktop([new(new(-1280, 0, 0, 960), new(-1280, 0, 0, 900), 1.5, "模拟副屏"), new(new(0, 0, 1200, 900), new(0, 0, 1200, 840), 1, "模拟主屏")], new(1, new(400, 350, 920, 820)), 0, 0, 0);
            var m = new Motion(328, 840) { Wait = 0 };
            var trace = new List<string>();
            for (int i = 0; i < 680; i++)
            {
                var old = m.Pose;
                m = engine.Step(m, new(), i > 620 ? sim with { Front = null } : sim);
                if (m.Pose != old) trace.Add($"{i} 帧   {m.Pose}   ({m.X:F0}, {m.Y:F0})");
            }
            MessageBox.Show(string.Join(Environment.NewLine, trace));
        };
#endif
        if (prefs.Trips.Current is { } trip) items[english ? "Recall travelers" : "召回探险伙伴"] = () => ComeBack(trip.Id);
        if (show != null) items[english ? "Stop show" : "停止小剧场"] = Cut;
        if (prefs.Landscape.Enabled) items[english ? "Clear effects for 10 min" : "清场十分钟"] = PauseAir;
        items["退出"] = Exit;
        return items;
    }
    Desktop SampleDesktop()
    {
        var sample = probe.Sample();
        return prefs.HideFullscreen ? sample : sample with { Full = false };
    }
    void Recall()
    {
        inside = false; SetPass(false); if (hidden) Toggle();
        desktop = SampleDesktop();
        var s = desktop.Screens.FirstOrDefault(s => s.Primary) ?? desktop.Screens[0];
        scale = PetEngine.Pixels(s, size);
        motion = Exclusion.Avoid(new(s.Work.R - 46 * scale, s.Work.B), desktop, size, prefs.KeepClear);
        Draw();
    }
    void Draw()
    {
        if (motion.NoSpace) { if (IsVisible) Hide(); return; }
        int k = PetEngine.Pixels(desktop.Nearest(motion.X, motion.Y), size);
        int x = (int)Math.Round(motion.X) - 24 * k, y = (int)Math.Round(motion.Y) - 44 * k;
        if (left != x || top != y || scale != k)
        {
            left = x; top = y; scale = k;
            Native.Place(hwnd, x, y, 48 * k);
        }
        Paint(motion.Pose == "idle" && (cat.Hungry || cat.Mood < 25) ? "sad" : motion.Pose, motion.Pose == "walk" ? motion.Stride * 22 : motion.Age * 1000, motion.Left, motion.Pose == "look" ? motion.Gaze : null);
    }
    string Zone(Native.Point p) => pose.Region(frame, 2d * (p.X - left) / scale, 2d * (p.Y - top) / scale, mirrored);
    bool Far(Native.Point p) => new Vector(start.X - p.X, start.Y - p.Y).Length > 4 * Native.GetDpiForWindow(hwnd) / 96d;
    void Bind()
    {
        MouseLeftButtonDown += (_, _) =>
        {
            var p = Native.Cursor; start = new(p.X, p.Y); area = Zone(p);
            grab = new((p.X - left) / (double)scale, (p.Y - top) / (double)scale);
            CaptureMouse(); timer.Interval = TimeSpan.FromMilliseconds(16);
        };
        MouseMove += (_, _) => { if (grab != null && Far(Native.Cursor)) drag = true; };
        MouseLeftButtonUp += (_, _) =>
        {
            var p = Native.Cursor;
            if (grab != null && !drag && !Far(p) && area == Zone(p))
            {
                taps = clock.Seconds - tapped < .65 ? taps + 1 : 1; tapped = clock.Seconds;
                string reaction = cat.React(area, taps);
                if (reaction == "pet") Stroke(); else { Wake(); touch = reaction; }
            }
            else if (grab != null)
            {
                drag = true; UpdatePet(PetEngine.Dt);
                var work = desktop.Nearest(p.X, p.Y).Work;
                cat.Habits.Place((p.X - work.L) / (double)Math.Max(1, work.Width));
            }
            ReleaseMouseCapture();
        };
        LostMouseCapture += (_, _) => { grab = null; drag = false; };
        DpiChanged += (_, _) => { sampled = 0; left = int.MinValue; };
        SystemEvents.SessionSwitch += Session;
        SystemEvents.DisplaySettingsChanged += Display;
        SystemEvents.PowerModeChanged += Power;
    }
    void Session(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionLock) { probe.Locked = true; Dispatcher.InvokeAsync(StopVoice); }
        if (e.Reason == SessionSwitchReason.SessionUnlock) probe.Locked = false;
        Dispatcher.InvokeAsync(() => sampled = 0);
    }
    void Display(object? sender, EventArgs e) => Dispatcher.InvokeAsync(() => { sampled = 0; ClearAir(); Cut(); });
    void Power(object sender, PowerModeChangedEventArgs e) => Dispatcher.InvokeAsync(() => { accum = 0; last = 0; sampled = 0; });
    void Wake() { prefs.AwakeUntil = clock.UtcNow.AddMinutes(10); Save(); }
    void Stroke() { prefs.Activity.Interaction = clock.UtcNow; Wake(); touch = "pet"; cat.Stroke(clock.UtcNow); Save("pet"); }
    Window? toy;
    void UpdateWand(Native.Point p)
    {
        if (!wand || focus || night || paused) { toy?.Hide(); return; }
        if (toy == null)
        {
            var feather = new System.Windows.Shapes.Path { Data = System.Windows.Media.Geometry.Parse("M 2,2 L 20,19 Q 31,8 33,28 Q 19,30 20,19 M 20,19 Q 12,25 17,32 Q 25,28 20,19"), Stroke = Accent, Fill = Brush("#FFB15A"), StrokeThickness = 2 };
            toy = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = System.Windows.Media.Brushes.Transparent, Content = feather, Width = 36, Height = 36, ResizeMode = ResizeMode.NoResize, ShowInTaskbar = false, Topmost = true, ShowActivated = false };
            toy.SourceInitialized += (_, _) => Native.Pass(new System.Windows.Interop.WindowInteropHelper(toy).Handle, true);
        }
        if (!toy.IsVisible) toy.Show();
        Native.Place(new System.Windows.Interop.WindowInteropHelper(toy).Handle, p.X + 3, p.Y + 3, (int)(36 * desktop.Nearest(p.X, p.Y).Dpi));
    }
    void RecordPlay()
    {
        var t = clock.UtcNow.ToLocalTime();
        var prior = cat.Journal.LastPlay; cat.Journal.Record("play", t);
        if (prior != cat.Journal.LastPlay) cat.Habits.Learn(t, false);
    }
    void UpdatePet(double elapsed)
    {
        if (StageTick()) return;
        UpdateAir(); UpdateProp(elapsed); StepBuddies(elapsed);
        if (desktop.Full || desktop.Locked || hidden || Traveling)
        {
            cat.Life.Cancel(); motion.Interrupt(); toy?.Hide(); if (IsMouseCaptured) ReleaseMouseCapture();
            if (IsVisible) Hide(); return;
        }
        if (!IsVisible && !inside && !motion.NoSpace) { Show(); left = int.MinValue; Topmost = false; Topmost = true; }
        if (grab != null && !drag) return;
        var p = Native.Cursor;
        if (elapsed > 0 && lastPointer.X != 0) speed = new Vector(p.X - lastPointer.X, p.Y - lastPointer.Y).Length / elapsed / desktop.Nearest(p.X, p.Y).Dpi;
        lastPointer = p;
        desktop = desktop with { MouseX = p.X, MouseY = p.Y };
        if (!inside) UpdateWand(p);
        int k = PetEngine.Pixels(desktop.Nearest(p.X, p.Y), size);
        double x = p.X + (24 - (grab?.X ?? 0)) * k, y = p.Y + (44 - (grab?.Y ?? 0)) * k;
        accum = Math.Min(5 * PetEngine.Dt, accum + elapsed);
        while (accum >= PetEngine.Dt)
        {
            var prior = motion.Pose;
            var goal = NextAim(cat, motion, true, touch, ref nextAim);
            motion = engine.Step(motion, new(drag, x, y, touch, night, focus || prefs.Work.Working, paused, size, auto && !inside, climb, cat, wand && !inside, speed, DateTime.Now.Hour, carrying || clock.Seconds < meetEnd || cat.Life.Current?.Aim == Aim.Rest ? null : prop, weather?.Rain >= 60, prefs.KeepClear, goal), desktop);
            if (prior == "vault" && motion.Pose == "idle") cat.Journal.Record("climb", clock.UtcNow.ToLocalTime());
            if (prior != motion.Pose && motion.Pose == "chase" && wand) RecordPlay();
            if (motion.Sound == "toy") { if (prop != null) cat.PlayWith(prop.Kind); RecordPlay(); if (prop?.Kind == ToyKind.Treat) { Feed(); RemoveProp(); } }
            if (motion.Sound != null) { Play(motion.Sound); if (motion.Sound == touch) touch = null; }
            accum -= PetEngine.Dt;
        }
        Draw();
    }
    void Start()
    {
        Recall();
        if (cat.X is double x && desktop.Screens.Any(s => s.Id == cat.Monitor))
        {
            var restored = desktop.Nearest(x, cat.Y); int k = PetEngine.Pixels(restored, size);
            motion = Exclusion.Avoid(new(Math.Clamp(x, restored.Work.L + 24 * k, Math.Max(restored.Work.L + 24 * k, restored.Work.R - 24 * k)),
                Math.Clamp(cat.Y, Math.Min(restored.Work.B, restored.Work.T + 44 * k), restored.Work.B)), desktop, size, prefs.KeepClear);
            Draw();
        }
        last = settled = clock.Seconds; nextAim = last + 2.5; RebuildBuddies();
        if (prefs.First)
        {
            if (!prefs.Still)
            {
                var rise = new System.Windows.Media.Animation.DoubleAnimation(Height * .56, 0, TimeSpan.FromMilliseconds(540));
                var move = new System.Windows.Media.TranslateTransform();
                picture.RenderTransformOrigin = new(.5, .5);
                var clip = new System.Windows.Controls.Grid { ClipToBounds = true, RenderTransform = move };
                Content = null; clip.Children.Add(picture); Content = clip;
                move.BeginAnimation(System.Windows.Media.TranslateTransform.YProperty, rise);
                motion.Pose = "blink"; motion.Hold = .33;
            }
            if (!smoke) Dispatcher.BeginInvoke(new Action(() => { if (!exiting) Welcome(); }));
            else prefs.First = false;
        }
        timer.Tick += (_, _) =>
        {
            double now = clock.Seconds;
            if (now - sampled >= .25 || sampled == 0) { desktop = SampleDesktop(); sampled = now; }
            double elapsed = now - last; last = now;
            night = prefs.Sleeping(clock.UtcNow, clock.Zone);
            Pulse(now);
            UpdatePet(elapsed > 1 ? PetEngine.Dt : elapsed);
            timer.Interval = TimeSpan.FromMilliseconds(!IsVisible && !inside ? 250 : wand || drag || motion.Moving || prop is { Kind: ToyKind.Yarn } ball && Math.Abs(ball.Vx) + Math.Abs(ball.Vy) > 2 ? 16 : 75);
        };
        timer.Interval = TimeSpan.FromMilliseconds(50); timer.Start();
    }
    void Finish()
    {
        Cut(); ClearAir(); ClearBuddies(); RemoveProp(); toy?.Close(); CloseData();
        SystemEvents.SessionSwitch -= Session;
        SystemEvents.DisplaySettingsChanged -= Display;
        SystemEvents.PowerModeChanged -= Power;
    }
#if DEBUG
    void Preview()
    {
        var list = new System.Windows.Controls.ComboBox { ItemsSource = actions.Keys, SelectedIndex = 0 };
        var img = new System.Windows.Controls.Image { Width = 240, Height = 240 };
        System.Windows.Media.RenderOptions.SetBitmapScalingMode(img, System.Windows.Media.BitmapScalingMode.NearestNeighbor);
        var grid = new System.Windows.Controls.Grid(); grid.Children.Add(img);
        grid.Children.Add(new System.Windows.Shapes.Line { X1 = 0, X2 = 240, Y1 = 220, Y2 = 220, Stroke = System.Windows.Media.Brushes.Red });
        var panel = new System.Windows.Controls.StackPanel(); panel.Children.Add(list); panel.Children.Add(grid);
        var window = new Window { Content = panel, SizeToContent = SizeToContent.WidthAndHeight, Title = "动作与脚点" };
        var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMilliseconds(50) };
        t.Tick += (_, _) => { var a = actions[(string)list.SelectedItem]; img.Source = FrameSource(null, a.Frames[a.Frame(Environment.TickCount64 % a.DurationMs.Sum())]); };
        window.Closed += (_, _) => t.Stop(); window.Show(); t.Start();
    }
#endif
}
