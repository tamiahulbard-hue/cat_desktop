using System.IO.Compression;
using MiliDesk.Core;
using MiliDesk.Infrastructure;
namespace MiliDesk.Tests;

public class PackTests
{
    static readonly string Assets = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../assets"));
    static readonly Dictionary<string, ActionSet> Basis = ActionSet.Load(Path.Combine(Assets, "cats/mili/actions.json"));
    static byte[] Archive(params (string File, byte[] Body)[] entries)
    {
        using var buffer = new MemoryStream();
        using (var archive = new ZipArchive(buffer, ZipArchiveMode.Create, true))
        {
            foreach (var e in entries) { using var f = archive.CreateEntry(e.File).Open(); f.Write(e.Body); }
        }
        return buffer.ToArray();
    }
    [Fact]
    public void RoundTrip()
    {
        var pack = ResourcePack.Read(File.ReadAllBytes(Path.Combine(Assets, "workshop/snowdrop.milipack")), Basis);
        var copy = ResourcePack.Read(ResourcePack.Export(pack.Info with { Behavior = Temper.Timid }, pack.Images, Basis), Basis);
        Assert.Equal(Temper.Timid, copy.Info.Behavior); Assert.Equal(47, copy.Poses.Count);
        Assert.All(pack.Images, x => Assert.Equal(x.Value, copy.Images[x.Key]));
        Assert.Throws<InvalidDataException>(() => ResourcePack.Export(pack.Info with { Behavior = (Temper)99 }, pack.Images, Basis));
    }
    [Fact]
    public void Snowdrop()
    {
        var pack = ResourcePack.Read(File.ReadAllBytes(Path.Combine(Assets, "workshop/snowdrop.milipack")), Basis);
        Assert.Equal(47, pack.Poses.Count); Assert.Equal(375, pack.Images.Count);
        Assert.Equal("治愈", pack.Info.Personality); Assert.NotNull(pack.Info.Furniture);
    }
    [Theory]
    [InlineData("../one.png")]
    [InlineData("plugin.dll")]
    [InlineData("one.ps1")]
    [InlineData("a/one.png")]
    [InlineData("PACK.JSON")]
    public void RejectUnlistedFile(string path)
    {
        var bytes = Archive(("pack.json", """{"format":1,"name":"cat"}"""u8.ToArray()), (path, [0]));
        Assert.Throws<InvalidDataException>(() => ResourcePack.Read(bytes, Basis));
    }
    [Fact]
    public void CostumeOnly()
    {
        var raw = File.ReadAllBytes(Path.Combine(Assets, "studio/wear1.png"));
        var bytes = Archive(("pack.json", """{"format":1,"name":"bow","accessory":"bow.png"}"""u8.ToArray()), ("bow.png", raw));
        var pack = ResourcePack.Read(bytes, Basis); Assert.Empty(pack.Poses); Assert.Single(pack.Images);
    }
    [Fact]
    public void ValidateSizesAndFrameTimes()
    {
        var manifest = """{"format":1,"name":"demo","actions":{"idle":{"frames":["a.png"],"durationMs":[0],"loop":true}}}""";
        var frame = File.ReadAllBytes(Path.Combine(Assets, "cats/mili/idle_0.png"));
        byte[] Data() => Archive(("pack.json", System.Text.Encoding.UTF8.GetBytes(manifest)), ("a.png", frame));
        Assert.Throws<InvalidDataException>(() => ResourcePack.Read(Data(), Basis));
        manifest = manifest.Replace("[0]", "[200]");
        Assert.Single(ResourcePack.Read(Data(), Basis).Poses);
        frame[19] = 100;
        Assert.Throws<InvalidDataException>(() => ResourcePack.Read(Data(), Basis));
    }
    [Fact]
    public void RejectOversizedInput()
    {
        Assert.Throws<InvalidDataException>(() => ResourcePack.Read(new byte[12 * 1024 * 1024 + 1], Basis));
    }
}
