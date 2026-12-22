using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Input;
using System.Windows.Threading;
using MiliDesk.Core;
namespace MiliDesk.App;

public sealed partial class Pet
{
    void Forest()
    {
        var p = new StackPanel { Margin = new(18) }; var w = Sheet(english ? "Focus forest" : "专注森林", p, 460); w.Owner = panel;
        int count = prefs.Forest.Trees.Count;
        int prior = Math.Max(0, plan.Rounds - count);
        var scene = Add(p, new Grid());
        scene.Children.Add(new Image { Source = Sprite("map0") });
        var layer = LayerCanvas(scene);
        for (int i = 0; i < Math.Min(count, 24); i++)
        {
            var tree = Add(layer, new Image { Source = Sprite("item10"), Width = 18 + i / 8 * 4 });
            Canvas.SetLeft(tree, 2 + i % 8 * 22); Canvas.SetTop(tree, 54 + 16 * (i / 8));
        }
        RenderOptions.SetBitmapScalingMode(scene, BitmapScalingMode.NearestNeighbor);
        Label(p, english ? $"{count} trees · {prior} earlier rounds" : $"新树 {count} 棵 · 历史树林 {prior} 轮", true);
        Label(p, english ? "A new tree after each completed 25-minute session. Showing up to 24." : "完成一轮 25 分钟专注，长出一棵新树。画面最多展示 24 棵。");
        foreach (var g in prefs.Forest.Trees.Values.GroupBy(d => d.ToLocalTime().Date).OrderByDescending(g => g.Key))
            Label(p, $"{g.Key:d}   ·   {g.Count() * 25} min");
        if (smoke) w.Loaded += (_, _) => w.Close(); w.ShowDialog();
    }
    void Arcade()
    {
        var p = new StackPanel { Margin = new(14) }; var w = Sheet(english ? "Games" : "小游戏", p, 624); w.Owner = panel;
        var row = Row(p);
        string[] names = english ? ["Fishing", "Catch", "Jump", "Hide and seek"] : ["钓鱼", "接小鱼", "跳台阶", "躲猫猫"];
        string[] help = english ? ["Wait for the bobber to dip, then click or press Space.", "Move with the pointer or arrows to catch falling fish.", "Jump first with Space or click, then steer with arrows or the pointer.", "Remember the hiding place. After the pet hides, click the box or press 1–9."] :
            ["浮标下沉时，点击画面或按空格收线。", "移动指针或按左右方向键，用篮子接住小鱼。", "先点画面或按空格跳起，再用左右方向键或指针移向下一层。", "记住伙伴的位置，等它藏好后点击纸箱或按数字 1 至 9。"];
        var tip = Label(p, "");
        var board = new Canvas { Width = 288, Height = 116, Background = Ink, ClipToBounds = true };
        RenderOptions.SetBitmapScalingMode(board, BitmapScalingMode.NearestNeighbor);
        Add(p, new Viewbox { Child = board, Height = 231 });
        var status = Label(p, "", true);
        var controls = Row(p);
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(prefs.Still ? 90 : 32) };
        var game = new GameRound(Game.Fishing, new Seeded(1));
        var pool = new List<Image>(); int used = 0;
        double prior = clock.Seconds;
        bool muted = prefs.Mute;
        void DrawGame()
        {
            used = 0;
            void Icon(string sprite, double x, double y, double width, double height)
            {
                if (pool.Count <= used) pool.Add(Add(board, new Image { Stretch = Stretch.Fill }));
                var icon = pool[used++]; icon.Margin = new(0); icon.Visibility = Visibility.Visible;
                icon.Source = Sprite(sprite); icon.Width = width; icon.Height = height;
                Canvas.SetLeft(icon, Math.Round(x)); Canvas.SetTop(icon, Math.Round(y));
            }
            Icon(game.Kind switch { Game.Fishing => "map1", Game.Jump => "map2", Game.Catch => "map4", _ => "room1day" }, 0, 0, 288, 116);
            switch (game.Kind)
            {
                case Game.Fishing:
                    Icon("portrait" + prefs.Family.Kind(prefs.Family.Active), 47, 29, 62, 62);
                    Icon("toy2", 155, game.Bite ? 86 : 65, 22, 22);
                    if (game.Bite) Icon("toy3", 176, 80, 30, 30);
                    break;
                case Game.Catch:
                    Icon("toy3", game.FishX - 10, game.FishY - 10, 20, 20);
                    Icon("toy1", game.X - 19, 86, 38, 30); break;
                case Game.Jump:
                    foreach (var (x, y) in GameRound.Ledges) Icon("item0", x - 30, y - 14, 60, 18);
                    Icon("portrait" + prefs.Family.Kind(prefs.Family.Active), game.X - 15, game.Y - 30, 30, 30); break;
                case Game.Hide:
                    for (int i = 0; i < 9; i++) Icon(game.Hint && game.Slot == i ? "portrait" + prefs.Family.Kind(prefs.Family.Active) : "toy1",
                        i % 3 * 96 + 30, i / 3 * 38, 36, 36); break;
            }
            for (int i = used; i < pool.Count; i++) pool[i].Visibility = Visibility.Hidden;
            string state = game.Finished ? (game.Won ? (english ? "Won · +1 fish" : "达成目标 · 小鱼干 +1") : (english ? "Time's up" : "时间到")) :
                game.Paused ? (english ? "Paused" : "已暂停") : game.Kind == Game.Fishing && game.Bite ? (english ? "Reel!" : "收线！") :
                game.Kind == Game.Hide && game.Hint ? (english ? "Look" : "记住位置") : names[(int)game.Kind];
            status.Text = $"{state}     {game.Points} / {game.Target}     {Math.Ceiling(45 - game.Time)} s";
        }
        void StartGame(Game kind)
        {
            game.Quit(); game = new(kind, new Seeded(Random.Shared.Next())); prior = clock.Seconds;
            tip.Text = help[(int)kind]; if (focus) game.Pause(true); DrawGame(); timer.Start();
        }
        foreach (var kind in Enum.GetValues<Game>()) Btn(row, names[(int)kind], () => StartGame(kind));
        void Pause()
        {
            if (game.Finished) return;
            game.Pause(focus || !game.Paused); prior = clock.Seconds; DrawGame();
        }
        Btn(controls, english ? "Pause / resume" : "暂停或继续", Pause);
        Btn(controls, english ? "Replay" : "重玩", () => StartGame(game.Kind));
        Check(controls, english ? "Mute" : "静音", muted, v => muted = v);
        Btn(controls, english ? "Quit" : "退出", w.Close);
        void PlayMove(int i)
        {
            int score = game.Points; game.Press(i); if (game.Points > score && !muted) Play("pet"); DrawGame();
        }
        board.MouseMove += (_, e) => { if (game.Kind is Game.Catch or Game.Jump) game.AimAt(e.GetPosition(board).X); };
        board.MouseLeftButtonDown += (_, e) => { var pos = e.GetPosition(board); PlayMove(Math.Clamp((int)(pos.Y * 3 / 116), 0, 2) * 3 + Math.Clamp((int)(pos.X / 96), 0, 2)); };
        w.PreviewKeyDown += (_, e) =>
        {
            if (e.Key is Key.Left or Key.Right) game.Move(e.Key == Key.Left ? -1 : 1);
            else if (e.Key == Key.Space) { if (!e.IsRepeat) PlayMove(-1); }
            else if (e.Key >= Key.D1 && e.Key <= Key.D9) { if (!e.IsRepeat) PlayMove(e.Key - Key.D1); }
            else if (e.Key == Key.P) Pause(); else if (e.Key == Key.Escape) return; else return;
            e.Handled = true;
        };
        w.PreviewKeyUp += (_, e) => { if (e.Key is Key.Left or Key.Right) game.Move(0); };
        w.Deactivated += (_, _) => game.Pause(true);
        timer.Tick += (_, _) =>
        {
            var now = clock.Seconds; double dt = now - prior; prior = now;
            if (focus || desktop.Locked || desktop.Full || hidden || dt > 2) game.Pause(true);
            if (game.Paused) { DrawGame(); return; }
            int before = game.Points; game.Tick(dt); if (before != game.Points && !muted) Play("pet");
            if (game.Finished) { timer.Stop(); if (cat.Home.Pay(game)) { Save(); UpdateHome(); } }
            DrawGame();
        };
        w.Closed += (_, _) => { timer.Stop(); game.Quit(); };
        StartGame(Game.Fishing);
        if (smoke) w.Loaded += (_, _) => { foreach (var kind in Enum.GetValues<Game>()) StartGame(kind); w.Close(); };
        w.ShowDialog();
    }
}
