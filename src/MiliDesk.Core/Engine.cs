namespace MiliDesk.Core;

public struct Motion(double x, double y)
{
    public double X = x, Y = y, V, Target = x, Wait = 3, Near, Cool, Age, Stride, Hold;
    public string Pose = "idle";
    public int Side, Gaze;
    public Platform? Anchor;
    public bool Left, Bounced, Walking, Sleeping, Following;
    public string? Sound;
    public bool Moving => Walking || Pose is "lift" or "fall" or "land" or "climb" or "vault";
}
public record Input(bool Drag = false, double X = 0, double Y = 0, string? Touch = null, bool Night = false, bool Focus = false, bool Pause = false, int Size = 3, bool Auto = true, bool Climb = true);
public static class Schedule
{
    public static bool Asleep(TimeOnly time, TimeOnly start, TimeOnly end) => start != end && time.IsBetween(start, end);
}
public sealed class PetEngine(IRandomSource random)
{
    public const double Dt = 1d / 60;
    public static int Pixels(ScreenInfo s, int size) => Math.Max(1, (int)Math.Round(s.Dpi * size));
    public static Platform? First(double x, double y, double nextX, double nextY, double half, params Platform[] ledges)
    {
        if (nextY <= y) return null;
        Platform? best = null;
        foreach (var p in ledges)
        {
            var r = p.Area;
            if (r.T < y || r.T > nextY || best?.Area.T <= r.T) continue;
            double at = x + (nextX - x) * (r.T - y) / (nextY - y);
            if (at - half >= r.L && at + half <= r.R) best = p;
        }
        return best;
    }
    public Motion Step(Motion m, Input input, Desktop d, double dt = Dt)
    {
        m.Sound = null;
        if (d.Locked || d.Full) return m;
        var screen = d.Nearest(input.Drag ? input.X : m.X, input.Drag ? input.Y : m.Y);
        var w = screen.Work;
        double dpi = screen.Dpi, k = Pixels(screen, input.Size), h = 44 * k, b = 24 * k;
        double lo = w.L + b, hi = Math.Max(lo, w.R - b), ceiling = Math.Min(w.B, w.T + h);
        double speed = 52 * dpi * dt;
        m.Age += dt;
        m.Cool -= dt;
        m.Hold -= dt;
        Motion Pose(string id, double hold = 0)
        {
            if (m.Pose != id || hold > 0) m.Age = 0;
            m.Pose = id;
            if (hold > 0) m.Hold = hold;
            return m;
        }
        if (input.Drag)
        {
            m.X = input.X; m.Y = input.Y; m.Anchor = null; m.Side = 0; m.Walking = m.Bounced = false; m.Hold = m.V = 0;
            return Pose("lift");
        }
        bool fits = d.Front is { Area: var r } && r.T >= ceiling && r.T < w.B && r.Width >= 2 * b && r.B > r.T && r.L >= w.L && r.R <= w.R;
        if (m.Anchor is Platform prev)
        {
            if (fits && d.Front is Platform p && p.Handle == prev.Handle && Math.Abs(p.Area.L - prev.Area.L) < 350 * dpi && Math.Abs(p.Area.T - prev.Area.T) < 350 * dpi)
            {
                m.X += m.Side > 0 ? p.Area.R - prev.Area.R : p.Area.L - prev.Area.L;
                m.Y += p.Area.T - prev.Area.T;
                m.Anchor = p;
                bool valid = m.Side == 0 ? m.X >= p.Area.L + b && m.X <= p.Area.R - b :
                    m.Y <= p.Area.B + b && m.Y <= w.B && m.X >= lo && m.X <= hi;
                if (!valid) m.Anchor = null;
            }
            else m.Anchor = null;
            if (m.Anchor == null) { m.Side = 0; m.Walking = false; m.V = m.Hold = 0; m.Bounced = false; }
        }
        m.X = Math.Clamp(m.X, lo, hi); m.Y = Math.Clamp(m.Y, ceiling, w.B);
        if (m.Anchor == null && (m.Y < w.B || m.V != 0 || m.Pose == "lift"))
        {
            m.Walking = false; m.Hold = 0;
            m.V = Math.Min(1100 * dpi, m.V + 1500 * dpi * dt);
            double next = m.Y + m.V * dt;
            var hit = fits ? First(m.X, m.Y, m.X, next, b, d.Front!) : null;
            if (hit != null || next >= w.B)
            {
                m.Y = hit?.Area.T ?? w.B;
                if (!m.Bounced && m.V > 160 * dpi)
                {
                    m.Bounced = true; m.V *= -.16; m.Sound = "land"; return Pose("fall");
                }
                m.Anchor = hit; m.V = 0; m.Bounced = false; m.Wait = 2;
                return Pose("land", .3);
            }
            m.Y = next; return Pose("fall");
        }
        if (input.Touch != null && m.Side == 0)
        {
            m.Walking = false; m.Sound = input.Touch;
            return Pose(input.Touch, input.Touch switch { "eat" => 1.02, "stretch" => .93, _ => .55 });
        }
        if (m.Hold > 0 && m.Pose is "land" or "eat" or "pet" or "stretch" or "blink" or "turn") return m;
        if (input.Night && m.Side == 0)
        {
            m.Walking = false;
            if (m.Anchor != null) { m.Anchor = null; m.Y += 1; return Pose("fall"); }
            m.Sleeping = true; return Pose("sleep");
        }
        if (m.Sleeping) { m.Sleeping = false; return Pose("stretch", .93); }
        if (m.Side != 0 && m.Anchor is Platform wall)
        {
            if (m.Pose != "vault")
            {
                m.Y = Math.Max(wall.Area.T, m.Y - speed);
                return Pose(m.Y > wall.Area.T ? "climb" : "vault");
            }
            m.X -= m.Side * 2 * b / 33;
            if (m.Age < .55) return m;
            m.X = m.Side < 0 ? wall.Area.L + b : wall.Area.R - b;
            m.Side = 0; m.Wait = 6; return Pose("idle");
        }
        if (input.Focus || input.Pause || !input.Auto) { m.Walking = false; return Pose(input.Focus ? "read" : "idle"); }
        if (m.Anchor is Platform platform) { lo = platform.Area.L + b; hi = platform.Area.R - b; }
        double dx = d.MouseX - m.X, dy = d.MouseY - m.Y + 22 * k;
        bool near = dx * dx + dy * dy < 280 * 280 * dpi * dpi;
        m.Near = near ? m.Near + dt : 0;
        m.Wait -= dt;
        if (m.Walking)
        {
            m.Target = Math.Clamp(m.Target, lo, hi);
            double delta = m.Target - m.X;
            if (Math.Abs(delta) <= speed || (m.Following && (!near || Math.Abs(dx) <= 64 * dpi)))
            {
                m.Walking = false; m.Wait = random.Next(6, 19); return Pose("idle");
            }
            m.X += Math.Sign(delta) * speed; m.Stride += speed / dpi; return Pose("walk");
        }
        if (near)
        {
            m.Gaze = Math.Abs(dx) + Math.Abs(dy) < 20 ? 0 : Math.Abs(dx) > Math.Abs(dy) ? dx < 0 ? 1 : 2 : dy < 0 ? 3 : 4;
            if (m.Left && m.Gaze is 1 or 2) m.Gaze = 3 - m.Gaze;
            if (m.Near >= 1 && m.Cool <= 0 && Math.Abs(dx) > 70 * dpi)
            {
                m.Cool = 10;
                if (random.Next(0, 2) == 0)
                {
                    m.Target = Math.Clamp(d.MouseX - Math.Sign(dx) * 64 * dpi, lo, hi);
                    m.Following = m.Walking = true; m.Left = m.Target < m.X;
                }
            }
            return Pose("look");
        }
        if (m.Hold > 0 && d.Idle >= 90) return m;
        if (m.Wait <= 0)
        {
            m.Wait = random.Next(6, 19);
            if (m.Anchor == null && fits && input.Climb && d.Front is Platform f && f.Area.B + b >= m.Y)
            {
                int side = m.X < (f.Area.L + f.Area.R) / 2 ? -1 : 1;
                double dest = side < 0 ? f.Area.L - b : f.Area.R + b;
                if (dest >= lo && dest <= hi && Math.Abs(dest - m.X) < 180 * dpi)
                {
                    if (Math.Abs(dest - m.X) <= speed * 2)
                    {
                        m.X = dest; m.Side = side; m.Left = side > 0; m.Anchor = f; return Pose("climb");
                    }
                    m.Target = dest; m.Left = dest < m.X; m.Following = false; m.Walking = true; return Pose("walk");
                }
            }
            if (d.Idle >= 90 && random.Next(0, 3) != 0) return Pose(new[] { "ball", "lick", "stretch" }[random.Next(0, 3)], 1.15);
            m.Target = lo + (hi - lo) * random.Next(0, 101) / 100;
            m.Walking = Math.Abs(m.Target - m.X) > 10 * dpi; m.Following = false;
            if (m.Walking && m.Left != (m.Target < m.X)) { m.Left = !m.Left; return Pose("turn", .33); }
        }
        if (m.Age > 4 && m.Pose == "idle") return Pose("blink", .33);
        return Pose("idle");
    }
}

