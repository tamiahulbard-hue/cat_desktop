using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Buffers.Binary;
using MiliDesk.Core;
using MiliDesk.Infrastructure;
namespace MiliDesk.App;

internal class Cell(int width, int height)
{
    public int W = width, H = height, Ms = 180;
    public int[] Pixels = new int[width * height], Head = [20, 17, 56, 44];
    public Cell Copy() => new(W, H) { Pixels = [.. Pixels], Head = [.. Head], Ms = Ms };
    public BitmapSource Image() => BitmapSource.Create(W, H, 96, 96, PixelFormats.Bgra32, null, Pixels, W * 4);
    public void Load(BitmapSource source)
    {
        if (source.PixelWidth != W || source.PixelHeight != H) throw new InvalidDataException();
        new FormatConvertedBitmap(source, PixelFormats.Bgra32, null, 0).CopyPixels(Pixels, W * 4, 0);
    }
    public void Mirror()
    {
        for (int y = 0; y < H; y++) Array.Reverse(Pixels, y * W, W);
        Head[0] = W - Head[0] - Head[2];
    }
    public byte[] Png()
    {
        var encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(Image()));
        using var s = new MemoryStream(); encoder.Save(s);
        var b = s.ToArray();
        // WPF adds metadata. The workshop accepts pixel chunks only.
        using var result = new MemoryStream(); result.Write(b, 0, 8);
        for (int i = 8; i < b.Length;)
        {
            int len = BinaryPrimitives.ReadInt32BigEndian(b.AsSpan(i)) + 12;
            if (System.Text.Encoding.ASCII.GetString(b, i + 4, 4) is "IHDR" or "IDAT" or "IEND") result.Write(b, i, len);
            i += len;
        }
        return result.ToArray();
    }
}
internal class Sketchbook
{
    public Dictionary<string, List<Cell>> Layers = [];
    public HashSet<string> Loops = [];
    public List<Cell> Get(string id)
    {
        if (!Layers.TryGetValue(id, out var cells)) Layers[id] = cells = [id switch { "wear" => new(80, 80), "bed" => new(192, 116), _ => new(96, 96) }];
        return cells;
    }
    public byte[] Export(PackInfo spec, Dictionary<string, ActionSet> actions)
    {
        Dictionary<string, byte[]> images = []; Dictionary<string, Clip> clips = [];
        string? accessory = null, bed = null;
        foreach (var (id, cells) in Layers)
        {
            if (cells.All(c => c.Pixels.All(p => (p >>> 24) < 128))) continue;
            string Write(Cell cell)
            {
                string file = "art" + images.Count + ".png"; images.Add(file, cell.Png()); return file;
            }
            if (id == "wear") { accessory = Write(cells[0]); continue; }
            if (id == "bed") { bed = Write(cells[0]); continue; }
            clips.Add(id, new(cells.Select(Write).ToArray(), cells.Select(c => c.Ms).ToArray(), Loops.Contains(id), cells.Select(c => c.Head).ToArray()));
        }
        if (images.Count == 0) throw new InvalidDataException();
        return ResourcePack.Export(spec with { Actions = clips, Accessory = accessory, Furniture = bed }, images, actions);
    }
}
