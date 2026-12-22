namespace MiliDesk.Core;

public record Position(double X, double Y);
public partial class House
{
    public const int RoomCount = 12;
    public const int FurnitureCount = 80;
    public int Room { get; set; }
    public Dictionary<int, Dictionary<int, Position>> Rooms { get; set; } = [];
    public HashSet<int> Furniture { get; set; } = [0, 3, 7, 8, 20, 73];
    public int Water { get; set; }
    public bool Lamp { get; set; }
    public List<int> Cards { get; set; } = [];
    public DateOnly? Cake { get; set; }
    public bool Place(int id, double x, double y)
    {
        if (id is < 0 or >= FurnitureCount || Room is < 0 or >= RoomCount || !double.IsFinite(x + y)) return false;
        if (!Furniture.Contains(id))
        {
            if (Fish < 3) return false;
            Fish -= 3; Furniture.Add(id);
        }
        if (!Rooms.TryGetValue(Room, out var layout)) Rooms[Room] = layout = [];
        layout[id] = new(Math.Clamp(x, 0, 152), Math.Clamp(y, 0, 76)); return true;
    }
    public void Grow(int minutes) { Water = Math.Max(Water, minutes / 25); }
    public void Remember(int days)
    {
        foreach (var d in new[] { 7, 30, 100 }) if (days >= d && !Cards.Contains(d)) Cards.Add(d);
    }
    public bool Celebrate(DateOnly birthday, DateOnly today)
    {
        if (birthday == default || today <= birthday || today.Month != birthday.Month || today.Day != birthday.Day || Cake >= today) return false;
        Cake = today; Fish += 5; return true;
    }
}
