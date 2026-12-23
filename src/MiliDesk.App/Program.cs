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
        Guid testId = Guid.Empty;
        if (smoke && args.Length > 1 && (args.Length != 2 || !Guid.TryParseExact(args[1], "N", out testId))) return 64;
        string suffix = smoke ? ".test" + testId.ToString("N") : measurement == null ? "" : $".bench{measurement.Pets}";
        using var gate = new Mutex(true, @"Local\MiliDesk.v1" + suffix, out bool first);
        using var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\MiliDesk.show" + suffix);
        if (!first) { signal.Set(); return 0; }
        var folder = smoke || measurement != null ? Path.Combine(AppContext.BaseDirectory, "test-" + (testId == Guid.Empty ? Guid.NewGuid() : testId).ToString("N")) : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MiliDesk");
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
    readonly bool smoke, restarted;
    double nextMeet, last, accum, nextPoll, nextSave = 30;
    bool hidden, second;
    ContextMenuStrip? menu;
    readonly Dictionary<string, SoundPlayer> sounds = [];
    public Session(ProfileStore store, EventWaitHandle signal, bool smoke, Measurement? options)
    {
        this.store = store; this.signal = signal; this.smoke = smoke;
        restarted = smoke && File.Exists(store.FilePath);
        Data = store.Load(); desktop = probe.Sample();
        if (restarted && (!Data.Pass || Data.Pets.Count != 3)) throw new Exception("restart state");
        if (options != null) BeginMeasurement(options);
        icon = new(Path.Combine(AppContext.BaseDirectory, "assets", "mili.ico"));
        tray = new() { Icon = icon, Text = "米粒 · 左键找回", Visible = true };
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) { Recall(); Save(); } else if (e.Button == MouseButtons.Right) Menu(actors[0]); };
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
        nextMeet = time.Elapsed.TotalSeconds + 3;
        var s = desktop.Screens.FirstOrDefault(x => x.Primary) ?? desktop.Screens[0];
        for (int i = 0; i < actors.Count; i++)
        {
            var a = actors[i]; a.Freeze(); Native.Pass(a.Handle, false); a.State = new(s.Work.L + s.Work.Width * (.72 - i * .23), s.Work.B);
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
                var entry = group.DropDownItems.Add(Care.Names[id], null, (_, _) => { Save(); if (Data.Change(slot, id)) { Rebuild(); Save(); } });
                entry.Enabled = slot == Data.Pets.Count || Data.Pets[slot].Kind != id;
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
        if (signal.WaitOne(0)) { Recall(); Save(); second = true; }
        var prior = desktop;
        if (now >= nextPoll) { desktop = probe.Sample(); nextPoll = now + (timer.Interval <= 16 ? .12 : .24); }
        bool off = hidden || probe.Locked || desktop.Locked || desktop.Full && Data.HideFull;
        // Isolated test profiles still exercise rendering on a locked session.
        // OS hit testing is deferred and reported separately by Smoke().
        if (smoke) { desktop = desktop with { Full = false, Locked = false }; off = hidden; }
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
    bool testLocked;
    void Smoke()
    {
        timer.Stop();
        if (!second || !tray.Visible || actors.Any(a => !a.Visible || Native.GetForegroundWindow() == a.Handle)) throw new Exception("instance/window");
        testLocked = Probe.SessionLocked();
        // Move the diagnostic hit targets away from other pets along the taskbar.
        var w = (desktop.Screens.FirstOrDefault(s => s.Primary) ?? desktop.Screens[0]).Work;
        for (int index = 0; index < actors.Count; index++)
        {
            var target = actors[index];
            if (target.State.Y != w.B) throw new Exception("primary work area");
            target.State = new(w.L + w.Width * (.24 + index * .26), w.T + w.Height * .58);
            target.Draw(desktop);
            var testPoint = new Native.Point() { X = target.Center.X, Y = target.Center.Y };
            if (!target.CheckAlpha() || !Native.IsWindowVisible(target.Handle) || !Native.GetWindowRect(target.Handle, out var box) ||
                (box.L + box.R) / 2 != testPoint.X || (box.T + box.B) / 2 != testPoint.Y || (Native.GetWindowLongW(target.Handle, -20) & 32) != 0)
                throw new Exception("window pixels, position or input flags");
            if (!testLocked && Native.WindowFromPoint(testPoint) != target.Handle) throw new Exception("body");
        }
        if (restarted)
        {
            if (actors.Count != 3 || Data.Pass || actors[0].Pet.Name != "星星" || actors[0].Pet.Habits.Pats < 1 ||
                actors[0].Pet.Habits.Drops < 1 || actors[0].Pet.Food <= 60 || actors[0].Pet.X == null)
                throw new Exception("profile after restart");
            Recall();
            LogSmoke("restart=true recall=true restored=true");
            return;
        }
        var a = actors.Single();
        // The opaque point was checked above.
        if (!testLocked && Native.WindowFromPoint(new() { X = a.Corner.X, Y = a.Corner.Y }) == a.Handle) throw new Exception("corner");
        Native.Pass(a.Handle, true);
        if ((Native.GetWindowLongW(a.Handle, -20) & 32) == 0 || !testLocked && Native.WindowFromPoint(new() { X = a.Center.X, Y = a.Center.Y }) == a.Handle) throw new Exception("pass");
        Recall();
        Settings(a);
        if (store.Load().Pets[0].Name != "星星") throw new Exception("settings");
        a.CheckGestures(desktop);
        Recall();
        double before = a.Pet.Food;
        a.Feed(); a.Tick(desktop, 1, 0); Save();
        if (store.Load().Pets[0].Food <= before || a.State.Scene != "meal") throw new Exception("save meal");
        Guid id = a.Pet.Id;
        for (int kind = 0; kind < Care.Names.Length; kind++)
        {
            if (kind == Data.Pets[0].Kind) continue;
            Data.Change(0, kind); Rebuild(); actors[0].Tick(desktop, 1, 0);
            if (!actors[0].Visible || actors[0].Pet.Kind != kind) throw new Exception("switch");
        }
        if (Data.Pets[0].Id != id && !Data.Invite(0, id)) throw new Exception("missing pet");
        if (Data.Pets[0].LegacyId == 100)
        {
            var friend = Data.Resting.Single(p => p.LegacyId == 1);
            if (friend.Name != "一一" || friend.Friends[id] != 7 || Data.Pets[0].Friends[friend.Id] != 7 || !Data.Invite(1, friend.Id)) throw new Exception("legacy");
        }
        else Data.Change(1, 1);
        Data.Change(2, 6); Rebuild(); Recall();
        foreach (var b in actors) b.Tick(desktop, 1, 0);
        if (actors.Count != 3 || actors.Any(b => !b.Visible)) throw new Exception("multi");
        foreach (var b in actors) b.Freeze();
        if (actors.Any(b => b.Visible)) throw new Exception("hide");
        Data.Pass = true;
        LogSmoke("settings=true second=true visible=true inactive=true alpha=true passFlag=true feed=true save=true multi=true hide=true head=true drag=true kinds=12");
    }
    void LogSmoke(string result)
    {
        File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "smoke.log"), "ok " + result + (testLocked ? " physicalHit=deferred_locked" : " physicalHit=passed"));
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
