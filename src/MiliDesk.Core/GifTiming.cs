namespace MiliDesk.Core;

// WPF's GIF encoder may replace the requested delay with zero. Walk the
// blocks of our own encoded frames, preserving palettes, transparency and LZW.
public static class GifTiming
{
    public const ushort Delay = 20;
    public static byte[] Apply(byte[] source, int expected)
    {
        if (expected is < 1 or > 30 || source.Length is < 14 or > 4194304 ||
            !(source.AsSpan(0, 6).SequenceEqual("GIF89a"u8) || source.AsSpan(0, 6).SequenceEqual("GIF87a"u8)))
            throw new InvalidDataException();
        using var output = new MemoryStream();
        int i = 13, count = 0;
        bool hasControl = false;
        byte Take()
        {
            if (i >= source.Length) throw new InvalidDataException();
            return source[i++];
        }
        void Skip(int size)
        {
            if (size > source.Length - i) throw new InvalidDataException();
            i += size;
        }
        void Palette(byte flags)
        {
            if ((flags & 128) != 0) Skip(6 << (flags & 7));
        }
        void Blocks()
        {
            int size;
            while ((size = Take()) != 0) Skip(size);
        }
        Palette(source[10]);
        output.Write("GIF89a"u8);
        output.Write(source, 6, i - 6);
        while (true)
        {
            int start = i;
            switch (Take())
            {
                case 0x21:
                    if (Take() == 0xf9)
                    {
                        if (hasControl || Take() != 4) throw new InvalidDataException();
                        Skip(4);
                        if (Take() != 0) throw new InvalidDataException();
                        output.Write(source, start, 4);
                        output.WriteByte((byte)Delay);
                        output.WriteByte((byte)(Delay >> 8));
                        output.Write(source, start + 6, 2);
                        hasControl = true;
                        continue;
                    }
                    Blocks();
                    break;
                case 0x2c:
                    if (++count > expected) throw new InvalidDataException();
                    if (!hasControl) output.Write([0x21, 0xf9, 4, 0, (byte)Delay, (byte)(Delay >> 8), 0, 0]);
                    hasControl = false;
                    Skip(8);
                    Palette(Take());
                    Take();
                    Blocks();
                    break;
                case 0x3b:
                    if (count != expected || i != source.Length || hasControl || output.Length >= 4194304)
                        throw new InvalidDataException();
                    output.WriteByte(0x3b);
                    return output.ToArray();
                default:
                    throw new InvalidDataException();
            }
            output.Write(source, start, i - start);
        }
    }
}
