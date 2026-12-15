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
        v.Clear(); Assert.Null(v.Read()); dir.Delete();
    }
}
