using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Interop;
using MiliDesk.Core;
using MiliDesk.Windows;
namespace MiliDesk.App;

public sealed partial class Pet
{
    Plaything? prop;
    Window? propWindow;
    bool carrying;
    void RemoveProp() { propWindow?.Close(); propWindow = null; prop = null; carrying = false; }
    static Window Float(Image art, bool passThrough)
    {
        RenderOptions.SetBitmapScalingMode(art, BitmapScalingMode.NearestNeighbor);
        var w = new Window
        {
            Content = art,
            Width = 52,
            Height = 52,
            WindowStyle = WindowStyle.None,
            Background = Brushes.Transparent,
            AllowsTransparency = true,
            ShowInTaskbar = false,
            Topmost = true,
            ShowActivated = false,
            ResizeMode = ResizeMode.NoResize
        };
        w.SourceInitialized += (_, _) => Native.Pass(new WindowInteropHelper(w).Handle, passThrough);
        return w;
    }
    void Spawn(ToyKind kind)
    {
        RemoveProp();
        var item = prop = new(kind, motion.X + (motion.Left ? -1 : 1) * 120, motion.Y - 36);
        var window = propWindow = Float(new Image { Source = Sprite("toy" + (int)kind) }, pass);
        double moved = 0;
        window.MouseLeftButtonDown += (_, _) => { carrying = window.CaptureMouse(); item.Vx = item.Vy = 0; moved = clock.Seconds; };
        window.MouseMove += (_, _) =>
        {
            if (!carrying) return;
            var p = Native.Cursor; var now = clock.Seconds; var dt = Math.Max(.01, now - moved);
            item.Vx = Math.Clamp((p.X - item.X) / dt, -950, 950); item.Vy = Math.Clamp((p.Y - item.Y) / dt, -900, 900);
            item.X = p.X; item.Y = p.Y; moved = now; UpdateProp(0);
        };
        window.MouseLeftButtonUp += (_, _) => { if (clock.Seconds - moved > .09) item.Vx = item.Vy = 0; window.ReleaseMouseCapture(); };
        window.LostMouseCapture += (_, _) => carrying = false;
        window.MouseRightButtonUp += (_, _) => RemoveProp();
        UpdateProp(0);
    }
    void UpdateProp(double dt)
    {
        if (propWindow is not { } w || prop is not { } item) return;
        if (Traveling || hidden || desktop.Full || desktop.Locked || inside || focus || night)
        {
            if (w.IsMouseCaptured) w.ReleaseMouseCapture(); if (w.IsVisible) w.Hide(); return;
        }
        var screen = desktop.Nearest(item.X, item.Y); int radius = (int)(26 * screen.Dpi);
        item.Tick(screen.Work, radius, carrying || paused || !auto ? 0 : dt, screen.Dpi);
        if (!w.IsVisible) { w.Show(); Native.Pass(new WindowInteropHelper(w).Handle, pass); }
        int bob = !carrying && auto && !paused && item.Kind == ToyKind.Butterfly ? (int)(Math.Sin(clock.Seconds * 3) * 10) : 0;
        Native.Place(new WindowInteropHelper(w).Handle, (int)item.X - radius, (int)item.Y - radius + bob, 2 * radius);
    }
    Window Sheet(string title, Panel p, int width = 400)
    {
        var w = new Window { Title = title, Content = new ScrollViewer { Content = p, VerticalScrollBarVisibility = ScrollBarVisibility.Auto }, Width = width, SizeToContent = SizeToContent.Height, MaxHeight = SystemParameters.WorkArea.Height, Background = Paper, FontFamily = new("Microsoft YaHei UI"), FontSize = prefs.Large ? 17 : 14, WindowStartupLocation = WindowStartupLocation.CenterScreen };
        w.Resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri("pack://application:,,,/Theme.xaml") });
        w.PreviewKeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Escape) { e.Handled = true; w.Close(); } };
        return w;
    }
    void Playground()
    {
        var p = new StackPanel { Margin = new(16) };
        var dialog = Sheet(english ? "Playground" : "桌面游乐场", p);
        Label(p, english ? "One toy at a time · drag to move, right-click to clear" : "每次摆放一件 · 左键拖动，右键收起", true);
        var row = Row(p);
        string[] names = english ? ["Yarn", "Box", "Laser", "Snack", "Butterfly", "Teddy"] : ["毛线球", "纸箱", "激光点", "小鱼干", "蝴蝶", "玩偶"];
        foreach (var kind in Enum.GetValues<ToyKind>()) Btn(row, names[(int)kind], () => { dialog.Close(); Wake(); Spawn(kind); });
        Btn(row, english ? "Clear" : "收起玩具", RemoveProp);
        Label(p, english ? "Keep clear · move the pointer to each corner within 3 seconds" : "禁入区 · 点击取点后，3 秒内将鼠标移到相应角落。只记录两个角的位置。");
        var current = Label(p, ""); Native.Point? corner = null;
        current.Text = prefs.KeepClear is { } r ? $"({r.L}, {r.T}) — ({r.R}, {r.B})" : english ? "Off" : "未设置";
        var pick = Add(p, new Button { Padding = new(6), Content = english ? "Set first corner" : "取第一个角" });
        pick.Click += async (_, _) =>
        {
            pick.IsEnabled = false;
            for (int i = 3; i > 0; i--) { current.Text = $"{i} …"; await Task.Delay(1000); if (!dialog.IsVisible) return; }
            var point = Native.Cursor; pick.IsEnabled = true;
            if (corner is { } a)
            {
                var zone = new RectI(Math.Min(a.X, point.X), Math.Min(a.Y, point.Y), Math.Max(a.X, point.X), Math.Max(a.Y, point.Y));
                if (zone.Width < 10 || zone.Height < 10) { current.Text = english ? "Too small" : "区域太小，请重新取点"; return; }
                prefs.KeepClear = zone; Save(); dialog.Close();
            }
            else { corner = point; current.Text = $"({point.X}, {point.Y})"; pick.Content = english ? "Set opposite corner" : "取对角"; }
        };
        Btn(p, english ? "Remove boundary" : "取消禁入区", () => { prefs.KeepClear = null; Save(); dialog.Close(); });
        dialog.ShowDialog();
    }
}
