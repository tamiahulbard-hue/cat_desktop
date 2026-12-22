using System.Buffers.Binary;
namespace MiliDesk.Core;

public static class LocalPicture
{
    public const int MaxBytes = 12 * 1024 * 1024;
    static int U16(ReadOnlySpan<byte> bytes) => BinaryPrimitives.ReadUInt16BigEndian(bytes);
    public static (int Width, int Height) Measure(ReadOnlySpan<byte> data)
    {
        static (int, int) Check(int w, int h) => w > 0 && h > 0 && w <= 8192 && h <= 8192 && (long)w * h <= 16000000 ? (w, h) : throw new InvalidDataException();
        if (data.Length < 24 || data.Length > MaxBytes) throw new InvalidDataException();
        if (data[..8].SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) && data[12..16].SequenceEqual("IHDR"u8))
            return Check(BinaryPrimitives.ReadInt32BigEndian(data[16..]), BinaryPrimitives.ReadInt32BigEndian(data[20..]));
        if (U16(data) != 0xffd8) throw new InvalidDataException();
        int pos = 2;
        while (pos + 4 <= data.Length && data[pos] == 255)
        {
            while (pos < data.Length && data[pos] == 255) pos++;
            if (pos + 3 > data.Length) break;
            byte marker = data[pos++];
            if (marker is 0xda or 0xd9) break;
            int size = U16(data[pos..]);
            if (size < 2 || pos + size > data.Length) break;
            if (marker is 0xc0 or 0xc1 or 0xc2 && size >= 8) return Check(U16(data[(pos + 5)..]), U16(data[(pos + 3)..]));
            pos += size;
        }
        throw new InvalidDataException();
    }
    public static int[] Swatches(IEnumerable<int> pixels)
    {
        return pixels.Where(p => (p >>> 24) >= 128).GroupBy(p => p & 0xE0E0E0).OrderByDescending(x => x.Count()).Take(6)
            .Select(x => ((int)x.Average(p => (p >> 16) & 255) << 16) | ((int)x.Average(p => (p >> 8) & 255) << 8) | (int)x.Average(p => p & 255)).ToArray();
    }
    public static (int X, int Y) Turn(int x, int y, int width, int height, int orientation) => orientation switch
    {
        2 => (width - 1 - x, y),
        3 => (width - 1 - x, height - 1 - y),
        4 => (x, height - 1 - y),
        5 => (y, x),
        6 => (height - 1 - y, x),
        7 => (height - 1 - y, width - 1 - x),
        8 => (y, width - 1 - x),
        _ => (x, y)
    };
}

public record Coat(bool Dog = false, int Fur = 0xF1AE69, int Patch = 0xB66548, int Eye = 0x346666, int Pattern = 1, int Ear = 0, int Tail = 20, int Size = 0, int Spots = 2, int Collar = 0xE95767)
{
    public static readonly string[] Clips = ["idle", "walk", "sleep", "eat", "pet", "jump", "fall", "lift", "read", "blink", "wave", "nap", "chase", "sit", "stretch", "pounce"];
    public (int[] Pixels, int[] Head) Draw(string action, int frame)
    {
        const int ink = 0x452F38, cream = 0xFFF4DF, pink = 0xED948D;
        int[] pixels = new int[96 * 96];
        void Dot(int x, int y, int c) { if (x >= 0 && x < 96 && y >= 0 && y < 96) pixels[96 * y + x] = c | unchecked((int)0xff000000); }
        void Oval(int x, int y, int w, int h, int color, bool outline = true)
        {
            for (int j = -h; j <= h; j++) for (int i = -w; i <= w; i++)
                if (i * i * h * h + j * j * w * w <= h * h * w * w) Dot(x + i, y + j, outline && i * i * (h - 2) * (h - 2) + j * j * (w - 2) * (w - 2) > (h - 2) * (h - 2) * (w - 2) * (w - 2) ? ink : color);
        }
        double phase = frame * Math.PI / 4;
        int wobble = (int)Math.Round(2 * Math.Sin(phase));
        bool walk = action is "walk" or "chase", asleep = action is "sleep" or "nap";
        int leap = action is "jump" or "pounce" ? (int)Math.Round(Math.Sin(frame * Math.PI / 7) * 10) : 0;
        int y = (asleep ? 74 : 65) - leap + (walk ? Math.Abs(wobble) : action == "stretch" ? wobble * 2 : 0);
        int hx = 57 + (walk ? 2 : 0), hy = (asleep ? 65 : action == "eat" ? 59 : Dog ? 48 : 44) - leap +
            (action == "eat" ? wobble * 2 : action == "lift" ? -6 : wobble);
        var ears = Ear == 1 || Ear == 0 && Dog;
        int width = 22 + Math.Clamp(Size, -4, 4) + (Dog ? 3 : 0);
        for (int j = 0; j < Tail; j++)
        {
            double t = j / 24d;
            int tx = 32 - (int)((Dog ? 17 : 21) * Math.Sin(t * 2.2));
            int ty = y - (int)(t * (Dog ? 27 : 36) + Math.Sin(phase + t * 3) * t * (Dog ? 10 : 5));
            Oval(tx, ty, 6, 6, ink, false);
        }
        for (int j = 0; j < Tail; j++)
        {
            double t = j / 24d;
            Oval(32 - (int)((Dog ? 17 : 21) * Math.Sin(t * 2.2)), y - (int)(t * (Dog ? 27 : 36) + Math.Sin(phase + t * 3) * t * (Dog ? 10 : 5)), 4, 4, j > Tail - 6 ? cream : Fur, false);
        }
        Oval(42, y, width, asleep ? 12 : 17, Fur);
        for (int j = 0; j < Spots; j++) Oval(26 + j * 6, y + (j % 2 == 0 ? -4 : 1), 3, 4, Patch, false);
        if (!asleep) for (int j = 0; j < 4; j++)
        {
            double angle = phase + j * Math.PI + (j > 1 ? (Dog ? 2.7 : 1.8) : 0);
            int x = 25 + (j / 2) * 26 + (j % 2) * 9 + (walk ? (int)(Math.Cos(angle) * (Dog ? 9 : 6)) : 0);
            int foot = 83 - leap - (walk ? Math.Max(0, (int)(Math.Sin(angle) * 7)) : 0) - (action == "wave" && j == 3 ? 15 + wobble : 0);
            Oval(x, foot - 5, 6, 9, j % 2 == 0 ? Patch : Fur); Oval(x, foot, 7, 5, cream);
        }
        if (Collar >= 0) { Oval(hx, hy + 18, 18, 6, Collar); Oval(hx, hy + 23, 4, 5, 0xFFCE62); }
        foreach (int sign in new[] { -1, 1 })
        {
            if (ears) Oval(hx + sign * 24, hy - 4 + wobble, 10, 17, Patch);
            else for (int i = 0; i < 23; i++)
            {
                int x = hx + sign * (20 - i / 4);
                for (int k = -i / 2; k <= i / 2; k++) Dot(x + k, hy - 32 + i, Math.Abs(k) >= i / 2 - 1 ? ink : i < 8 ? Fur : pink);
            }
        }
        Oval(hx, hy, Dog ? 24 : 27, 21, Fur);
        if (Pattern == 1) for (int i = -1; i <= 1; i++) Oval(hx + i * 7, hy - 13, 2, i == 0 ? 6 : 4, Patch, false);
        if (Pattern == 2) Oval(hx - 12, hy - 3, 10, 13, Patch, false);
        foreach (int sign in new[] { -1, 1 })
        {
            int x = hx + sign * 11;
            if (asleep || action == "pet" || action == "blink" && frame is 2 or 3)
            { for (int j = -4; j <= 4; j++) { Dot(x + j, hy + Math.Abs(j) / 2, ink); Dot(x + j, hy + 1 + Math.Abs(j) / 2, ink); } }
            else { Oval(x, hy, 5, 6, Eye); Oval(x, hy, 2, 4, ink, false); Oval(x - 1, hy - 2, 1, 1, cream, false); }
            Oval(hx + sign * 17, hy + 7, 4, 2, pink, false);
        }
        Oval(hx, hy + 10, Dog ? 14 : 10, Dog ? 9 : 6, cream, false);
        Oval(hx, hy + 6, Dog ? 5 : 3, 3, Dog ? ink : pink, false);
        if (Dog || action == "eat") Oval(hx, hy + 12, 3, 3 + Math.Abs(wobble), pink, false);
        else for (int i = -5; i <= 5; i++) Dot(hx + i, hy + 10 + Math.Abs(i) % 3 / 2, ink);
        if (action == "pet") { Oval(13, 25 - wobble, 5, 5, pink, false); Oval(20, 25 - wobble, 5, 5, pink, false); for (int j = 0; j < 9; j++) for (int x = j; x < 17 - j; x++) Dot(8 + x, 27 + j - wobble, pink); }
        if (action == "eat") Oval(68, 85, 17, 5, 0xED7860);
        if (action == "read") { Oval(64, 78, 19, 9, 0x77BD96); Oval(64, 78, 1, 8, cream, false); }
        return (pixels, [hx - 27, hy - 22, 54, 44]);
    }
}
