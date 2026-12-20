using System.Security.Cryptography;
using System.Text;
using MiliDesk.Core;
namespace MiliDesk.Windows;

public sealed class Vault(string folder) : ISecretStore
{
    readonly string file = Path.Combine(folder, "secrets.bin");
    public string Seal(string text) => Convert.ToBase64String(ProtectedData.Protect(Encoding.UTF8.GetBytes(text), null, DataProtectionScope.CurrentUser));
    public string Open(string data) => Encoding.UTF8.GetString(ProtectedData.Unprotect(Convert.FromBase64String(data), null, DataProtectionScope.CurrentUser));
    public void Put(string key) => PutFor(Models.Routes["OpenAI"], key);
    public void PutFor(string route, string key)
    {
        string temp = Path.Combine(folder, "secrets.tmp");
        File.WriteAllText(temp, Seal(route + "\n" + key)); File.Move(temp, file, true);
    }
    public string? Read() => ReadFor(Models.Routes["OpenAI"]);
    public string? ReadFor(string route)
    {
        if (!File.Exists(file)) return null;
        var raw = Open(File.ReadAllText(file)); int pos = raw.IndexOf('\n');
        if (pos < 0) return route == Models.Routes["OpenAI"] ? raw : null;
        return raw[..pos] == route ? raw[(pos + 1)..] : null;
    }
    public void Clear() { File.Delete(file); File.Delete(Path.Combine(folder, "secrets.tmp")); }
}
