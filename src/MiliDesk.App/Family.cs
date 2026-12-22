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
        public double NextAim;
        public int X = int.MinValue, Y, Scale;
        public int Frame = -1;
        public string Pose = "";
        public string? Touch;
    }
    bool switching;
    readonly List<Buddy> buddies = [];
    string SkinPath(int id) => Path.Combine(folder, id == 0 ? "active.milipack" : $"companion-{id}.milipack");
    string? Species(int id) => prefs.Family.Kind(id) switch { 0 => null, 1 => RabbitPath, var kind => Path.Combine(Assets, "workshop", $"friend{kind}.milipack") };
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
    void ClearBuddies() { Cut(); EndMeet(); foreach (var b in buddies) b.Window.Close(); buddies.Clear(); }
    void RebuildBuddies()
    {
        ClearBuddies();
        foreach (int id in benchGuests ?? prefs.Family.Outside.Where(prefs.Family.Others.ContainsKey).Take(2).ToArray())
        {
            var state = prefs.Family.Others[id].Pet;
            state.Advance(clock.UtcNow, prefs, clock.Zone);
            Skin? outfit = null;
            try { outfit = Look(id); } catch { Say(english ? "Could not load buddy" : "伙伴外观无法读取"); }
            var work = desktop.Nearest(motion.X, motion.Y).Work;
            var x = motion.X + (buddies.Count == 0 ? -1 : 1) * size * 48;
            if (x > work.R - size * 24) x = motion.X - size * 96;
            if (x < work.L + size * 24) x = motion.X + size * 48 * (1 + buddies.Count);
            if (benchGuests?.Length > 2) x = work.L + work.Width * (buddies.Count + 1d) / (benchGuests.Length + 2);
            var b = new Buddy(id, outfit, new(x, work.B));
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
        TryMeet();
        foreach (var b in buddies)
        {
            var w = b.Window;
            if (desktop.Locked || desktop.Full || hidden || inside || prefs.Trips.Away(b.Id, clock.UtcNow)) { w.Hide(); prefs.Family.Others[b.Id].Pet.Life.Cancel(); b.State.Interrupt(); continue; }
            var pet = prefs.Family.Others[b.Id].Pet;
            if (clock.UtcNow - pet.Last > TimeSpan.FromSeconds(15)) pet.Advance(clock.UtcNow, prefs, clock.Zone);
            var m = b.State;
            int steps = Math.Clamp((int)Math.Round(elapsed / PetEngine.Dt), 1, 5);
            for (int j = 0; j < steps; j++)
            {
                m = engine.Step(m, new(Touch: b.Touch, Night: night, Focus: focus || prefs.Work.Working, Pause: paused, Size: size, Auto: auto, Climb: climb, Needs: pet, Hour: DateTime.Now.Hour, Zone: prefs.KeepClear, Intent: NextAim(pet, m, false, b.Touch, ref b.NextAim)), desktop, Math.Clamp(elapsed / steps, .001, PetEngine.Dt));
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
            foreach (int i in Enumerable.Range(0, Family.Names.Length).Concat(f.Members().Where(n => n >= 100)))
            {
                int id = i; var row = Row(p);
                var name = english ? Family.English[f.Kind(i)] : Family.Names[f.Kind(i)];
                if (i == f.Active) { Label(row, $"★ {prefs.Name} #{id}   {cat.Birthday:MM-dd}   Lv.{cat.Journal.Level}", true); continue; }
                if (!f.Others.TryGetValue(i, out var guest))
                {
                    var input = Field(row, name); input.MaxLength = 12;
                    Btn(row, (english ? "Adopt " : "领养 ") + name, () => { if (f.Adopt(id, input.Text, DateOnly.FromDateTime(DateTime.Today), plan.Rounds)) { Save(); Render(); } });
                }
                else
                {
                    Label(row, $"{guest.Name} #{id}   {guest.Pet.Birthday:MM-dd}  ♥ {f.Bond(id)}");
                    Btn(row, english ? "Select" : "设为主宠", () => { dialog.Close(); SwitchTo(id); }, true);
                    var outside = f.Outside.Contains(id);
                    Btn(row, outside ? (english ? "Rest" : "回家休息") : (english ? "Invite" : "一起出门"), () => { if (f.Invite(id)) { Save(); RebuildBuddies(); Render(); } }).IsEnabled = outside || f.Outside.Count < 2;
                }
            }
            var another = Row(p);
            var type = Add(another, new ComboBox { ItemsSource = english ? Family.English : Family.Names, SelectedIndex = 0 });
            var nameBox = Field(another, "", english ? "Name" : "名字"); nameBox.MaxLength = 12;
            Btn(another, english ? "Adopt another" : "再领养一只", () =>
            {
                if (f.AdoptAnother(type.SelectedIndex, nameBox.Text, DateOnly.FromDateTime(DateTime.Today), plan.Rounds) == null)
                { Say(english ? "Enter a name" : "请填写名字"); return; }
                Save(); Render();
            });
            Btn(p, english ? "Relationships" : "关系与共同经历", Relationships);
        }
        Render(); dialog.ShowDialog();
    }
}
