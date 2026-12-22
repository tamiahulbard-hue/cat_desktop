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
    public bool Held => grab != null;
    readonly PetEngine engine = new(new Seeded(Random.Shared.Next()));
    readonly Session owner;
    readonly Atlas book;
    readonly Surface surface = new();
    ActionSet clip = null!;
    int frame, side;
    bool flipped, drag;
    string? image;
    Point? grab;
    Point press, at;
    double gx, gy;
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
        frame = clip.Id == "look" ? Math.Min(State.Gaze, clip.Frames.Length - 1) : clip.Frame(State.Pose == "walk" ? State.Stride * 22 : State.Age * 1000);
        var name = clip.Frames[frame];
        if (image != name || flipped != State.Left || side != 48 * k)
        {
            using var stream = book.Read(name);
            using var bmp = new Bitmap(stream);
            surface.Draw(Handle, pos, 48 * k, bmp, State.Left);
            image = name; flipped = State.Left; side = k * 48;
        }
        else if (pos != at) Native.Position(Handle, pos.X, pos.Y, side, side);
        at = pos;
        if (!Visible) Show();
    }
    public Point Center => new(at.X + side / 2, at.Y + side / 2);
    public Point Corner => new(at.X + 1, at.Y + 1);
    public void Freeze()
    {
        Capture = false; grab = null; drag = false; Touch = null; State.Interrupt();
        if (Visible) Hide();
    }
    public void Tick(Desktop desk, int steps, double speed)
    {
        var cfg = owner.Data;
        var cursor = Cursor.Position;
        if (Held && (Math.Abs(cursor.X - press.X) + Math.Abs(cursor.Y - press.Y) > 5)) drag = true;
        var k = PetEngine.Pixels(desk.Nearest(cursor.X, cursor.Y), cfg.Size);
        for (int j = 0; j < steps; j++)
        {
            State = engine.Step(State, new(drag, cursor.X + (24 - gx) * k, cursor.Y + (44 - gy) * k, Touch, Size: cfg.Size, Auto: cfg.Auto, Climb: cfg.Climb, Needs: Pet, PointerSpeed: speed, Hour: DateTime.Now.Hour), desk);
            if (State.Sound is string sound) { if (sound == Touch) Touch = null; owner.Play(sound); }
        }
        Draw(desk);
    }
    public void Feed() { Touch = Pet.Feed() ? "eat" : "pout"; owner.Save(); }
    protected override void OnMouseDown(MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left || side == 0) return;
        press = Cursor.Position; grab = e.Location; gx = e.X * 48d / side; gy = e.Y * 48d / side; Capture = true;
    }
    protected override void OnMouseUp(MouseEventArgs e)
    {
        if (e.Button == MouseButtons.Right) { owner.Menu(this); return; }
        if (grab is not { } point) return;
        if (!drag && Math.Abs(e.X - point.X) + Math.Abs(e.Y - point.Y) < 6)
        {
            Touch = Pet.React(clip.Region(frame, gx * 2, gy * 2, flipped), 1);
            if (Touch == "pet") Pet.Stroke();
        }
        grab = null; drag = false; Capture = false; owner.Save();
    }
    protected override void OnMouseCaptureChanged(EventArgs e) { if (!Capture) { grab = null; drag = false; } }
    protected override void Dispose(bool disposing) { if (disposing) { surface.Dispose(); book.Dispose(); } base.Dispose(disposing); }
}
