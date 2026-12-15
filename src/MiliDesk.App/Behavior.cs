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
    bool paused, drag, head;
    Point start;
    double last, sampled, accum;
    string? touch;
    int size = 3;
    bool night, focus = false, auto = true, climb = true;
    Dictionary<string, Action> Options()
    {
        Dictionary<string, Action> items = new()
        {
            [$"{prefs.Name}   心情 {cat.Mood:F0}   饱腹 {cat.Food:F0}"] = () => Open(1),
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
        items["退出"] = Exit;
        return items;
    }
    void Recall()
    {
        SetPass(false); if (hidden) Toggle();
        desktop = probe.Sample();
        var s = desktop.Screens.FirstOrDefault(s => s.Primary) ?? desktop.Screens[0];
        scale = PetEngine.Pixels(s, size);
        motion = new(s.Work.R - 46 * scale, s.Work.B);
        Draw();
    }
    void Draw()
    {
        int k = PetEngine.Pixels(desktop.Nearest(motion.X, motion.Y), size);
        int x = (int)Math.Round(motion.X) - 24 * k, y = (int)Math.Round(motion.Y) - 44 * k;
        if (left != x || top != y || scale != k)
        {
            left = x; top = y; scale = k;
            Native.Place(hwnd, x, y, 48 * k);
        }
        Paint(motion.Pose == "idle" && (cat.Hungry || cat.Mood < 25) ? "sad" : motion.Pose, motion.Pose == "walk" ? motion.Stride * 22 : motion.Age * 1000, motion.Left, motion.Pose == "look" ? motion.Gaze : null);
    }
    bool OnHead(Native.Point p) => pose.Hit(frame, (p.X - left) / (double)scale, (p.Y - top) / (double)scale, mirrored);
    bool Far(Native.Point p) => new Vector(start.X - p.X, start.Y - p.Y).Length > 4 * Native.GetDpiForWindow(hwnd) / 96d;
    void Bind()
    {
        MouseLeftButtonDown += (_, _) =>
        {
            var p = Native.Cursor; start = new(p.X, p.Y); head = OnHead(p);
            grab = new((p.X - left) / (double)scale, (p.Y - top) / (double)scale);
            CaptureMouse(); timer.Interval = TimeSpan.FromMilliseconds(16);
        };
        MouseMove += (_, _) => { if (grab != null && Far(Native.Cursor)) drag = true; };
        MouseLeftButtonUp += (_, _) =>
        {
            var p = Native.Cursor;
            if (grab != null && !drag && !Far(p) && head && OnHead(p)) Stroke();
            else if (grab != null) { drag = true; UpdatePet(PetEngine.Dt); }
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
        if (e.Reason == SessionSwitchReason.SessionLock) probe.Locked = true;
        if (e.Reason == SessionSwitchReason.SessionUnlock) probe.Locked = false;
        Dispatcher.InvokeAsync(() => sampled = 0);
    }
    void Display(object? sender, EventArgs e) => Dispatcher.InvokeAsync(() => sampled = 0);
    void Power(object sender, PowerModeChangedEventArgs e) => Dispatcher.InvokeAsync(() => { accum = 0; last = 0; sampled = 0; });
    void Wake() { prefs.AwakeUntil = clock.UtcNow.AddMinutes(10); Save(); }
    void Stroke() { prefs.Activity.Interaction = clock.UtcNow; Wake(); touch = "pet"; cat.Stroke(clock.UtcNow); Save("pet"); }
    void UpdatePet(double elapsed)
    {
        if (desktop.Full || desktop.Locked || hidden)
        {
            if (IsMouseCaptured) ReleaseMouseCapture();
            if (IsVisible) Hide(); return;
        }
        if (!IsVisible) Show();
        if (grab != null && !drag) return;
        var p = Native.Cursor;
        int k = PetEngine.Pixels(desktop.Nearest(p.X, p.Y), size);
        double x = p.X + (24 - (grab?.X ?? 0)) * k, y = p.Y + (44 - (grab?.Y ?? 0)) * k;
        accum = Math.Min(5 * PetEngine.Dt, accum + elapsed);
        while (accum >= PetEngine.Dt)
        {
            motion = engine.Step(motion, new(drag, x, y, touch, night, focus, paused, size, auto, climb), desktop);
            if (motion.Sound != null) { Play(motion.Sound); touch = null; }
            accum -= PetEngine.Dt;
        }
        Draw();
    }
    void Start()
    {
        Recall();
        if (cat.X is double x && desktop.Screens.Any(s => s.Id == cat.Monitor)) motion = new(x, cat.Y);
        last = settled = clock.Seconds;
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
            prefs.First = false; Say("摸摸我，右键可以聊天和开番茄钟"); Save();
        }
        timer.Tick += (_, _) =>
        {
            double now = clock.Seconds;
            if (now - sampled >= .25 || sampled == 0) { desktop = probe.Sample(); sampled = now; }
            double elapsed = now - last; last = now;
            night = prefs.Sleeping(clock.UtcNow, clock.Zone);
            Pulse(now);
            UpdatePet(elapsed > 1 ? PetEngine.Dt : elapsed);
            timer.Interval = TimeSpan.FromMilliseconds(!IsVisible ? 250 : drag || motion.Moving ? 16 : 75);
        };
        timer.Interval = TimeSpan.FromMilliseconds(50); timer.Start();
    }
    void Finish()
    {
        CloseData();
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
        t.Tick += (_, _) => { var a = actions[(string)list.SelectedItem]; img.Source = new System.Windows.Media.Imaging.BitmapImage(new Uri(System.IO.Path.Combine(Cats, a.Frames[a.Frame(Environment.TickCount64 % a.DurationMs.Sum())]))); };
        window.Closed += (_, _) => t.Stop(); window.Show(); t.Start();
    }
#endif
}









