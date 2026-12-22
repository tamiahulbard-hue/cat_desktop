using System.Text.Json.Serialization;
namespace MiliDesk.Core;

public sealed partial class Care
{
    [JsonIgnore] public double Awake { get; private set; } = 65;
    [JsonIgnore] public double Quiet { get; private set; }
    [JsonIgnore] public double Lived { get; private set; }
    [JsonIgnore] public string LastActivity { get; private set; } = "";
    [JsonIgnore] public string EarlierActivity { get; private set; } = "";
    public bool Bedtime(int hour) => Awake <= 0 && (hour >= 23 || hour < 7);
    public void Wake() => Awake = 90;
    public void Live(double dt, string pose, bool moving)
    {
        // Simulation time only. Never charge hours spent away or suspended.
        dt = Math.Clamp(dt, 0, .25);
        Lived += dt; Awake = Math.Max(0, Awake - dt); Quiet = Math.Max(0, Quiet - dt);
        bool asleep = pose is "sleep" or "nap" or "doze" or "dream" or "curl";
        Energy = Math.Clamp(Energy + dt * (asleep ? .18 : moving ? -.024 : -.005), 0, 100);
        Food = Math.Max(0, Food - dt * (asleep ? .0015 : .006));
        Boredom = Math.Clamp(Boredom + dt * (pose is "look" or "idle" ? .11 : -.15), 0, 100);
        double target = Hungry ? 49 : Math.Clamp(58 + Bond * .25 + Energy * .15 - Boredom * .1, 45, 92);
        Mood += (target - Mood) * dt / 900;
    }
    public string Activity(int roll, bool ledge, int hour)
    {
        string favored = Temper switch
        {
            Temper.Clingy => "snuggle",
            Temper.Aloof => "watch",
            Temper.Foodie => "beg",
            Temper.Timid => "listen",
            Temper.Playful => "hunt",
            _ => "pillow"
        };
        string next = Energy < 22 ? "napCycle" : Hungry ? "beg" : Mood < 35 ? "washCycle" :
            Boredom > 74 ? "stalk" : roll >= 90 ? (Kind == 0 ? "knead" : "signature") : roll < 40 ? favored : roll < 55 ? "washCycle" : roll < 65 ? "napCycle" :
            roll < 79 ? Pastime(roll, ledge, hour) : roll < 86 ? "watch" : "stretch";
        if (next == LastActivity || next == EarlierActivity)
        {
            string[] pool = ["watch", "washCycle", "snuggle", "sit", "listen", "napCycle", "stretch"];
            int i = roll % pool.Length;
            while (pool[i] == LastActivity || pool[i] == EarlierActivity) i = (i + 1) % pool.Length;
            next = pool[i];
        }
        EarlierActivity = LastActivity; LastActivity = next;
        Quiet = Temper == Temper.Lazy ? 17 : Temper == Temper.Playful ? 6 : 10;
        return next;
    }
}
