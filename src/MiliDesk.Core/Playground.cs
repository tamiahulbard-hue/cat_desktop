namespace MiliDesk.Core;

public sealed partial class Preferences { public RectI? KeepClear { get; set; } }
public enum ToyKind { Yarn, Box, Laser, Treat, Butterfly, Teddy }
public sealed class Plaything(ToyKind kind, double x, double y)
{
    public ToyKind Kind => kind;
    public double X = x, Y = y, Vx, Vy;
    public string Response => Kind switch { ToyKind.Box => "boxin", ToyKind.Laser => "laser", ToyKind.Treat => "nibble", ToyKind.Butterfly => "butterfly", ToyKind.Teddy => "hug", _ => "reel" };
    public void Tick(RectI r, double radius, double dt, double dpi)
    {
        double l = r.L + radius, t = r.T + radius, b = Math.Max(t, r.B - radius), right = Math.Max(l, r.R - radius);
        if (Kind == ToyKind.Yarn && dt > 0)
        {
            dt = Math.Min(dt, .08);
            Vy += 900 * dpi * dt; Y += Vy * dt; X += Vx * dt;
            if (Y >= b) { Vy = Vy > 95 * dpi ? -Vy * .52 : 0; Vx *= Math.Exp(-2.3 * dt); }
            if (Y < t) Vy = Math.Abs(Vy) * .6;
            if ((X <= l && Vx < 0) || (X >= right && Vx > 0)) Vx *= -.75;
        }
        X = Math.Clamp(X, l, right); Y = Math.Clamp(Y, t, b);
    }
}
public static class Exclusion
{
    public static Motion Avoid(Motion m, Desktop d, int size, RectI? zone)
    {
        m.NoSpace = false;
        if (zone is not { } r) return m;
        var s = d.Nearest(m.X, m.Y); var w = s.Work; int k = PetEngine.Pixels(s, size), half = 24 * k;
        if (m.X + half <= r.L || m.X - half >= r.R || m.Y + 4 * k <= r.T || m.Y - 44 * k >= r.B) return m;
        var left = r.L - half; var right = r.R + half;
        bool a = left >= w.L + half, b = right <= w.R - half;
        if (!a && !b)
        {
            if (r.B <= w.B - 44 * k && m.Y < w.B) return new(m.X, w.B);
            foreach (var alt in d.Screens.Where(v => v != s))
            {
                var safe = alt.Work; int h = 24 * PetEngine.Pixels(alt, size);
                if (safe.R <= r.L || safe.L >= r.R || safe.B <= r.T || safe.T >= r.B) return new(safe.L + h, safe.B);
            }
            m.NoSpace = true; return m;
        }
        m.X = a && (!b || m.X - left < right - m.X) ? left : right;
        m.Left = m.X == left; m.Anchor = null; m.Side = 0; m.SlideSpeed = m.JumpTime = 0; m.Walking = m.Wrap = false;
        m.Interrupt(); m.Wait = 2; return m;
    }
}
