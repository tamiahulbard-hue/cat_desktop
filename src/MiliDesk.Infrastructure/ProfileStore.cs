using System.Text.Json;
using MiliDesk.Core;
namespace MiliDesk.Infrastructure;

public sealed class ProfileStore(string folder)
{
    public string FilePath { get; } = Path.Combine(folder, "pets.json");
    public Profile Load()
    {
        if (!File.Exists(FilePath)) return new Profile();
        if (new FileInfo(FilePath).Length > 4_194_304) throw new InvalidDataException();
        var data = JsonSerializer.Deserialize<Profile>(File.ReadAllBytes(FilePath)) ?? throw new InvalidDataException();
        data.Validate(); return data;
    }
    public void Save(Profile data)
    {
        data.Validate();
        var bytes = JsonSerializer.SerializeToUtf8Bytes(data);
        if (bytes.Length > 4_194_304) throw new InvalidDataException();
        Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
        string temp = FilePath + "." + Guid.NewGuid() + ".tmp";
        try
        {
            using (var output = File.Create(temp)) { output.Write(bytes); output.Flush(true); }
            if (File.Exists(FilePath)) File.Replace(temp, FilePath, FilePath + ".bak");
            else File.Move(temp, FilePath);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }
}
