using System.Windows.Controls;
using MiliDesk.Core;
namespace MiliDesk.App;

public sealed partial class Pet
{
    readonly Gathering gathering = new();
    double nextMeeting, meetEnd;
    string PetName(int id) => id == prefs.Family.Active ? prefs.Name : prefs.Family.Others.GetValueOrDefault(id)?.Name ?? $"#{id}";
    void EndMeet()
    {
        if (gathering.Participants is { } pair)
        {
            foreach (int id in new[] { pair.Item1, pair.Item2 })
            {
                var b = buddies.FirstOrDefault(b => b.Id == id);
                if (b != null) { if (b.Touch != "pet") b.Touch = null; b.State.Interrupt(); }
                else if (touch is not ("pet" or "eat")) touch = null;
            }
        }
        gathering.Stop(); nextMeeting = clock.Seconds + 4;
    }
    void TryMeet()
    {
        var now = clock.Seconds;
        if (buddies.Count == 0) return;
        if (prefs.Work.Working || prefs.Trips.Current != null || !auto || paused || focus || night || wand || drag || hidden || inside || desktop.Locked || desktop.Full || prefs.Quiet || onboarding != null)
        { if (gathering.Participants != null) EndMeet(); return; }
        if (now < nextMeeting) return;
        nextMeeting = now + 1;
        var f = prefs.Family;
        int[] ids = [f.Active, .. buddies.Select(b => b.Id)];
        if (gathering.Choose(ids, now) is not (int first, int second)) return;
        var a = buddies.FirstOrDefault(b => b.Id == first);
        var b = buddies.FirstOrDefault(b => b.Id == second);
        // Keep the active pet stationary while a guest walks over.
        if (b == null) (a, b) = (b, a);
        if (b == null) return;
        var leftState = a?.State ?? motion;
        ref var rightState = ref b.State;
        if (leftState.Interacting || rightState.Interacting || leftState.NoSpace || rightState.NoSpace || b.Touch != null || a?.Touch != null || touch != null ||
            leftState.Moving || rightState.Moving || leftState.Anchor != null || rightState.Anchor != null || leftState.Y != rightState.Y) return;
        var distance = Math.Abs(leftState.X - rightState.X);
        if (distance < 23 * scale || distance > 50 * scale)
        {
            rightState.Interrupt();
            var area = desktop.Nearest(leftState.X, leftState.Y).Work;
            double dest = leftState.X + (leftState.X > rightState.X ? -38 : 38) * scale;
            if (dest < area.L + 24 * scale || dest > area.R - 24 * scale) dest = 2 * leftState.X - dest;
            rightState.Target = dest; rightState.Left = dest < rightState.X;
            rightState.Walking = true; rightState.Following = rightState.Wrap = false; rightState.Cool = 6;
            return;
        }
        var e = gathering.Begin(f, ids, now, clock.UtcNow, prop != null && !carrying, desktop.Idle >= 90 && prop == null);
        if (e == null) return;
        meetEnd = now + 1.1;
        void React(int id, string pose, bool left)
        {
            var guest = buddies.FirstOrDefault(g => g.Id == id);
            var pet = guest == null ? cat : f.Others[id].Pet;
            pet.Loneliness -= 6;
            if (guest == null) { touch = pose; motion.Left = left; }
            else { guest.Touch = pose; guest.State.Left = left; }
        }
        bool facesLeft = leftState.X > rightState.X;
        React(first, e.FirstPose, b.Id == first ? !facesLeft : facesLeft);
        React(second, e.SecondPose, b.Id == second ? !facesLeft : facesLeft);
        Save();
    }
    void Relationships()
    {
        var f = prefs.Family;
        var p = new StackPanel { Margin = new(16) };
        var w = Sheet(english ? "Friendships" : "伙伴关系", p, 500);
        var roster = f.Members().ToArray();
        if (roster.Length < 2) Label(p, english ? "Adopt a friend to start." : "再领养一只，邀请它一起出门。");
        var events = new StackPanel();
        void Details(int a, int b)
        {
            events.Children.Clear();
            Label(events, english ? "Shared moments · desktop" : "共同经历 · 来自桌面互动", true);
            foreach (var e in f.Encounters.Where(e => Family.Pair(e.A, e.B) == Family.Pair(a, b)).Reverse())
                Label(events, $"{e.Utc.ToLocalTime():g}   {PetName(e.A)} × {PetName(e.B)}   {e.Label(english)}" + (e.ToyOwner is { } id ? $"   ★ {PetName(id)}" : ""));
            if (events.Children.Count == 1) Label(events, english ? "No new moments." : "暂无新互动，旧版分数已保留。");
        }
        foreach (var id in roster)
            foreach (var other in roster.Where(o => o > id))
            {
                int bond = f.Bond(id, other);
                var row = Row(p);
                Btn(row, $"{PetName(id)} #{id}  ↔  {PetName(other)} #{other}", () => Details(id, other));
                Add(row, new ProgressBar { Width = 84, Maximum = 100, Height = 8, Value = bond, Foreground = Accent });
                Label(row, $"{bond} · {Family.Level(bond, english)}");
            }
        p.Children.Add(events);
        if (roster.Length > 1) Details(roster[0], roster[1]);
        if (smoke) w.Loaded += (_, _) => w.Close();
        w.ShowDialog();
    }
}
