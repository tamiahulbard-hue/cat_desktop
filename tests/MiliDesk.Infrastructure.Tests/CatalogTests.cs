using MiliDesk.Infrastructure;
using MiliDesk.Core;
using System.Text.Json;
using System.Net;
namespace MiliDesk.Tests;

public class CatalogTests
{
    static string Root => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../assets/community"));
    static byte[] Read(string file) => File.ReadAllBytes(Path.Combine(Root, file));
    static Listing[] List() => Catalog.Parse(Read("index.json"));
    [Fact]
    public void OfflineList()
    {
        var basis = ActionSet.Load(Path.Combine(Root, "../cats/mili/actions.json"));
        Assert.Equal(4, List().Select(x => x.Type).Distinct().Count());
        foreach (var e in List())
        {
            Catalog.Verify(e, Read(e.Preview), true);
            Catalog.Verify(e, Read(e.File), false);
            var pack = ResourcePack.Read(Read(e.File), basis); Assert.NotEmpty(pack.Images);
        }
        Assert.Empty(Catalog.Parse("[]"u8.ToArray()));
    }
    [Fact]
    public void NoArbitraryPaths()
    {
        var e = List()[0];
        foreach (var x in new[] { e with { File = "../a" }, e with { Type = "script" }, e with { Minimum = "999.0" }, e with { Preview = "https://example.org" }, e with { Size = int.MaxValue } })
        {
            Assert.Throws<InvalidDataException>(() => Catalog.Verify(x, Read(e.File), false));
        }
        Assert.Throws<InvalidDataException>(() => Catalog.Parse(JsonSerializer.SerializeToUtf8Bytes(new[] { e, e })));
        Assert.Throws<InvalidDataException>(() => Catalog.Parse(new byte[Catalog.Limit + 1]));
    }
    [Fact]
    public async Task BadDownload()
    {
        foreach (var code in new[] { HttpStatusCode.Redirect, HttpStatusCode.NotFound, HttpStatusCode.OK })
        {
            var handler = new Handler((r, t) => Task.FromResult(new HttpResponseMessage(code) { Content = new ByteArrayContent([1, 2, 3]) }));
            using var client = new HttpClient(handler); var catalog = new Catalog(client);
            await Assert.ThrowsAsync<InvalidDataException>(() => catalog.Read(List()[0], false, default));
            Assert.Equal(1, handler.Calls);
        }
        Assert.Throws<InvalidDataException>(() => ResourcePack.ValidatePng(new byte[50], 96, 96));
        var pic = Read(List()[1].Preview); pic[^14] ^= 1; Assert.Throws<InvalidDataException>(() => ResourcePack.ValidatePng(pic, 96, 96));
        var e = List()[0]; var b = Read(e.File); b[0]++;
        Assert.Throws<InvalidDataException>(() => Catalog.Verify(e, b, false));
    }
    [Fact]
    public async Task Cancel()
    {
        using var source = new CancellationTokenSource();
        using var client = new HttpClient(new Handler(async (r, t) => { source.Cancel(); await Task.Delay(100, t); return new(); }));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new Catalog(client).Index(source.Token));
    }
}
