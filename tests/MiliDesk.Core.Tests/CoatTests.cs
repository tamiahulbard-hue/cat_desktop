using MiliDesk.Core;
using System.Buffers.Binary;
namespace MiliDesk.Tests;

public class CoatTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Frames(bool dog)
    {
        foreach (var pose in Coat.Clips) for (int frame = 0; frame < 8; frame++)
        {
            var (pixels, head) = new Coat(dog).Draw(pose, frame);
            Assert.Equal(96 * 96, pixels.Length); Assert.Equal(0, pixels[0]);
            Assert.InRange(head[0], 0, 96 - head[2]); Assert.InRange(head[1], 0, 96 - head[3]);
            Assert.NotEqual(0, pixels[(head[1] + 22) * 96 + head[0] + 27]);
        }
        Assert.NotEqual(new Coat(dog).Draw("walk", 3).Pixels, new Coat(!dog).Draw("walk", 3).Pixels);
    }
    [Fact]
    public void AlphaAndPalette()
    {
        int a = unchecked((int)0xffaa2255), b = unchecked((int)0xff1360de);
        Assert.Empty(LocalPicture.Swatches([1, 4, 0]));
        Assert.Equal(new[] { 0xaa2255 }, LocalPicture.Swatches([a, a]));
        Assert.Equal(new[] { 0xaa2255, 0x1360de }, LocalPicture.Swatches([a, b, a, 0]));
    }
    [Fact]
    public void NoHugeDecode()
    {
        byte[] png = File.ReadAllBytes(Path.Combine(ArtTests.Cats, "idle_0.png"));
        Assert.Equal((96, 96), LocalPicture.Measure(png));
        BinaryPrimitives.WriteInt32BigEndian(png.AsSpan(16), 100000);
        Assert.Throws<InvalidDataException>(() => LocalPicture.Measure(png));
        Assert.Throws<InvalidDataException>(() => LocalPicture.Measure([0xff, 0xd8]));
        Assert.Throws<InvalidDataException>(() => LocalPicture.Measure(new byte[LocalPicture.MaxBytes + 1]));
    }
    [Fact]
    public void Exif()
    {
        Assert.Equal((2, 0), LocalPicture.Turn(0, 0, 2, 3, 6));
        Assert.Equal((0, 1), LocalPicture.Turn(0, 0, 2, 3, 8));
        for (int i = 1; i <= 8; i++)
        {
            var result = new HashSet<(int, int)>();
            for (int x = 0; x < 2; x++) for (int y = 0; y < 3; y++) result.Add(LocalPicture.Turn(x, y, 2, 3, i));
            Assert.Equal(6, result.Count);
        }
    }
}
