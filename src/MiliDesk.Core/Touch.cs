namespace MiliDesk.Core;

public sealed class TouchGesture
{
    int clicks;
    double last = double.NegativeInfinity, started;
    public string Region { get; private set; } = "";
    public bool Dragging { get; private set; }
    public bool Stroking { get; private set; }
    public double Swing { get; private set; }
    public void Begin(string zone, double now)
    {
        started = now; Region = zone; Dragging = Stroking = false; Swing = 0;
    }
    public void Move(double x, double y, double now, double velocity)
    {
        double travel = Math.Sqrt(x * x + y * y);
        if (!Dragging)
        {
            if (travel > 24 || travel > 5 && now - started < .18 || Math.Abs(y) > 13) Dragging = true;
            else if (travel > 3 && now - started >= .18) Stroking = true;
        }
        double target = Math.Clamp(velocity / 95, -10, 10);
        if (now - started > 1.5) target += Math.Sin((now - started) * 10) * 4;
        Swing += .32 * (target - Swing);
    }
    public string? Release(Care c, double now)
    {
        if (Dragging) { clicks = 0; return null; }
        clicks = now - last < .65 ? clicks + 1 : 1; last = now;
        var action = c.React(Region, clicks);
        if (action is "pet" or "nuzzle" or "rub" or "stretch")
        {
            c.Stroke();
            if (Stroking) return "pet";
        }
        return action;
    }
}
public sealed class Feeding
{
    double offered = double.NegativeInfinity;
    public string? Offer(Care pet, double now)
    {
        if (now - offered < 4) return null;
        offered = now;
        return pet.Feed() ? "meal" : "pout";
    }
}
