namespace MiliDesk.Core;

public sealed record Measurement(int Seconds = 370, int Pets = 1, int Cycles = 0)
{
    public static Measurement? Parse(string[] args)
    {
        if (!args.Contains("--measure")) return null;
        var p = new Measurement();
        foreach (string arg in args)
        {
            if (arg == "--measure") continue;
            var parts = arg.Split('=');
            if (parts.Length != 2 || !int.TryParse(parts[1], out int n)) throw new ArgumentException(arg);
            p = parts[0] switch
            {
                "--seconds" when n is >= 5 and <= 86400 => p with { Seconds = n },
                "--pets" when n is 1 or 2 or 3 or 6 => p with { Pets = n },
                "--cycles" when n is >= 0 and <= 100 => p with { Cycles = n },
                _ => throw new ArgumentException(arg)
            };
        }
        return p;
    }
}
