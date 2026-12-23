using MiliDesk.Core;
using MiliDesk.Windows;
using MiliDesk.Infrastructure;
namespace MiliDesk.App;

internal sealed class Actor : Form
{
    public readonly Care Pet;
    private Motion state;
    public ref Motion State => ref state;
    public string? Touch;
    public SocialStep? Social;
    public bool Held => grab != null;
    readonly PetEngine engine = new(new Seeded(Random.Shared.Next()));
    readonly Session owner;
    readonly Atlas book;
    readonly Surface surface = new();
    const int Capacity = 24;
    readonly Dictionary<string, Bitmap> cache = [];
    readonly Queue<string> keys = new();
    public int Interval => Held || Touch != null || State.Moving || Social != null || State.Interacting ? 16 : State.Sleeping ? 150 : 55;
    Bitmap Decode(string name)
    {
        if (cache.TryGetValue(name, out var cached)) return cached;
        if (keys.Count == Capacity && cache.Remove(keys.Dequeue(), out var old)) old.Dispose();
        using var stream = book.Read(name);
        using var source = new Bitmap(stream);
        var frame = new Bitmap(source);
        cache.Add(name, frame); keys.Enqueue(name);
        return frame;
    }
    ActionSet clip = null!;
    int frame, side;
    bool flipped, drag;
    string? image;
    Point? grab;
    Point press, at;
    double gx, gy;
    readonly TouchGesture gesture = new();
    double Now => Environment.TickCount64 * .001;
    int lastX, lastAngle;
    protected override bool ShowWithoutActivation => true;
    protected override CreateParams CreateParams
    {
        get
        {
            var p = base.CreateParams; p.ExStyle |= 0x08080080; return p;
        }
    }
    public Actor(Care pet, Motion state, Session session)
    {
        Pet = pet; State = state; owner = session;
        book = new(AppContext.BaseDirectory, pet.Kind);
        FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
        StartPosition = FormStartPosition.Manual; Text = pet.Name;
        Native.Pass(Handle, owner.Data.Pass);
    }
    public void Draw(Desktop desk)
    {
        int k = PetEngine.Pixels(desk.Nearest(State.X, State.Y), owner.Data.Size);
        var pos = new Point((int)Math.Round(State.X) - 24 * k, (int)Math.Round(State.Y) - 44 * k);
        clip = book.Clips.GetValueOrDefault(State.Pose) ?? book.Clips["idle"];
        double ms = State.Age * 1000;
        if (clip.Id == "walk") ms = clip.DurationMs.Sum() * State.Stride * desk.Nearest(State.X, State.Y).Dpi / (18 * k);
        frame = clip.Id == "look" ? Math.Min(State.Gaze, clip.Frames.Length - 1) : clip.Frame(ms);
        bool face = clip.Id == "turn" ? !State.Left : State.Left;
        var name = clip.Frames[frame];
        int angle = drag ? (int)Math.Round(gesture.Swing) : 0;
        if (lastAngle != angle || image != name || flipped != face || side != 48 * k)
        {
            var bmp = Decode(name);
            surface.Draw(Handle, pos, 48 * k, bmp, face, angle, (float)(gx * k), (float)(gy * k)); lastAngle = angle;
            image = name; flipped = face; side = k * 48;
        }
        else if (pos != at) Native.Position(Handle, pos.X, pos.Y, side, side);
        at = pos;
        if (!Visible) Show();
    }
    public Point Center => new(at.X + side / 2, at.Y + side / 2);
    public Point Corner => new(at.X + 1, at.Y + 1);
    public void Freeze()
    {
        Capture = false; grab = null; drag = false; Touch = null; Social = null; State.Interrupt();
        if (Visible) Hide();
        image = null;
    }
    public void Tick(Desktop desk, int steps, double speed)
    {
        var cfg = owner.Data;
        var cursor = Cursor.Position;
        if (Held)
        {
            UpdateGesture(cursor, Math.Max(.01, steps * PetEngine.Dt));
            if (!drag) { Draw(desk); return; }
            Touch = null;
        }
        var k = PetEngine.Pixels(desk.Nearest(cursor.X, cursor.Y), cfg.Size);
        int hour = DateTime.Now.Hour;
        for (int j = 0; j < steps; j++)
        {
            State = engine.Step(State, new(drag, cursor.X + (24 - gx) * k, cursor.Y + (44 - gy) * k, Touch, Night: !owner.Benchmark && cfg.Auto && !drag && Touch == null && Pet.Bedtime(hour), Size: cfg.Size, Auto: cfg.Auto, Climb: cfg.Climb, Needs: Pet, PointerSpeed: speed, Hour: hour, Social: Social), desk);
            if (State.Sound is string sound) { if (sound == Touch) Touch = null; owner.Play(sound); }
        }
        Draw(desk);
    }
    void UpdateGesture(Point cursor, double dt)
    {
        double ratio = 96d / Math.Max(96, Native.GetDpiForWindow(Handle));
        gesture.Move((cursor.X - press.X) * ratio, (cursor.Y - press.Y) * ratio, Now, (cursor.X - lastX) * ratio / dt);
        drag = gesture.Dragging; lastX = cursor.X;
    }
    public void Feed()
    {
        if (Held || State.Scene == "meal") return;
        if (Pet.Feeding.Offer(Pet, Now) is { } action) { Touch = action; owner.Save(); }
    }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || side == 0) return;
        StartGesture(e, Cursor.Position);
    }
    void StartGesture(MouseEventArgs e, Point cursor)
    {
        press = cursor; lastX = press.X; grab = e.Location;
        gesture.Begin(clip.Region(frame, e.X * 96d / side, e.Y * 96d / side, flipped), Now); gx = e.X * 48d / side; gy = e.Y * 48d / side; Capture = true;
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right) { owner.Menu(this); return; }
        if (!Held || e.Button != MouseButtons.Left) return;
        EndGesture(Cursor.Position);
    }
    void EndGesture(Point cursor)
    {
        UpdateGesture(cursor, .016);
        if (drag)
        {
            var k = PetEngine.Pixels(owner.World.Nearest(cursor.X, cursor.Y), owner.Data.Size);
            State = engine.Step(State, new(true, cursor.X + (24 - gx) * k, cursor.Y + (44 - gy) * k, Needs: Pet), owner.World);
            var w = owner.World.Nearest(cursor.X, cursor.Y).Work;
            Pet.Habits.Place((State.X - w.L) / Math.Max(1, w.Width));
        }
        Touch = gesture.Release(Pet, Now);
        grab = null; drag = false; Capture = false; owner.Save();
    }
    internal bool CheckAlpha() => surface.CheckAlpha();
    internal void CheckGestures(Desktop desktop)
    {
        Draw(desktop);
        var head = clip.Heads[frame];
        int x = (int)((head[0] + head[2] * .5) * side / 96);
        int y = (int)((head[1] + head[3] * .35) * side / 96);
        if (flipped) x = side - 1 - x;
        Point point = new(at.X + x, at.Y + y);
        StartGesture(new(MouseButtons.Left, 1, x, y, 0), point);
        EndGesture(point); Tick(desktop, 1, 0);
        if (State.Pose != "pet" || Pet.Habits.Pats < 1) throw new Exception("head");
        int pats = Pet.Habits.Pats;
        StartGesture(new(MouseButtons.Left, 1, x, y, 0), point);
        EndGesture(new(point.X - 80, point.Y - 80));
        if (State.Pose != "lift" || Held || Touch != null || Pet.Habits.Pats != pats || Pet.Habits.Drops < 1) throw new Exception("drag");
    }
    protected override void OnMouseCaptureChanged(EventArgs e) { if (!Capture) { grab = null; drag = false; } }
    protected override void Dispose(bool disposing) { if (disposing) { surface.Dispose(); book.Dispose(); foreach (var bitmap in cache.Values) bitmap.Dispose(); cache.Clear(); } base.Dispose(disposing); }
}
