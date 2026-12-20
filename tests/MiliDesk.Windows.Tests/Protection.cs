using MiliDesk.Windows;
namespace MiliDesk.Tests;

public class Protection
{
    [Fact]
    public void Protect()
    {
        var dir = Directory.CreateTempSubdirectory();
        var v = new Vault(dir.FullName); string value = Guid.NewGuid().ToString();
        v.Put(value); Assert.Equal(value, v.Read());
        Assert.DoesNotContain(value, File.ReadAllText(Path.Combine(dir.FullName, "secrets.bin")));
        Assert.Null(v.ReadFor("https://example.com/chat/completions"));
        v.PutFor("https://example.com/chat/completions", value);
        Assert.Null(v.Read()); Assert.Equal(value, v.ReadFor("https://example.com/chat/completions"));
        v.Clear(); Assert.Null(v.Read()); dir.Delete();
    }
}
