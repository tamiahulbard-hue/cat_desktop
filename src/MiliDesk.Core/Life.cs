using System.Text.Json.Serialization;
namespace MiliDesk.Core;

public sealed partial class Care
{
    double excitement = 25, lonely = 10;
    public double Excitement { get => excitement; set => excitement = Math.Clamp(value, 0, 100); }
    public double Loneliness { get => lonely; set => lonely = Math.Clamp(value, 0, 100); }
    [JsonIgnore] public double SocialNeed => Math.Clamp(Loneliness * .8 + (Temper == Temper.Clingy ? 25 : 5), 0, 100);
    [JsonIgnore] public double Fatigue => Math.Clamp(100 - Energy, 0, 100);
    public void PlayWith(ToyKind toy)
    {
        Excitement += 8; Boredom = Math.Max(0, Boredom - 12);
        if (Habits.Enabled) Habits.Toys[(int)toy] = Math.Min(12, Habits.Toys[(int)toy] + 1);
    }
    // Intentions last only as long as a desktop session.
    [JsonIgnore] public DailyLife Life { get; } = new();
}

public enum Aim { Wake, Observe, Walk, Forage, Play, Social, Focus, Rest, Home }
public readonly record struct Surroundings(int Hour, bool Space = true, bool Friend = false, ToyKind? Toy = null,
    bool Sleeping = false, bool Focus = false, bool Suspended = false);
public record Intention(Aim Aim, string Action, string Reason, double Until, ToyKind? Toy = null)
{
    public string Describe(bool en) => en ? $"{Aim} · {Action}" : Reason;
}

public sealed class DailyLife
{
    readonly Dictionary<Aim, double> cooldown = [];
    Intention? current;
    bool returnHome;
    double last = double.NaN;
    Aim? previous;
    public int Completed { get; private set; }
    public Intention? Current => current;
    public void Cancel() { current = null; returnHome = false; last = double.NaN; }
    public Intention? Decide(Care c, Surroundings s, double now, IRandomSource rng)
    {
        if (s.Suspended) { Cancel(); return null; }
        double dt = double.IsNaN(last) ? 0 : Math.Clamp(now - last, 0, 2);
        last = now;
        c.Loneliness += dt * (s.Friend ? -.03 : s.Sleeping ? 0 : .009);
        c.Excitement -= dt * .04;
        Intention Start(Aim aim, string action, string reason, int seconds, ToyKind? toy = null) =>
            current = new(aim, action, reason, now + seconds, toy);
        if (s.Sleeping || s.Focus)
        {
            var mode = s.Sleeping ? Aim.Rest : Aim.Focus;
            returnHome = false;
            if (current?.Aim == mode && double.IsPositiveInfinity(current.Until)) return current;
            current = new(mode, s.Sleeping ? "sleep" : "read", s.Sleeping ? "到了睡觉时间，窝里见" : "陪你专注，安静读一会儿", double.PositiveInfinity);
            return current;
        }
        if (current?.Action == "sleep") return Start(Aim.Wake, "stretch", "睡醒啦，伸个懒腰", 5);
        if (current?.Aim == Aim.Focus) current = null;
        if (current is { } active)
        {
            bool lost = active.Toy != null && active.Toy != s.Toy || active.Aim == Aim.Social && !s.Friend || active.Aim == Aim.Walk && !s.Space;
            bool butterfly = active.Aim == Aim.Rest && active.Until > now && s.Toy == ToyKind.Butterfly && c.Energy > 35 &&
                (c.Temper == Temper.Playful || c.Excitement > 55);
            if (butterfly) { returnHome = true; return Start(Aim.Play, "stalk", "咦，枕头旁飞过一只蝴蝶", 9, s.Toy); }
            if (!lost && now < active.Until) return active;
            if (!lost)
            {
                Completed++; previous = active.Aim; cooldown[active.Aim] = now + 22;
                if (active.Aim == Aim.Rest) c.Energy = Math.Min(100, c.Energy + .4);
                if (active.Aim == Aim.Social) c.Loneliness -= 8;
                if (active.Aim == Aim.Play) c.Boredom = Math.Max(0, c.Boredom - 15);
            }
            if (returnHome) { returnHome = false; return Start(Aim.Home, "pillow", "玩够了，回窝补个觉", 15); }
        }
        double best = double.MinValue;
        var winner = Aim.Observe;
        void Candidate(Aim a, double score)
        {
            if (previous == a || cooldown.GetValueOrDefault(a) > now) return;
            score += rng.Next(0, 32);
            if (score > best) { winner = a; best = score; }
        }
        Candidate(Aim.Observe, 22 + c.Curiosity * .28 + (c.Temper == Temper.Timid ? 45 : c.Temper == Temper.Aloof ? 22 : 0));
        if (s.Space) Candidate(Aim.Walk, 20 + c.Energy * .24 + (c.Habits.Enabled && c.Habits.Drops >= 3 ? 8 : 0));
        Candidate(Aim.Forage, (c.Hungry ? 100 : 12) + (100 - c.Food) * .36 + (c.Temper == Temper.Foodie ? 40 : 0));
        if (c.Energy > 20) Candidate(Aim.Play, 16 + c.Boredom * .3 + c.Excitement * .2 + (c.Temper == Temper.Playful ? 37 : 0) +
            (c.Habits.Preferred(s.Hour, false) ? 15 : 0) + (s.Toy is { } k ? 23 + (c.Habits.Enabled ? c.Habits.Toys[(int)k] : 0) : 0));
        if (s.Friend) Candidate(Aim.Social, 18 + c.SocialNeed);
        Candidate(Aim.Rest, 18 + c.Fatigue * .65 + (c.Temper == Temper.Lazy ? 50 : 0) + (s.Hour is 12 or 13 ? 20 : 0));
        Candidate(Aim.Home, 15 + (s.Hour >= 21 ? 23 : 0) + (c.Habits.Preferred(s.Hour, true) ? 15 : 0));
        return winner switch
        {
            Aim.Walk => Start(winner, "walk", "精力不错，去熟悉的地方散步", 20),
            Aim.Forage => Start(winner, "beg", c.Hungry ? "闻到了小鱼干的香味" : "去看看饭碗", 17),
            Aim.Play => Start(winner, rng.Next(0, 2) == 0 ? "hunt" : "stalk", s.Toy != null ? "发现一件玩具" : "尾巴动了，来玩追逐吧", 15, s.Toy),
            Aim.Social => Start(winner, "wave", "想和伙伴打个招呼", 15),
            Aim.Rest => Start(winner, "pillow", "抱住枕头，打个小盹", 25),
            Aim.Home => Start(winner, "knead", "回到窝边踩踩软垫", 16),
            _ => Start(winner, c.Temper == Temper.Timid ? "listen" : "curious", "竖起耳朵，听听周围的声音", 13)
        };
    }
}
