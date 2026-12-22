namespace MiliDesk.Core;

public sealed partial class Care
{
    public House Home { get; set; } = new();
}
public partial class House
{
    public int Fish { get; set; } = 5;
    public int Costume { get; set; }
    public int Bed { get; set; }
    public int PaidRounds { get; set; }
    public DateOnly Visit { get; set; }
    public HashSet<int> Own { get; set; } = [0, 1, 9];
    public static int Cost(int id) => id switch { 0 or 1 or 9 => 0, 2 or 3 or 4 => 3, 5 or 6 or 7 => 5, 8 or 10 => 8, 11 => 12, _ => -1 };
    public bool Equip(int id)
    {
        int cost = Cost(id); if (cost < 0) return false;
        if (!Own.Contains(id))
        {
            if (Fish < cost) return false; Fish -= cost; Own.Add(id);
        }
        if (id >= 9) Bed = id - 9; else Costume = id;
        return true;
    }
    public int Reward(DateOnly today, int rounds)
    {
        int paid = 0;
        if (today > Visit) { Visit = today; paid++; }
        if (rounds > PaidRounds) { paid += 2 * (rounds - PaidRounds); PaidRounds = rounds; }
        Fish += paid; return paid;
    }
}
