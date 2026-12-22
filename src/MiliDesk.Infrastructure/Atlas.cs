using MiliDesk.Core;
using System.IO.Compression;
using System.Text.Json;
namespace MiliDesk.Infrastructure;

public sealed class Atlas : IDisposable
{
    readonly ZipArchive zip;
    public Dictionary<string, ActionSet> Clips { get; }
    public Atlas(string root, int kind)
    {
        zip = ZipFile.OpenRead(Path.Combine(root, "assets", "pets", kind + ".zip"));
        try
        {
            using var data = Read("index.json");
            Clips = JsonSerializer.Deserialize<ActionSet[]>(data, JsonSerializerOptions.Web)!.ToDictionary(a => a.Id);
            if (!Clips.ContainsKey("idle")) throw new InvalidDataException();
        }
        catch { zip.Dispose(); throw; }
    }
    public Stream Read(string name) => zip.GetEntry(name) is { Length: > 0 and < 1048576 } item ? item.Open() : throw new InvalidDataException(name);
    public void Dispose() => zip.Dispose();
}
