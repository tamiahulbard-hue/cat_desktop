using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using MiliDesk.Core;
using MiliDesk.Windows;
using Forms = System.Windows.Forms;

namespace MiliDesk.App;

public sealed partial class Pet : Window
{
    static readonly string Assets = Path.Combine(AppContext.BaseDirectory, "assets");
    static readonly string Cats = Path.Combine(Assets, "cats", "mili");
    readonly Dictionary<string, ActionSet> actions = ActionSet.Load(Path.Combine(Cats, "actions.json"));
    readonly Dictionary<string, BitmapSource> bitmaps = new();
    readonly Image picture = new() { RenderTransformOrigin = new(.5, .5) };
    readonly Forms.NotifyIcon tray = new();
    readonly DispatcherTimer timer = new();
    nint hwnd;
    int left, top, scale = 3;
    bool pass, hidden;
    Point? grab;
    ActionSet pose = null!;
    int frame;
    bool mirrored;
    [STAThread]
    public static int Main(string[] args)
    {
        Measurement? measurement;
        try { measurement = Measurement.Parse(args); } catch (ArgumentException) { return 64; }
        bool measure = measurement != null;
        smoke = args.Contains("--smoke") || measure;
        string suffix = measure ? ".measure" + measurement!.Pets + "." + typeof(Pet).Assembly.GetName().Version : smoke ? ".smoke" : "";
        using var gate = new Mutex(true, @"Local\MiliDesk.v1" + suffix, out bool first);
        using var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\MiliDesk.show" + suffix);
        if (!first) { if (measure) return 65; signal.Set(); return 0; }
        System.Windows.Forms.Application.EnableVisualStyles();
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        // Provide an ordinary foreground window even on machines running a fullscreen application.
        Window? host = smoke && !measure ? new Window { Title = "MiliDesk · 输入焦点测试", Width = 300, Height = 130, Content = new TextBox { Text = "MiliDesk smoke test" } } : null;
        host?.Show(); host?.Activate();
        var previous = Native.GetForegroundWindow();
        Pet pet;
        try { pet = new Pet(); }
        catch (Exception)
        {
            if (!smoke) MessageBox.Show("无法打开米粒。请检查程序文件和本机存档。原档会保留，可关闭后从备份恢复，或移走 MiliDesk 数据目录再启动。", "MiliDesk");
            return 2;
        }
        bool recalled = false;
        var callback = ThreadPool.RegisterWaitForSingleObject(signal, (_, _) => app.Dispatcher.BeginInvoke(new Action(() => { recalled = true; pet.Recall(); })), null, -1, false);
        pet.Show();
        pet.Start();
        if (measurement != null) pet.BeginMeasurement(measurement);
        if (args.Contains("--smoke"))
        {
            bool initiallyFull = pet.desktop.Full;
            bool hiddenOnFull = false;
            var switchMode = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(600) };
            switchMode.Tick += (_, _) =>
            {
                switchMode.Stop(); hiddenOnFull = pet.desktop.Full && !pet.IsVisible;
                pet.prefs.HideFullscreen = false; pet.sampled = 0;
            };
            switchMode.Start();
            var end = new DispatcherTimer { Interval = TimeSpan.FromSeconds(2) };
            end.Tick += (_, _) =>
            {
                end.Stop();
                // Avoid clicking through a different topmost window during the smoke test.
                var work = pet.desktop.Nearest(pet.motion.X, pet.motion.Y).Work;
                foreach (var fraction in new[] { .32, .5, .68, .8 })
                {
                    pet.motion = new(work.L + work.Width * fraction, work.B);
                    pet.Draw();
                    var pt = new Native.Point { X = pet.left + 24 * pet.scale, Y = pet.top + 28 * pet.scale };
                    if (Native.WindowFromPoint(pt) == pet.hwnd) break;
                }
                var h = pet.pose.Heads[pet.frame];
                int hx = h[0] + h[2] / 2;
                var center = new Native.Point { X = pet.left + (pet.mirrored ? 95 - hx : hx) * pet.scale / 2, Y = pet.top + (h[1] + h[3] / 2) * pet.scale / 2 };
                var actual = pet.picture.PointToScreen(new Point(pet.picture.ActualWidth * hx / 96, pet.picture.ActualHeight * (h[1] + 22) / 96));
                bool aligned = Math.Abs(actual.X - center.X) < 3 && Math.Abs(actual.Y - center.Y) < 3;
                var layer = Native.WindowFromPoint(center);
                bool opaque = layer == pet.hwnd;
                bool clear = Native.WindowFromPoint(new() { X = pet.left + 1, Y = pet.top + 1 }) != pet.hwnd;
                bool focus = previous == Native.GetForegroundWindow();
                bool inactive = Native.GetForegroundWindow() != pet.hwnd;
                pet.SetPass(true);
                bool pass = Native.WindowFromPoint(center) != pet.hwnd;
                var spot = pet.motion;
                pet.Recall();
                bool recalledToWork = pet.IsVisible && !pet.pass && work.Distance(pet.motion.X, pet.motion.Y) == 0;
                pet.motion = spot; pet.Draw();
                bool recovered = recalledToWork && Native.WindowFromPoint(center) == pet.hwnd;
                File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"),
                    $"aligned={aligned} occluded={layer != 0 && !opaque} initiallyFull={initiallyFull} hiddenOnFull={hiddenOnFull} full={pet.desktop.Full} visible={pet.IsVisible} second={recalled} body={opaque} corner={clear} sameFocus={focus} inactive={inactive} pass={pass} recovered={recovered}");
                var menu = pet.tray.ContextMenuStrip!;
                menu.Show(new System.Drawing.Point(pet.left, pet.top));
                bool menuOk = menu.Visible && menu.Items.Count > 5;
                menu.Close();
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" menu={menuOk}");
                english = pet.prefs.English = true; pet.Open(3); pet.cat.Home.Equip(1); pet.frame = -1; pet.Draw();
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" room={pet.roomCat.Source != null && pet.scenery.Source != null}");
                pet.Open(2); pet.Open(1);
                var todo = new Todo(Guid.NewGuid(), "演示", null);
                pet.plan.Todos.Add(todo); pet.Begin(todo.Id);
                pet.night = false; pet.motion = new(pet.motion.X, pet.desktop.Nearest(pet.motion.X, pet.motion.Y).Work.B);
                pet.UpdatePet(.04);
                bool reading = pet.pose.Id == "read";
                pet.plan.Current = pet.plan.Current! with { End = DateTimeOffset.UtcNow.AddSeconds(-1) };
                pet.TickTools();
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" diary={pet.cat.Journal.FocusMinutes == 25}");
                bool done = pet.plan.Current.Finished && pet.plan.Last.Contains("休息");
                pet.Begin(rest: true);
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" read={reading} done={done} break={pet.plan.Current.Phase} todoOpen={todo.Done == null}");
                pet.Open(0);
                var pack = ReadBytes(pet.RabbitPath);
                pet.ApplySkin(pet.ReadPack(pack), pack);
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" rabbit={pet.skin?.Data.Poses.Count == 47}");
                pet.Workshop();
                pet.PixelStudio(pet.panel!, null);
                pet.ApplySkin(null, null);
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" reset={pet.skin == null && !File.Exists(pet.CustomPath)}");
                var f = pet.prefs.Family;
                foreach (int id in new[] { 2, 3 }) { f.Adopt(id, Family.Names[id], DateOnly.FromDateTime(DateTime.Today), 1); f.Invite(id); }
                pet.RebuildBuddies(); pet.StepBuddies(.02);
                bool both = pet.buddies.Count == 2 && pet.buddies.All(b => b.Art.Source != null || pet.desktop.Full);
                pet.SwitchTo(2); pet.SwitchTo(0);
                int adopted = f.AdoptAnother(0, "Twin", DateOnly.FromDateTime(DateTime.Today), 1)!.Value;
                pet.SwitchTo(adopted); pet.Certificate(); pet.Relationships(); pet.SwitchTo(0);
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" family={both && f.Active == 0}");
                pet.Open(4); pet.Open(5); pet.Open(6); pet.Open(3);
                foreach (int id in Enumerable.Range(0, House.RoomCount)) { pet.cat.Home.Room = id; pet.cat.Home.Place(7, 100, 75); pet.UpdateHome(); pet.RefreshLayout(); }
                foreach (var id in Enum.GetValues<ToyKind>()) { pet.Spawn(id); pet.UpdateProp(.03); pet.RemoveProp(); }
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" hub={pet.tabs.Items.Count == 7 && pet.furnishings.Children.Count == 1}");
                pet.prefs.Landscape.Enabled = true; pet.prefs.Quiet = false; pet.night = pet.focus = pet.paused = false;
                foreach (var mode in Enum.GetValues<Season>()) { pet.ClearAir(); pet.prefs.Landscape.Scene = mode; pet.UpdateAir(); }
                var fxOk = pet.air?.IsVisible == true;
                pet.prefs.Landscape.Enabled = false; pet.UpdateAir();
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" effects={fxOk && pet.air == null}");
                bool theatre = pet.scripts.Length == 30 && pet.scripts.All(s => pet.Compose(s, pet.skin, pet.buddies.First().Look, 42).Length == 30);
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" theatre={theatre}");
                var sceneFrames = pet.Compose(pet.scripts[0], pet.skin, pet.buddies.First().Look, 42);
                var path = Path.Combine(AppContext.BaseDirectory, "scene.gif"); WriteGif(path, sceneFrames);
                using (var stream = File.OpenRead(path))
                {
                    var decoder = new GifBitmapDecoder(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad);
                    File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" gif={decoder.Frames.Count == 30 && decoder.Frames.All(f => f.PixelWidth == 192 && f.PixelHeight == 116 && f.Metadata is BitmapMetadata m && (ushort)m.GetQuery("/grctlext/Delay") == GifTiming.Delay)}");
                }
                pet.LaunchTrip([0, 2], 1, 0, true); pet.TravelMenu();
                var trip = pet.prefs.Trips.Current!;
                pet.TickTravel(trip.Due, null); pet.TickTravel(trip.Due, null);
                pet.TravelMenu(); pet.Arcade(); pet.Forest();
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" grove={pet.prefs.Forest.Trees.Count == 1}");
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" travel={pet.prefs.Trips.Cards.Count == 1 && pet.prefs.Trips.Current == null}");
                bool world = true;
                foreach (var id in Enumerable.Range(6, 6)) { var animal = pet.Look(id); world &= animal != null && animal.Data.Poses.Count >= 30; }
                pet.cat.Home.Fish = 250;
                for (int i = 0; i < House.FurnitureCount; i++) { world &= pet.cat.Home.Place(i, 20, 32); pet.UseFurniture(i); world &= pet.actions.ContainsKey(pet.touch!); }
                pet.RefreshLayout();
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" world={world && pet.furnishings.Children.Count == 80}");
                pet.touch = null;
                pet.Community(); pet.Letter(); pet.Notebook(); pet.Designer();
                var sample = ReferencePhoto(Path.Combine(Assets, "studio", "fxSun0.png"));
                var design = pet.MakeCoat(new Coat(true), "Cocoa");
                File.WriteAllBytes(Path.Combine(AppContext.BaseDirectory, "sample-dog.png"), PoseCell(new Coat(true), "walk", 2).Png());
                File.WriteAllBytes(Path.Combine(AppContext.BaseDirectory, "sample-cat.png"), PoseCell(new Coat(), "pet", 3).Png());
                var dog = pet.AdoptDesign(3, "Cocoa", design);
                var packOk = pet.Look(dog)?.Data.Poses.Count == Coat.Clips.Length && sample.W == 24;
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" coat={packOk}");
                pet.switching = true; pet.panel?.Close(); pet.switching = false;
                pet.Welcome(); pet.Welcome(true);
                File.AppendAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $" adoption={!pet.prefs.First && pet.prefs.Family.Active == 0}");
                pet.Exit();
            };
            end.Start();
        }
        int result = app.Run();
        callback.Unregister(null);
        return result;
    }

    Pet()
    {
        LoadData();
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ShowInTaskbar = false; ShowActivated = false; Topmost = true; ResizeMode = ResizeMode.NoResize;
        Width = Height = 144; Content = picture; Title = "MiliDesk";
        RenderOptions.SetBitmapScalingMode(picture, BitmapScalingMode.NearestNeighbor);
        SourceInitialized += (_, _) => { hwnd = new WindowInteropHelper(this).Handle; SetPass(false); };
        tray.Icon = new System.Drawing.Icon(Path.Combine(Assets, "mili.ico"));
        tray.Text = english ? "MiliDesk · click to recall" : "米粒 · 左键找回";
        tray.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) Recall(); };
        var menu = new Forms.ContextMenuStrip();
        menu.Opening += (_, e) =>
        {
            foreach (var old in menu.Items.Cast<Forms.ToolStripItem>().ToArray()) old.Dispose();
            menu.Items.Clear();
            foreach (var item in Options()) menu.Items.Add(Tr(item.Key), null, (_, _) => item.Value());
            e.Cancel = false;
        };
        tray.ContextMenuStrip = menu; tray.Visible = true;
        MouseRightButtonUp += (_, _) => menu.Show(Forms.Cursor.Position);
        Closing += (_, e) => { if (!exiting) { e.Cancel = true; Toggle(); } };
        Bind();
    }
    void Paint(string id, double ms, bool mirror = false, int? forced = null)
    {
        var a = ActiveActions.GetValueOrDefault(id) ?? ActiveActions["idle"];
        int index = forced != null && a.Id == id ? Math.Clamp(forced.Value, 0, a.Frames.Length - 1) : a.Frame(ms);
        if (pose == a && frame == index && mirror == mirrored) return;
        pose = a; frame = index; mirrored = mirror;
        string file = a.Frames[index];
        picture.Source = Decorate(FrameSource(skin, file), a, index);
        if (panel != null && roomCat != null) roomCat.Source = picture.Source;
        picture.RenderTransform = new ScaleTransform(mirror ? -1 : 1, 1);
    }
    void SetPass(bool value) { foreach (var b in buddies) if (b.Window.IsLoaded) Native.Pass(new WindowInteropHelper(b.Window).Handle, value); pass = value; Native.Pass(hwnd, value); if (propWindow is { IsLoaded: true }) Native.Pass(new WindowInteropHelper(propWindow).Handle, value); }
    void Toggle() { hidden = !hidden; if (hidden || Traveling) Hide(); else Show(); }
    bool exiting;
    void Exit()
    {
        if (exiting) return;
        exiting = true; timer.Stop(); Finish();
        tray.Visible = false; tray.ContextMenuStrip?.Dispose(); tray.Dispose();
        Application.Current.Shutdown();
    }
}
