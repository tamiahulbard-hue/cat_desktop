using System.Buffers.Binary;
using System.IO.Compression;
using System.Text.Json;
using System.Text.RegularExpressions;
using MiliDesk.Core;
namespace MiliDesk.Infrastructure;

public record PackInfo(int Format, string Name, string? Greeting, string? Personality, Dictionary<string, Clip>? Actions, string? Furniture, string? Accessory, Temper? Behavior = null);
public record Clip(string[] Frames, int[] DurationMs, bool Loop, int[][]? Heads = null);
public sealed class ResourcePack
{
    public PackInfo Info { get; }
    public Dictionary<string, ActionSet> Poses { get; } = new();
    public Dictionary<string, byte[]> Images { get; } = new(StringComparer.OrdinalIgnoreCase);
    const int MaxBytes = 12 * 1024 * 1024;
    public static ResourcePack Read(byte[] data, IReadOnlyDictionary<string, ActionSet> basis)
    {
        if (data.Length > MaxBytes) throw new InvalidDataException("包不能超过 12 MiB");
        using var archive = new ZipArchive(new MemoryStream(data), ZipArchiveMode.Read);
        return new ResourcePack(archive, basis);
    }
    public static byte[] Export(PackInfo info, IReadOnlyDictionary<string, byte[]> images, IReadOnlyDictionary<string, ActionSet> basis)
    {
        using var buffer = new MemoryStream();
        using (var zip = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        {
            void Put(string file, byte[] data)
            {
                using var stream = zip.CreateEntry(file).Open(); stream.Write(data);
            }
            Put("pack.json", JsonSerializer.SerializeToUtf8Bytes(info, JsonSerializerOptions.Web));
            foreach (var image in images) Put(image.Key, image.Value);
        }
        var result = buffer.ToArray();
        Read(result, basis);
        return result;
    }
    static byte[] Bytes(ZipArchiveEntry entry, int limit)
    {
        if (entry.Length < 1 || entry.Length > limit) throw new InvalidDataException();
        var data = new byte[checked((int)entry.Length)];
        using var stream = entry.Open(); stream.ReadExactly(data);
        if (stream.ReadByte() != -1) throw new InvalidDataException();
        return data;
    }
    static void Check(bool ok) { if (!ok) throw new InvalidDataException("无效的资源包"); }
    public static void ValidatePng(byte[] png, int width, int height)
    {
        bool pixels = false;
        Check(png.Length > 33 && png.AsSpan(0, 8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) &&
    png.AsSpan(12, 4).SequenceEqual("IHDR"u8) && BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(16)) == width &&
    BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(20)) == height && png[24] == 8 && png[25] == 6);
        int pos = 8;
        while (pos <= png.Length - 12)
        {
            int size = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(pos));
            Check(size >= 0 && size <= png.Length - pos - 12);
            var tag = System.Text.Encoding.ASCII.GetString(png, pos + 4, 4);
            Check(tag == "IDAT" || tag == "IEND" || pos == 8 && tag == "IHDR" && size == 13);
            uint crc = uint.MaxValue;
            foreach (byte value in png.AsSpan(pos + 4, size + 4))
            {
                crc ^= value;
                for (int i = 0; i < 8; i++) crc = (crc >> 1) ^ ((crc & 1) == 0 ? 0 : 0xedb88320u);
            }
            Check(~crc == BinaryPrimitives.ReadUInt32BigEndian(png.AsSpan(pos + 8 + size)));
            if (tag == "IDAT" && size > 0) pixels = true;
            pos += 12 + size;
            if (tag == "IEND") { Check(pixels && pos == png.Length && size == 0); return; }
        }
        throw new InvalidDataException();
    }
    ResourcePack(ZipArchive archive, IReadOnlyDictionary<string, ActionSet> basis)
    {
        Check(archive.Entries.Count is > 0 and <= 515);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var e in archive.Entries) Check(names.Add(e.FullName) && (e.FullName == "pack.json" || Regex.IsMatch(e.FullName, @"\A[A-Za-z0-9_-]{1,60}\.png\z")));
        Check(archive.Entries.All(e => e.CompressedLength > 0 && e.Length <= Math.Max(65536, e.CompressedLength * 250)));
        Check(archive.Entries.Sum(e => e.Length) <= MaxBytes);
        var json = archive.GetEntry("pack.json") ?? throw new InvalidDataException();
        Info = JsonSerializer.Deserialize<PackInfo>(Bytes(json, 262144), JsonSerializerOptions.Web) ?? throw new InvalidDataException();
        Check(Info.Format == 1 && Info.Name is { Length: > 0 and <= 28 } && !Info.Name.Any(char.IsControl));
        Check(Info.Behavior == null || Enum.IsDefined(Info.Behavior.Value));
        Check(Info.Personality == null || Models.Personas.ContainsKey(Info.Personality));
        Check(Info.Greeting == null || Info.Greeting.Length <= 120 && !Info.Greeting.Any(char.IsControl));
        void Image(string id, int width, int height)
        {
            var entry = archive.GetEntry(id) ?? throw new InvalidDataException();
            if (!Images.TryGetValue(id, out var png)) Images[id] = png = Bytes(entry, 131072);
            ValidatePng(png, width, height);
        }
        if (Info.Furniture != null) Image(Info.Furniture, 192, 116);
        if (Info.Accessory != null) Image(Info.Accessory, 80, 80);
        int total = 0;
        foreach (var (id, clip) in Info.Actions ?? [])
        {
            Check(basis.ContainsKey(id));
            int n = clip.Frames.Length; total += n;
            Check(total <= 512 && n is > 0 and <= 48 && clip.DurationMs.Length == n && clip.DurationMs.All(ms => ms is >= 30 and <= 3000));
            foreach (string file in clip.Frames) Image(file, 96, 96);
            var standard = basis[id];
            var heads = clip.Heads ?? Enumerable.Range(0, n).Select(i => standard.Heads[i % standard.Heads.Length]).ToArray();
            Check(heads.Length == n && heads.All(h => h.Length == 4 && h[0] >= 0 && h[1] >= 0 && h[2] is > 0 and <= 96 && h[3] is > 0 and <= 96 && h[0] <= 96 - h[2] && h[1] <= 96 - h[3]));
            Poses[id] = new(id, clip.Frames, clip.DurationMs, clip.Loop, [48, 88], heads, Enumerable.Range(0, n).Select(i => standard.Paws[i % standard.Paws.Length]).ToArray(), "idle");
        }
        Check(Images.Count + 1 == names.Count && (Poses.Count == 0 || Poses.ContainsKey("idle")));
    }
}
