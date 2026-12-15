namespace MiliDesk.Core;

public readonly record struct RectI(int L, int T, int R, int B)
{
    public int Width => R - L;
    public int Height => B - T;
    public double Distance(double x, double y) => Math.Pow(x - Math.Clamp(x, L, R), 2) + Math.Pow(y - Math.Clamp(y, T, B), 2);
}
public record ScreenInfo(RectI Bounds, RectI Work, double Dpi, string Id, bool Primary = false);
public record Platform(nint Handle, RectI Area);
public record Desktop(ScreenInfo[] Screens, Platform? Front, int MouseX, int MouseY, double Idle, bool Locked = false, bool Full = false)
{
    public ScreenInfo Nearest(double x, double y) => Screens.MinBy(s => s.Bounds.Distance(x, y))!;
}
public interface IDesktopProbe { Desktop Sample(); }
public interface IClock { DateTimeOffset UtcNow { get; } TimeZoneInfo Zone { get; } double Seconds { get; } }
public sealed class Clock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    public TimeZoneInfo Zone => TimeZoneInfo.Local;
    public double Seconds => System.Diagnostics.Stopwatch.GetTimestamp() / (double)System.Diagnostics.Stopwatch.Frequency;
}
public interface IRandomSource { int Next(int min, int max); }
public sealed class Seeded(int seed) : IRandomSource
{
    readonly Random rng = new(seed);
    public int Next(int min, int max) => rng.Next(min, max);
}
