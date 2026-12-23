namespace MiliDesk.Core;

public readonly record struct Participant(Care Pet, Motion State, bool Busy = false);
public record SocialStep(double Target, bool Left, string Pose);

public sealed class Meeting
{
    public Guid? First { get; private set; }
    public Guid? Second { get; private set; }
    public bool Active => First.HasValue;
    int rotation;
    double next = 12, deadline, start = -1, middle, gap;
    string screen = "";
    int scale;
    public void Cancel(double now)
    {
        if (Active) next = now + 8;
        First = Second = null;
        start = -1;
    }
    public Dictionary<Guid, SocialStep> Update(IReadOnlyList<Participant> pets, Desktop d, int size, double now, bool allowed)
    {
        Dictionary<Guid, SocialStep> steps = [];
        bool Ready(Participant p) => p.Pet != null && !p.Busy && !p.State.Sleeping && !p.State.Interacting && p.State.Anchor == null &&
            p.State.Scene == null && p.State.Hold <= 0 && p.State.Side == 0 && p.State.JumpTime == 0 && p.State.SlideSpeed == 0 && p.State.V == 0 &&
            p.State.Y == d.Nearest(p.State.X, p.State.Y).Work.B;
        if (!allowed || d.Locked || d.Full || pets.Count < 2) { Cancel(now); return steps; }
        if (!Active)
        {
            if (now < next) return steps;
            next = now + 2;
            var choices = pets.Where(p => Ready(p) && !p.State.Moving).OrderBy(p => p.State.X).ToArray();
            if (choices.Length < 2) return steps;
            for (int offset = 0; offset < choices.Length - 1; offset++)
            {
                int index = (rotation + offset) % (choices.Length - 1);
                var a = choices[index]; var b = choices[index + 1];
                var s = d.Nearest(a.State.X, a.State.Y);
                if (s.Id != d.Nearest(b.State.X, b.State.Y).Id || a.State.Y != b.State.Y) continue;
                scale = PetEngine.Pixels(s, size);
                gap = 39 * scale;
                if (s.Work.Width < gap + 64 * scale || b.State.X - a.State.X > 780 * s.Dpi) continue;
                screen = s.Id;
                middle = Math.Clamp((a.State.X + b.State.X) * .5, s.Work.L + gap * .5 + 30 * scale, s.Work.R - gap * .5 - 30 * scale);
                if (pets.Any(p => p.Pet.Id != a.Pet.Id && p.Pet.Id != b.Pet.Id &&
                         d.Nearest(p.State.X, p.State.Y).Id == screen && Math.Abs(p.State.Y - a.State.Y) < 32 * scale &&
                         p.State.X > Math.Min(a.State.X, middle - gap * 1.4) && p.State.X < Math.Max(b.State.X, middle + gap * 1.4))) continue;
                First = a.Pet.Id; Second = b.Pet.Id; deadline = now + 14; rotation += offset + 1;
                break;
            }
            if (!Active) return steps;
        }
        var l = pets.FirstOrDefault(p => p.Pet.Id == First);
        var r = pets.FirstOrDefault(p => p.Pet.Id == Second);
        bool Missing(Participant p)
        {
            if (!Ready(p)) return true;
            var s = d.Nearest(p.State.X, p.State.Y);
            return s.Id != screen || scale != PetEngine.Pixels(s, size) || middle - gap * .5 < s.Work.L + 24 * scale || middle + gap * .5 > s.Work.R - 24 * scale;
        }
        if (now > deadline || Missing(l) || Missing(r)) { Cancel(now); return steps; }
        double left = middle - gap * .5, right = middle + gap * .5;
        if (start < 0 && Math.Abs(l.State.X - left) < 2 && Math.Abs(r.State.X - right) < 2) start = now;
        double age = start < 0 ? -1 : now - start;
        var known = l.Pet.Friends.GetValueOrDefault(r.Pet.Id);
        if (age >= 4.5)
        {
            int trust = Math.Min(100, known + 1);
            l.Pet.Friends[r.Pet.Id] = r.Pet.Friends[l.Pet.Id] = trust;
            Cancel(now); next = now + 32;
            return steps;
        }
        string lp = "look", rp = "look";
        if (age >= 0)
        {
            (lp, rp) = age switch
            {
                < 1 => ("sniff", "curious"),
                < 2 when known == 0 => ("wave", "bow"),
                < 2 when known >= 3 => ("bunting", "nuzzle"),
                < 2 => ("groom", "lick"),
                _ when known >= 3 && rotation % 2 == 0 => ("curl", "doze"),
                _ when rotation % 3 == 0 => ("groom", "nuzzle"),
                _ when known > 0 => ("pounce", "sidestep"),
                _ => ("sit", "wave")
            };
            if (lp == "pounce")
            {
                double shift = Math.Min(5 * scale, age < 3 ? 5 * scale * (age - 2) : 5 * scale * (4.5 - age) / 1.5);
                right += shift; left += shift * .9;
            }
        }
        steps[l.Pet.Id] = new(left, false, lp); steps[r.Pet.Id] = new(right, true, rp);
        return steps;
    }
}
