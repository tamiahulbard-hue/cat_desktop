using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Interop;
using System.IO;
using MiliDesk.Core;
using MiliDesk.Windows;
namespace MiliDesk.App;

public sealed partial class Pet
{
    sealed class Buddy(int id, Skin? skin, Motion start)
    {
        public int Id = id;
        public Skin? Look = skin;
        public Motion State = start;
        public Image Art = new() { RenderTransformOrigin = new(.5, .5) };
        public Window Window = null!;
        public double NextMeeting, NextAim;
        public int X = int.MinValue, Y, Scale;
        public int Frame = -1;
        public string Pose = "";
        public string? Touch;
    }
    bool switching;
    readonly List<Buddy> buddies = [];
    string SkinPath(int id) => Path.Combine(folder, id == 0 ? "active.milipack" : $"companion-{id}.milipack");
    string? Species(int id) => id == 0 ? null : id == 1 ? RabbitPath : Path.Combine(Assets, "workshop", $"friend{id}.milipack");
    Skin? Look(int id)
    {
        string? path = File.Exists(SkinPath(id)) ? SkinPath(id) : Species(id);
        return path == null ? null : ReadPack(ReadBytes(path));
    }
    void SwitchTo(int id)
    {
        if (!prefs.Family.Others.ContainsKey(id)) return;
        switching = true;
        try
        {
            panel?.Close(); Forget(); draft = ""; touch = null; away = false; Settle(); Save();
            cat.Life.Cancel(); cat = prefs.Family.Switch(id, cat, prefs, plan.Rounds);
            cat.Advance(clock.UtcNow, prefs, clock.Zone);
            model = new(cat, prefs); skin = null; RestoreSkin(); unreadable = false; memories = [];
            try { memories = db.Memories(vault, prefs.Family.Key); } catch { unreadable = true; }
            greeting = skin?.Data.Info.Greeting ?? Hello(); frame = -1;
            Recall(); RebuildBuddies(); Save();
        }
        finally { switching = false; }
    }
    void ClearBuddies() { foreach (var b in buddies) b.Window.Close(); buddies.Clear(); }
    void RebuildBuddies()
    {
        ClearBuddies();
        foreach (int id in prefs.Family.Outside.Where(prefs.Family.Others.ContainsKey).Take(2))
        {
            var state = prefs.Family.Others[id].Pet;
            state.Advance(clock.UtcNow, prefs, clock.Zone);
            Skin? outfit = null;
            try { outfit = Look(id); } catch { Say(english ? "Could not load buddy" : "伙伴外观无法读取"); }
            var work = desktop.Nearest(motion.X, motion.Y).Work;
            var x = motion.X + (buddies.Count == 0 ? -1 : 1) * size * 48;
            if (x > work.R - size * 24) x = motion.X - size * 96;
            if (x < work.L + size * 24) x = motion.X + size * 48 * (1 + buddies.Count);
            var b = new Buddy(id, outfit, new(x, work.B)) { NextMeeting = clock.Seconds + 4 + buddies.Count * 8 };
            b.Window = Float(b.Art, pass);
            b.Window.MouseLeftButtonUp += (_, _) => { state.Stroke(clock.UtcNow); b.Touch = "pet"; Save(); };
            b.Window.MouseRightButtonUp += (_, _) => FamilyMenu();
            buddies.Add(b);
        }
    }
    static BitmapSource DecodeFile(string path)
    {
        using var stream = File.OpenRead(path);
        var bitmap = new BitmapImage();
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;
        bitmap.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        bitmap.StreamSource = stream;
        bitmap.EndInit(); bitmap.Freeze(); return bitmap;
    }
    readonly Queue<string> frameKeys = new();
    BitmapSource FrameSource(Skin? look, string file)
    {
        if (look?.Data.Poses.Count > 0) return look.Images[file];
        if (!bitmaps.TryGetValue(file, out var bmp))
        {
            var path = Path.Combine(Cats, file);
            bmp = DecodeFile(File.Exists(path) ? path : Path.Combine(Cats, "idle_0.png"));
            while (frameKeys.Count >= 96) bitmaps.Remove(frameKeys.Dequeue());
            bitmaps[file] = bmp; frameKeys.Enqueue(file);
        }
        return bmp;
    }
    void StepBuddies(double elapsed)
    {
        foreach (var b in buddies)
        {
            var w = b.Window;
            if (desktop.Locked || desktop.Full || hidden || inside) { w.Hide(); prefs.Family.Others[b.Id].Pet.Life.Cancel(); b.State.Interrupt(); continue; }
            var pet = prefs.Family.Others[b.Id].Pet;
            if (clock.UtcNow - pet.Last > TimeSpan.FromSeconds(15)) pet.Advance(clock.UtcNow, prefs, clock.Zone);
            var m = b.State;
            var now = clock.Seconds;
            if (auto && !paused && !drag && !focus && !wand && !night && !m.Interacting && !motion.Interacting && touch == null &&
                m.Anchor == null && motion.Anchor == null && m.Y == motion.Y && now >= b.NextMeeting)
            {
                var distance = Math.Abs(motion.X - m.X);
                if (distance < 48 * scale && distance > 24 * scale)
                {
                    (touch, b.Touch) = prefs.Family.Meet(b.Id, prop != null, desktop.Idle >= 90);
                    m.Left = motion.X < m.X; motion.Left = !m.Left; b.NextMeeting = now + 40;
                }
                else if (!m.Moving)
                {
                    m.Interrupt(); m.Target = motion.X + (motion.X > m.X ? -38 : 38) * scale;
                    m.Left = m.Target < m.X; m.Walking = true; m.Following = m.Wrap = false; m.Cool = 6;
                    b.NextMeeting = now + 2;
                }
            }
            int steps = Math.Clamp((int)Math.Round(elapsed / PetEngine.Dt), 1, 5);
            for (int j = 0; j < steps; j++)
            {
                m = engine.Step(m, new(Touch: b.Touch, Night: night, Focus: focus, Pause: paused, Size: size, Auto: auto, Climb: climb, Needs: pet, Hour: DateTime.Now.Hour, Zone: prefs.KeepClear, Intent: NextAim(pet, m, false, b.Touch, ref b.NextAim)), desktop, Math.Clamp(elapsed / steps, .001, PetEngine.Dt));
                if (m.Sound == b.Touch) b.Touch = null;
            }
            b.State = m;
            if (m.NoSpace) { w.Hide(); continue; }
            if (!w.IsVisible) { b.X = int.MinValue; w.Show(); Native.Pass(new WindowInteropHelper(w).Handle, pass); }
            int k = PetEngine.Pixels(desktop.Nearest(m.X, m.Y), size);
            if (b.X != (int)m.X || b.Y != (int)m.Y || b.Scale != k)
            {
                b.X = (int)m.X; b.Y = (int)m.Y; b.Scale = k;
                Native.Place(new WindowInteropHelper(w).Handle, b.X - 24 * k, b.Y - 44 * k, 48 * k);
            }
            var clips = b.Look?.Data.Poses.Count > 0 ? b.Look.Data.Poses : actions;
            var a = clips.GetValueOrDefault(m.Pose) ?? clips["idle"];
            int index = a.Frame(m.Age * 1000);
            if (b.Frame != index || b.Pose != a.Id)
            {
                b.Frame = index; b.Pose = a.Id;
                b.Art.Source = Decorate(FrameSource(b.Look, a.Frames[index]), a, index, pet, b.Look);
            }
            if (b.Art.RenderTransform is not ScaleTransform flip || (flip.ScaleX < 0) != m.Left) b.Art.RenderTransform = new ScaleTransform(m.Left ? -1 : 1, 1);
        }
    }
    void FamilyMenu()
    {
        var f = prefs.Family;
        var p = new StackPanel { Margin = new(16) };
        var dialog = Sheet(english ? "Family" : "伙伴家庭", p, 475);
        void Render()
        {
            p.Children.Clear();
            Label(p, english ? "Up to three on screen · switch to dress, feed or chat" : "最多三只同屏 · 切换主宠后可换装、喂食和聊天", true);
            for (int i = 0; i < 6; i++)
            {
                int id = i; var row = Row(p);
                var name = english ? Family.English[i] : Family.Names[i];
                if (i == f.Active) { Label(row, $"★ {prefs.Name}   {cat.Birthday:MM-dd}   Lv.{cat.Journal.Level}", true); continue; }
                if (!f.Others.TryGetValue(i, out var guest))
                {
                    var input = Field(row, name); input.MaxLength = 12;
                    Btn(row, (english ? "Adopt " : "领养 ") + name, () => { if (f.Adopt(id, input.Text, DateOnly.FromDateTime(DateTime.Today), plan.Rounds)) { Save(); Render(); } });
                }
                else
                {
                    Label(row, $"{guest.Name}   {guest.Pet.Birthday:MM-dd}  ♥ {f.Bond(id)}");
                    Btn(row, english ? "Select" : "设为主宠", () => { dialog.Close(); SwitchTo(id); }, true);
                    var outside = f.Outside.Contains(id);
                    Btn(row, outside ? (english ? "Rest" : "回家休息") : (english ? "Invite" : "一起出门"), () => { if (f.Invite(id)) { Save(); RebuildBuddies(); Render(); } }).IsEnabled = outside || f.Outside.Count < 2;
                }
            }
        }
        Render(); dialog.ShowDialog();
    }
}
