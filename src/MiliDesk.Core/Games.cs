namespace MiliDesk.Core;

public enum Game { Fishing, Catch, Jump, Hide }
public sealed class GameRound
{
    readonly IRandomSource rng;
    public Guid Id { get; } = Guid.NewGuid();
    public Game Kind { get; }
    public double Time { get; private set; }
    public int Points { get; private set; }
    public bool Paused { get; private set; }
    public bool Cancelled { get; private set; }
    public bool Finished => Time >= 45 || Cancelled;
    public bool Won => !Cancelled && Finished && Points >= Target;
    public int Target => Kind switch { Game.Catch => 9, Game.Jump => 6, Game.Hide => 8, _ => 5 };
    public double X { get; private set; } = 48;
    public double Y { get; private set; } = 94;
    public double FishX { get; private set; }
    public double FishY { get; private set; }
    public int Slot { get; private set; }
    public bool Bite => Time >= next && Time < next + 1.05;
    public bool Hint => Time < next;
    public int Platform { get; private set; }
    public static readonly (int X, int Y)[] Ledges = [(30, 94), (94, 70), (161, 50), (236, 30)];
    double next, vy, accum, goal = 48;
    bool airborne;
    int direction;
    public GameRound(Game kind, IRandomSource random)
    {
        Kind = kind; rng = random; ResetFish(); NextTurn();
    }
    public void Pause(bool yes) { Paused = yes; direction = 0; goal = X; accum = 0; }
    public void Quit() { if (!Finished) Cancelled = true; }
    public void Move(int delta) { if (!Finished && !Paused) { direction = Math.Sign(delta); goal = X; } }
    public void AimAt(double x) { if (!Finished && !Paused) { goal = Math.Clamp(x, 12, 276); direction = 0; } }
    void ResetFish() { FishY = -6; FishX = rng.Next(17, 271); }
    void NextTurn() { next = Time + (Kind == Game.Hide ? 1.5 : rng.Next(18, 49) / 10d); Slot = rng.Next(0, 9); }
    public void Press(int index = -1)
    {
        if (Paused || Finished) return;
        switch (Kind)
        {
            case Game.Fishing:
                if (Bite) Points++; NextTurn(); break;
            case Game.Jump:
                if (!airborne) { airborne = true; vy = -158; }
                break;
            case Game.Hide:
                if (index is >= 0 and < 9 && !Hint)
                {
                    if (index == Slot) Points++;
                    NextTurn();
                }
                break;
        }
    }
    public void Tick(double seconds)
    {
        if (Paused || Finished || !double.IsFinite(seconds)) return;
        accum += Math.Clamp(seconds, 0, 45);
        while (accum >= 1d / 60 - 1e-10 && !Finished) { accum -= 1d / 60; Step(); }
    }
    void Step()
    {
        const double dt = 1d / 60;
        Time += dt; if (Time > 44.99999) Time = 45;
        if (Kind == Game.Fishing && Time > next + 1.05 || Kind == Game.Hide && Time > next + 4) NextTurn();
        if (Kind is Game.Fishing or Game.Hide) return;
        if (direction != 0) goal = direction > 0 ? 276 : 12;
        X += Math.Clamp(goal - X, -2.4, 2.4);
        if (Kind == Game.Catch)
        {
            FishY += dt * (49 + Time * .65);
            if (FishY >= 90 && Math.Abs(FishX - X) <= 21) { Points++; ResetFish(); }
            if (FishY > 116) ResetFish();
            return;
        }
        var here = Ledges[Platform];
        if (!airborne && Math.Abs(X - here.X) > 32) airborne = true;
        if (!airborne) return;
        double prior = Y; vy += dt * 352; Y += dt * vy;
        for (int i = Platform + 1; i >= Platform; i--)
        {
            var edge = Ledges[i];
            if (prior > edge.Y || Y < edge.Y || vy <= 0 || Math.Abs(X - edge.X) > 32) continue;
            if (i > Platform) Points++;
            Platform = i;
            if (i == Ledges.Length - 1) Respawn();
            else { airborne = false; vy = 0; Y = edge.Y; }
            return;
        }
        if (Y > 122) Respawn();
    }
    void Respawn() { X = goal = 30; Y = 94; vy = 0; direction = Platform = 0; airborne = false; }
}

public partial class House
{
    public HashSet<Guid> Games { get; set; } = [];
    public bool Pay(GameRound game)
    {
        if (!game.Won || !Games.Add(game.Id)) return false;
        Fish++; return true;
    }
}
public sealed partial class Preferences
{
    public Grove Forest { get; set; } = new();
}
public class Grove
{
    public Dictionary<Guid, DateTimeOffset> Trees { get; set; } = [];
    public bool Plant(Session session, Care pet, TimeZoneInfo zone)
    {
        if (session is not { Phase: "专注", Finished: true, End: { } end } || session.Id == Guid.Empty || !Trees.TryAdd(session.Id, end.ToUniversalTime())) return false;
        var local = TimeZoneInfo.ConvertTime(end, zone);
        pet.Journal.Record("focus", local, 25); pet.Habits.Learn(local, true);
        pet.Home.Grow(pet.Journal.FocusMinutes);
        return true;
    }
}
