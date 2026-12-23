namespace MiliDesk.Core;

public struct Motion(double x, double y)
{
    public double X = x, Y = y, V, Target = x, Wait = 3, Near, Cool, Age, Stride, Hold;
    public string? Scene;
    public int Stage;
    public void Interrupt() { if (Scene != null) { Scene = null; Hold = 0; Stage = 0; Wait = 4; } }
    public string Pose = "idle";
    public int Side, Gaze;
    public double Pace, JumpTime, OriginX, OriginY, GoalY, SlideSpeed;
    public nint Goal;
    public Platform? Anchor;
    public bool NoSpace;
    public bool EdgeVisit, Slip, Missed, Interacting;
    public bool Left, Bounced, Walking, Sleeping, Following;
    public string? Sound;
    public bool Moving => JumpTime > 0 || SlideSpeed > 0 || Walking || Pose is "lift" or "fall" or "land" or "climb" or "vault";
}
public record Input(bool Drag = false, double X = 0, double Y = 0, string? Touch = null, bool Night = false, bool Pause = false, int Size = 3, bool Auto = true, bool Climb = true, Care? Needs = null, double PointerSpeed = 0, int Hour = -1, SocialStep? Social = null);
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
        return Advance(m, input, d, dt);
    }
    Motion Advance(Motion m, Input input, Desktop d, double dt)
    {
        m.Sound = null;
        if (input.Drag || input.Touch != null || input.Pause || (!input.Auto && m.Scene != "meal") || d.Locked || d.Full ||
            (input.Night && m.Scene != "bedtime") || (!input.Night && m.Scene == "bedtime")) m.Interrupt();
        if (d.Locked || d.Full) return m;
        if (input.Drag || input.Touch != null) input.Needs?.Wake();
        input.Needs?.Live(dt, m.Pose, m.Moving);
        var screen = d.Nearest(input.Drag ? input.X : m.X, input.Drag ? input.Y : m.Y);
        var w = screen.Work;
        double dpi = screen.Dpi, k = Pixels(screen, input.Size), h = 44 * k, b = 24 * k;
        double lo = w.L + b, hi = Math.Max(lo, w.R - b), ceiling = Math.Min(w.B, w.T + h);
        double speed = 52 * dpi * dt;
        m.Age += dt;
        if (!m.Walking) m.Pace = 0;
        m.Cool -= dt;
        m.Hold -= dt;
        if (m.Hold <= 0) m.Interacting = false;
        Motion Pose(string id, double hold = 0)
        {
            if (m.Pose != id || hold > 0) m.Age = 0;
            m.Pose = id;
            if (hold > 0) m.Hold = hold;
            return m;
        }
        Motion BeginScene(string name)
        {
            m.Scene = name; m.Stage = 0; m.Walking = m.Following = false; m.Wait = 6;
            return Pose(Scenes.Steps[name][0], .96);
        }
        if (input.Drag)
        {
            m.Interacting = m.Missed = m.Slip = false; m.EdgeVisit = false; m.JumpTime = m.SlideSpeed = 0; m.X = input.X; m.Y = input.Y; m.Anchor = null; m.Side = 0; m.Walking = m.Bounced = false; m.Hold = m.V = m.Pace = 0;
            return Pose("lift");
        }
        bool fits = d.Front is { Area: var r } && r.T >= ceiling && r.T < w.B && r.Width >= 2 * b && r.B > r.T && r.L >= w.L && r.R <= w.R;
        if (m.JumpTime > 0)
        {
            if (m.JumpTime < .16 && fits && input.Auto && input.Climb)
            { m.JumpTime += dt; return Pose("crouch"); }
            double t = Math.Clamp((m.JumpTime - .16) / .55, 0, 1);
            if (!input.Climb || !input.Auto || !fits || d.Front!.Handle != m.Goal || d.Front.Area.T != m.GoalY || m.Target < d.Front.Area.L + b || m.Target > d.Front.Area.R - b)
            {
                m.Missed = true; m.JumpTime = 0; m.V = 0;
            }
            else
            {
                m.X = m.OriginX + (m.Target - m.OriginX) * t;
                m.Y = Math.Max(ceiling, m.OriginY + (m.GoalY - m.OriginY) * t - 260 * dpi * t * (1 - t));
                if (t >= 1) { m.JumpTime = 0; m.Anchor = d.Front; m.Wait = 6; return Pose("land", .36); }
                m.JumpTime += dt; return Pose("jump");
            }
        }
        if (m.Anchor is { } prior && fits && d.Front is { } goal && goal.Handle != prior.Handle && m.Side == 0 && input.Needs != null && input.Auto && input.Climb && !input.Pause && !input.Night)
        {
            double dest = Math.Clamp(m.X, goal.Area.L + b, goal.Area.R - b);
            if (Math.Abs(m.Y - goal.Area.T) < 95 * dpi && Math.Abs(dest - m.X) > 25 * dpi && Math.Abs(dest - m.X) < 250 * dpi)
            {
                m.Interrupt(); m.OriginX = m.X; m.OriginY = m.Y; m.Target = dest; m.GoalY = goal.Area.T; m.Goal = goal.Handle;
                m.Left = dest < m.X; m.Walking = false; m.Anchor = null; m.JumpTime = dt; m.Hold = 0; return Pose("crouch");
            }
        }
        if (m.Anchor is Platform prev)
        {
            if ((m.Side == 0 || input.Climb && input.Auto) && fits && d.Front is Platform p && p.Handle == prev.Handle && Math.Abs(p.Area.L - prev.Area.L) < 350 * dpi && Math.Abs(p.Area.T - prev.Area.T) < 350 * dpi)
            {
                double shift = m.Side > 0 ? p.Area.R - prev.Area.R : p.Area.L - prev.Area.L;
                m.X += shift;
                if (m.Walking) m.Target += shift;
                m.Y += p.Area.T - prev.Area.T;
                if (input.Needs != null && input.Auto && m.Side == 0 && !input.Pause && !input.Night && !m.Interacting &&
                    m.Scene == null && Math.Abs(p.Area.L - prev.Area.L) > 14 * dpi) Pose("balance", .72);
                m.Anchor = p;
                bool valid = m.Side == 0 ? m.X >= p.Area.L + b && m.X <= p.Area.R - b :
                    m.Y <= p.Area.B + b && m.Y <= w.B && m.X >= lo && m.X <= hi;
                if (!valid) m.Anchor = null;
            }
            else m.Anchor = null;
            if (m.Anchor == null) { if (input.Auto && input.Needs != null && m.Side == 0) m.Slip = m.Missed = true; m.Interrupt(); m.Side = 0; m.Walking = false; m.V = m.Hold = 0; m.Bounced = false; }
        }
        m.X = Math.Clamp(m.X, lo, hi); m.Y = Math.Clamp(m.Y, ceiling, w.B);
        if (m.SlideSpeed > 0)
        {
            if (m.Y < w.B && fits && d.Front!.Handle == m.Goal && m.Y <= d.Front.Area.B)
            {
                m.X += Math.Clamp(m.Target - m.X, -dt * 250 * dpi, dt * 250 * dpi); m.Y = Math.Min(w.B, m.Y + dt * m.SlideSpeed); return Pose("slide");
            }
            m.SlideSpeed = 0;
        }
        if (m.Anchor == null && (m.Y < w.B || m.V != 0 || m.Pose == "lift"))
        {
            m.Walking = false; m.Hold = 0;
            m.V = Math.Min(1100 * dpi, m.V + 1500 * dpi * dt);
            double next = m.Y + m.V * dt;
            var hit = fits ? First(m.X, m.Y, m.X, next, b, d.Front!) : null;
            if (hit != null || next >= w.B)
            {
                m.Y = hit?.Area.T ?? w.B;
                if (!m.Bounced && m.V > 300 * dpi)
                {
                    m.Bounced = true; m.V *= -.12; m.Sound = "land"; return Pose("fall");
                }
                m.Anchor = hit; m.V = 0; m.Bounced = false; m.Wait = 2;
                if (m.Missed) { m.Slip = m.Missed = false; if (input.Auto && !input.Pause && !input.Night) return BeginScene("miss"); return Pose("stumble", .96); }
                return Pose("land", .36);
            }
            m.Y = next; return Pose(m.Slip && m.V >= 0 && m.V < 210 * dpi ? "hang" : "fall");
        }
        if (input.Pause || !input.Auto || input.Night) m.EdgeVisit = false;
        if (input.Touch != null && m.Side == 0)
        {
            m.Walking = false; m.Interacting = true; m.Sound = input.Touch; m.Sleeping = false;
            if (input.Touch == "meal") return BeginScene("meal");
            return Pose(input.Touch, input.Touch switch { "eat" => 1.02, "stretch" => .96, _ => .96 });
        }
        if (m.Scene is { } scene)
        {
            if (m.Hold > 0) return m;
            var stages = Scenes.Steps[scene];
            if (++m.Stage < stages.Length)
            {
                if (scene == "meal" && m.Stage == 1) m.Sound = "eat";
                return Pose(stages[m.Stage], .96);
            }
            m.Interrupt();
        }
        if (m.Interacting && m.Hold > 0) return m;
        if (m.Hold > 0 && (!input.Night || m.Pose == "dream")) return m;
        if (input.Night && m.Side == 0)
        {
            m.Walking = false;
            if (m.Anchor != null) { m.Anchor = null; m.Y += 1; return Pose("fall"); }
            if (!m.Sleeping && input.Auto && !input.Pause && input.Needs != null)
            { m.Sleeping = true; return BeginScene("bedtime"); }
            m.Sleeping = true; if (m.Age > 10 && m.Pose == "sleep") return Pose("dream", .96); return Pose("sleep");
        }
        if (m.Sleeping) { m.Sleeping = false; return Pose("stretch", .93); }
        if (m.Side != 0 && m.Anchor is Platform wall)
        {
            if (m.Pose != "vault")
            {
                m.Y = Math.Max(wall.Area.T, m.Y - speed);
                return Pose(m.Y > wall.Area.T ? "climb" : "vault");
            }
            double t = Math.Clamp(m.Age / .55, 0, 1);
            double edge = m.Side < 0 ? wall.Area.L : wall.Area.R;
            m.X = edge + m.Side * b * (1 - 2 * t * t * (3 - 2 * t));
            if (m.Age < .55) return m;
            m.X = m.Side < 0 ? wall.Area.L + b : wall.Area.R - b;
            m.Side = 0; m.Wait = 6; return Pose("idle");
        }
        if (input.Pause || !input.Auto) { m.Walking = false; return Pose("idle"); }
        if (m.Anchor is Platform platform) { lo = platform.Area.L + b; hi = platform.Area.R - b; }
        if (input.Social is { } cue && m.Anchor == null)
        {
            m.Walking = m.Following = m.EdgeVisit = false; m.Wait = 5; m.Cool = 6;
            double distance = Math.Clamp(cue.Target, lo, hi) - m.X;
            if (Math.Abs(distance) > 1)
            {
                double travel = Math.Min(Math.Abs(distance), dt * dpi * 90);
                m.X += Math.Sign(distance) * travel; m.Stride += travel / dpi; m.Left = distance < 0;
                return Pose("walk");
            }
            m.Left = cue.Left; return Pose(cue.Pose);
        }
        double dx = d.MouseX - m.X, dy = d.MouseY - m.Y + 22 * k;
        if (input.Needs is { } pet)
        {
            if (pet.Temper == Temper.Lazy) speed *= .65;
            speed *= pet.Kind switch { 1 => 1.12, 4 => 1.22, 7 => .7, 8 => .76, 9 => .79, 10 => 1.14, 11 => 1.32, _ => 1 };
        }
        bool near = dx * dx + dy * dy < 280 * 280 * dpi * dpi;
        m.Near = near ? m.Near + dt : 0;
        m.Wait -= dt;
        if (input.Needs != null && near && m.Cool <= 0)
        {
            if (input.Needs.Temper == Temper.Timid && input.PointerSpeed > 480)
            {
                m.Target = Math.Clamp(m.X - (dx >= 0 ? 1 : -1) * 120 * dpi, lo, hi); m.Walking = true;
                m.Following = m.EdgeVisit = false; m.Left = m.Target < m.X; m.Cool = 7; return Pose("sidestep", .48);
            }
            if (input.Needs.Temper == Temper.Playful && m.Near > .6 && !input.Needs.Hungry && input.Needs.Energy >= 22)
            {
                m.Left = dx < 0; m.Cool = 14; return BeginScene("ambush");
            }
            if (input.PointerSpeed > 780)
            {
                m.Cool = 6; m.Target = Math.Clamp(d.MouseX - Math.Sign(dx) * (64) * dpi, lo, hi);
                m.Walking = Math.Abs(dx) > 70 * dpi; m.Following = true; m.Left = dx < 0;
                return Pose(m.Walking ? "chase" : "pounce", .36);
            }
            if (m.Near > .4 && Math.Abs(dx) < 54 * dpi && input.PointerSpeed < 80)
            {
                m.Cool = 8;
                if (input.Needs.Habits is { Enabled: true, Pats: >= 6 }) return Pose("bunting", .96);
                return Pose(input.Needs.Bond >= 20 ? "nuzzle" : "sniff", .96);
            }
        }

        if (m.Walking)
        {
            m.Target = Math.Clamp(m.Target, lo, hi);
            double delta = m.Target - m.X;
            double acceleration = 320 * dpi;
            m.Pace = Math.Min(m.Pace + acceleration * dt, Math.Min(speed / dt, Math.Sqrt(2 * acceleration * Math.Abs(delta))));
            speed = m.Pace * dt;
            if (Math.Abs(delta) <= Math.Max(.05, speed) || (m.Following && (!near || Math.Abs(dx) <= (64) * dpi)))
            {
                if (!m.Following) m.X = m.Target;
                m.Walking = false; m.Pace = 0; m.Wait = random.Next(6, 19);
                if (m.EdgeVisit && m.Anchor == null && !m.Following)
                {
                    m.EdgeVisit = false; m.X = m.Target;
                    m.Left = !m.Left;
                    m.Target = Math.Clamp(m.X + (m.Left ? -1 : 1) * 100 * dpi, lo, hi);
                    m.Walking = true; return Pose("peek", .75);
                }
                return Pose("idle");
            }
            m.X += Math.Sign(delta) * speed; m.Stride += speed / dpi; return Pose("walk");
        }
        if (near)
        {
            m.Gaze = Math.Abs(dx) + Math.Abs(dy) < 20 ? 0 : Math.Abs(dx) > Math.Abs(dy) ? dx < 0 ? 1 : 2 : dy < 0 ? 3 : 4;
            if (m.Left && m.Gaze is 1 or 2) m.Gaze = 3 - m.Gaze;
            if (m.Near >= (input.Needs?.Bond >= 40 ? .75 : 1) && m.Cool <= 0 && Math.Abs(dx) > 70 * dpi)
            {
                m.Cool = 10;
                if (random.Next(0, 100) < (input.Needs?.Approach ?? 50))
                {
                    m.Target = Math.Clamp(d.MouseX - Math.Sign(dx) * 64 * dpi, lo, hi);
                    m.Following = m.Walking = true; m.Left = m.Target < m.X;
                }
            }
            if (input.Needs == null || m.Near < 5 || input.PointerSpeed > 25) return Pose("look");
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
            if (m.Anchor != null && random.Next(0, 4) == 0) return Pose("peek", 1);
            if (input.Needs is { Quiet: <= 0 } && random.Next(0, 100) < (d.Idle >= 90 ? 76 : 52))
            {
                string activity = input.Needs.Activity(random.Next(0, 100), m.Anchor != null, input.Hour);
                if (Scenes.Steps.ContainsKey(activity)) return BeginScene(activity);
                if (activity == "slide" && m.Anchor is { } perch)
                {
                    int side = m.X <= (perch.Area.L + perch.Area.R) / 2 ? -1 : 1;
                    double edge = side < 0 ? perch.Area.L - b : perch.Area.R + b;
                    if (edge >= w.L + b && edge <= w.R - b && Math.Abs(m.X - edge) <= 2 * b + 12 * dpi)
                    {
                        m.Goal = perch.Handle; m.SlideSpeed = 170 * dpi; m.Anchor = null; m.Y += 1;
                        m.Target = edge; return Pose("slide");
                    }
                    activity = "peek";
                }
                return Pose(activity, activity == "nap" ? 4 : .96);
            }
            if (input.Needs == null && d.Idle >= 90 && random.Next(0, 3) != 0) return Pose(new[] { "ball", "lick", "stretch" }[random.Next(0, 3)], 1.15);
            m.EdgeVisit = input.Needs != null && m.Anchor == null && random.Next(0, 20) == 0;
            m.Target = m.EdgeVisit ? (m.X > (lo + hi) / 2 ? hi : lo) : lo + (hi - lo) * random.Next(0, 101) / 100;
            if (!m.EdgeVisit && m.Anchor == null && input.Needs?.Habits is { Enabled: true, Drops: >= 3 } habits && random.Next(0, 100) < 55)
                m.Target = lo + (hi - lo) * habits.Spot;
            m.Walking = Math.Abs(m.Target - m.X) > 10 * dpi; m.Following = false;
            if (m.Walking && m.Left != (m.Target < m.X)) { m.Left = !m.Left; return Pose("turn", .33); }
        }
        if (m.Age > 4 && m.Pose == "idle") return Pose("blink", .44);
        return Pose("idle");
    }
}
