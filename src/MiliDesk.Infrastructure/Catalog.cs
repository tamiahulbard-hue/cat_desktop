using System.Text.Json;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using MiliDesk.Core;
namespace MiliDesk.Infrastructure;

public record Listing(string Id, string Title, string Author, string Type, string License, string Version, string Minimum,
    string File, int Size, string Sha256, string Preview, string PreviewHash);
public sealed class Catalog(HttpClient client)
{
    public const string BaseUrl = "https://raw.githubusercontent.com/tamiahulbard-hue/cat_desktop/main/assets/community/";
    public const int Limit = 128 * 1024;
    static void Check(bool value) { if (!value) throw new InvalidDataException(); }
    static bool Text(string? text) => text is { Length: > 0 and <= 64 } && !string.IsNullOrWhiteSpace(text) && !text.Any(char.IsControl);
    static bool Digest(string s) => Text(s) && Regex.IsMatch(s, "^[A-Fa-f0-9]{64}$");
    static void Validate(Listing entry)
    {
        Check(Text(entry.Id) && Regex.IsMatch(entry.Id, "^[a-z0-9_-]{1,40}$"));
        Check(entry.File == entry.Id + ".milipack" && entry.Preview == entry.Id + ".png");
        Check(Text(entry.Author) && Text(entry.Title) && Text(entry.License) && entry.Type is "pet" or "animation" or "wear" or "furniture");
        Check(entry.Size is > 0 and <= 12582912 && Digest(entry.Sha256) && Digest(entry.PreviewHash));
        Check(Version.TryParse(entry.Version, out var v) && v.Major == 1 && Version.TryParse(entry.Minimum, out var min) && min <= typeof(Catalog).Assembly.GetName().Version);
    }
    public static Listing[] Parse(byte[] bytes)
    {
        Check(bytes.Length <= Limit);
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web) { MaxDepth = 6, UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow };
        var entries = JsonSerializer.Deserialize<Listing[]>(bytes, options) ?? throw new InvalidDataException();
        Check(entries.Length <= 100);
        HashSet<string> ids = [], titles = new(StringComparer.OrdinalIgnoreCase);
        foreach (var e in entries)
        {
            if (e == null) throw new InvalidDataException();
            Validate(e); Check(ids.Add(e.Id) && titles.Add(e.Title.Trim()));
        }
        return entries;
    }
    public static void Verify(Listing e, byte[] data, bool preview)
    {
        Validate(e);
        Check(preview ? data.Length <= Limit : data.Length == e.Size);
        Check(string.Equals(Convert.ToHexString(SHA256.HashData(data)), preview ? e.PreviewHash : e.Sha256, StringComparison.OrdinalIgnoreCase));
        if (preview) ResourcePack.ValidatePng(data, 96, 96);
    }
    async Task<byte[]> Fetch(string file, int limit, CancellationToken token)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromSeconds(14));
        var uri = new Uri(BaseUrl + file);
        using var response = await client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
        Check(response.StatusCode == System.Net.HttpStatusCode.OK && (response.RequestMessage?.RequestUri == null || response.RequestMessage.RequestUri == uri));
        if (response.Content.Headers.ContentLength is { } n) Check(n <= limit);
        using var s = await response.Content.ReadAsStreamAsync(timeout.Token);
        using var output = new MemoryStream();
        byte[] buf = new byte[16384];
        while (true)
        {
            int used = await s.ReadAsync(buf, timeout.Token);
            if (used == 0) break;
            Check(output.Length + used <= limit); output.Write(buf, 0, used);
        }
        token.ThrowIfCancellationRequested();
        return output.ToArray();
    }
    public async Task<byte[]> Index(CancellationToken token)
    {
        var bytes = await Fetch("index.json", Limit, token); Parse(bytes); return bytes;
    }
    public async Task<byte[]> Read(Listing e, bool preview, CancellationToken token)
    {
        Validate(e);
        var bytes = await Fetch(preview ? e.Preview : e.File, preview ? Limit : e.Size, token);
        Verify(e, bytes, preview); return bytes;
    }
}
