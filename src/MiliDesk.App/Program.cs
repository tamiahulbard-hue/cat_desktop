using MiliDesk.Core;
using MiliDesk.Windows;
using MiliDesk.Infrastructure;
using Microsoft.Win32;
using System.Diagnostics;
using System.Media;
namespace MiliDesk.App;

static class Program
{
    [STAThread]
    static int Main(string[] args)
    {
        bool smoke = args.Contains("--smoke");
        Measurement? measurement;
        try { measurement = Measurement.Parse(args); }
        catch (ArgumentException) { return 64; }
        string suffix = smoke ? ".test" : measurement == null ? "" : $".bench{measurement.Pets}";
        using var gate = new Mutex(true, @"Local\MiliDesk.v1" + suffix, out bool first);
        using var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\MiliDesk.show" + suffix);
        if (!first) { signal.Set(); return 0; }
        var folder = smoke || measurement != null ? Path.Combine(AppContext.BaseDirectory, "test-" + Guid.NewGuid().ToString("N")) : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MiliDesk");
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
        try
        {
            using var session = new Session(new(folder), signal, smoke, measurement);
            Application.Run(session);
            return 0;
        }
        catch (Exception ex)
        {
            if (measurement != null) File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "measure-error.log"), ex.ToString());
            else if (smoke) File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), ex.ToString());
            else MessageBox.Show("启动或运行失败。请先备份本机 MiliDesk 目录，检查素材和 pets.json。原文件不会自动重置。", "MiliDesk");
            return 2;
        }
    }
}

internal sealed partial class Session : ApplicationContext
{
    readonly ProfileStore store;
    readonly EventWaitHandle signal;
    public Profile Data { get; }
    readonly Probe probe = new();
    Desktop desktop;
    internal Desktop World => desktop;
    readonly List<Actor> actors = [];
    readonly NotifyIcon tray;
    readonly Icon icon;
    readonly System.Windows.Forms.Timer timer = new() { Interval = 16 };
    readonly Stopwatch time = Stopwatch.StartNew();
    readonly bool smoke;
    double nextMeet, last, accum, nextPoll, nextSave = 30;
    bool hidden, second;
    ContextMenuStrip? menu;
    readonly Dictionary<string, SoundPlayer> sounds = [];
    public Session(ProfileStore store, EventWaitHandle signal, bool smoke, Measurement? options)
    {
        this.store = store; this.signal = signal; this.smoke = smoke;
        Data = store.Load(); desktop = probe.Sample();
        if (options != null) BeginMeasurement(options);
        icon = new(Path.Combine(AppContext.BaseDirectory, "assets", "mili.ico"));
        tray = new() { Icon = icon, Text = "米粒 · 左键找回", Visible = true };
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) Recall(); else if (e.Button == MouseButtons.Right) Menu(actors[0]); };
        Rebuild();
        SystemEvents.SessionSwitch += OnSession;
        timer.Tick += (_, _) => Tick(); timer.Start();
    }
    void OnSession(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionLock) probe.Locked = true;
        if (e.Reason == SessionSwitchReason.SessionUnlock) probe.Locked = false;
    }
    void Rebuild()
    {
        meeting.Cancel(time.Elapsed.TotalSeconds);
        foreach (var a in actors) a.Dispose(); actors.Clear();
        var work = (desktop.Screens.FirstOrDefault(s => s.Primary) ?? desktop.Screens[0]).Work;
        foreach (var pet in Data.Pets)
        {
            double x = pet.X ?? work.L + work.Width * (.72 - actors.Count * .23);
            actors.Add(new(pet, new(x, pet.X == null ? work.B : pet.Y), this));
        }
    }
    void Recall()
    {
        meeting.Cancel(time.Elapsed.TotalSeconds);
        hidden = Data.Pass = false;
        var s = desktop.Screens.FirstOrDefault(x => x.Primary) ?? desktop.Screens[0];
        for (int i = 0; i < actors.Count; i++)
        {
            var a = actors[i]; Native.Pass(a.Handle, false); a.State = new(s.Work.L + s.Work.Width * (.72 - i * .23), s.Work.B);
        }
    }
    public void Save()
    {
        foreach (var a in actors) { a.Pet.X = a.State.X; a.Pet.Y = a.State.Y; }
        try { store.Save(Data); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            if (smoke) throw;
            tray.Text = "米粒 · 存档无法写入，请检查目录权限";
        }
    }
    public void Play(string sound)
    {
        if (smoke || Data.Volume == 0 || sound is not ("eat" or "land" or "pet")) return;
        if (!sounds.TryGetValue(sound, out var player))
        {
            var bytes = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "assets", "audio", sound + ".wav"));
            // All three bundled sounds use our own 16-bit mono PCM writer.
            for (int i = 44; i + 1 < bytes.Length; i += 2)
                BitConverter.TryWriteBytes(bytes.AsSpan(i, 2), (short)(BitConverter.ToInt16(bytes, i) * Data.Volume / 100));
            player = new SoundPlayer(new MemoryStream(bytes, false)); sounds[sound] = player;
        }
        player.Play();
    }
    public void Menu(Actor actor)
    {
        menu?.Dispose(); menu = new ContextMenuStrip();
        int index = actors.IndexOf(actor);
        void Item(string title, Action act) => menu.Items.Add(title, null, (_, _) => act());
        Item("喂食 · " + actor.Pet.Name, actor.Feed);
        void Choose(string text, int slot)
        {
            var group = new ToolStripMenuItem(text);
            for (int i = 0; i < Care.Names.Length; i++)
            {
                int id = i;
                group.DropDownItems.Add(Care.Names[id], null, (_, _) => { Save(); Data.Change(slot, id); Rebuild(); Save(); });
            }
            if (Data.Resting.Count > 0)
            {
                var resting = new ToolStripMenuItem("休息中的伙伴");
                foreach (var saved in Data.Resting)
                    resting.DropDownItems.Add(saved.Name + " · " + Care.Names[saved.Kind], null, (_, _) => { Save(); if (Data.Invite(slot, saved.Id)) { Rebuild(); Save(); } });
                group.DropDownItems.Insert(0, resting);
            }
            menu.Items.Add(group);
        }
        Choose("更换宠物", index);
        if (actors.Count < 3) Choose("添加伙伴", actors.Count);
        if (actors.Count > 1) Item("送回休息", () => { Save(); Data.Rest(index); Rebuild(); Save(); });
        var sizes = new ToolStripMenuItem("宠物大小");
        foreach (int k in new[] { 2, 3, 4, 5 })
        {
            var item = new ToolStripMenuItem(new[] { "小", "中", "大", "特大" }[k - 2]) { Checked = Data.Size == k };
            item.Click += (_, _) => { Data.Size = k; Save(); }; sizes.DropDownItems.Add(item);
        }
        menu.Items.Add(sizes); Item("设置", () => Settings(actor));
        Item(hidden ? "显示" : "隐藏", () => hidden = !hidden);
        Item("退出", ExitThread);
        menu.Show(Cursor.Position);
    }
    readonly Meeting meeting = new();
    void Meet(double now)
    {
        if (actors.Count < 2 || (!meeting.Active && now < nextMeet)) return;
        nextMeet = now + .5;
        int hour = DateTime.Now.Hour;
        var group = actors.Select(a => new Participant(a.Pet, a.State, a.Held || a.Touch != null || (!Benchmark && a.Pet.Bedtime(hour)))).ToArray();
        var steps = meeting.Update(group, desktop, Data.Size, now, Data.Auto && menu?.Visible != true);
        foreach (var a in actors) a.Social = steps.GetValueOrDefault(a.Pet.Id);
    }
    void Tick()
    {
        double now = time.Elapsed.TotalSeconds, dt = now - last; last = now;
        if (signal.WaitOne(0)) { Recall(); second = true; }
        var prior = desktop;
        if (now >= nextPoll) { desktop = probe.Sample(); nextPoll = now + (timer.Interval <= 16 ? .12 : .24); }
        bool off = hidden || desktop.Locked || desktop.Full && Data.HideFull;
        if (smoke) { desktop = desktop with { Full = false }; off = hidden || desktop.Locked; }
        if (off)
        {
            meeting.Cancel(now);
            foreach (var a in actors) if (a.Visible || a.Held) a.Freeze();
            timer.Interval = 250; accum = 0;
            if (Benchmark) SampleMeasurement(now);
            return;
        }
        if (timer.Interval == 250) dt = PetEngine.Dt;
        var p = Native.Cursor;
        double speed = Math.Sqrt(Math.Pow(p.X - prior.MouseX, 2) + Math.Pow(p.Y - prior.MouseY, 2)) / Math.Max(.005, dt);
        desktop = desktop with { MouseX = p.X, MouseY = p.Y, Full = false };
        accum = Math.Min(12 * PetEngine.Dt, accum + dt);
        int steps = (int)(accum / PetEngine.Dt); accum -= steps * PetEngine.Dt;
        Meet(now);
        foreach (var a in actors) a.Tick(desktop, steps, speed);
        timer.Interval = actors.Min(a => a.Interval);
        if (Benchmark && SampleMeasurement(now)) return;
        if (now >= nextSave) { Save(); nextSave = now + 30; }
        if (smoke && now > 2.5) Smoke();
    }
    void Smoke()
    {
        timer.Stop();
        var a = actors.Single();
        if (!second || !a.Visible || !tray.Visible || Native.GetForegroundWindow() == a.Handle) throw new Exception("instance/window");
        bool hit = Native.WindowFromPoint(new() { X = a.Center.X, Y = a.Center.Y }) == a.Handle;
        if (Native.WindowFromPoint(new() { X = a.Corner.X, Y = a.Corner.Y }) == a.Handle) throw new Exception("corner");
        Native.Pass(a.Handle, true);
        if (Native.WindowFromPoint(new() { X = a.Center.X, Y = a.Center.Y }) == a.Handle) throw new Exception("pass");
        Recall();
        Settings(a);
        if (store.Load().Pets[0].Name != "星星") throw new Exception("settings");
        a.Feed(); Save();
        if (store.Load().Pets[0].Food <= 70) throw new Exception("save");
        Data.Change(1, 1); Data.Change(2, 6); Rebuild();
        foreach (var b in actors) b.Tick(desktop, 1, 0);
        if (actors.Any(b => !b.Visible)) throw new Exception("multi");
        foreach (var b in actors) b.Freeze();
        if (actors.Any(b => b.Visible)) throw new Exception("hide");
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), $"ok settings=true second={second} visible=true inactive=true body={hit} corner=true pass=true feed=true save=true multi=true hide=true");
        ExitThread();
    }
    protected override void ExitThreadCore() { timer.Stop(); Save(); base.ExitThreadCore(); }
    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            SystemEvents.SessionSwitch -= OnSession; timer.Dispose(); tray.Visible = false; tray.Dispose(); menu?.Dispose(); icon.Dispose();
            foreach (var a in actors) a.Dispose(); foreach (var sound in sounds.Values) sound.Dispose();
        }
        base.Dispose(disposing);
    }
}
