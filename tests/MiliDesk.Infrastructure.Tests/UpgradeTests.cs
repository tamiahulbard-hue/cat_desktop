using System.Runtime.InteropServices;
using System.Text.Json;
using MiliDesk.Core;
using MiliDesk.Infrastructure;
namespace MiliDesk.Tests;

public class UpgradeTests : IDisposable
{
    readonly DirectoryInfo dir = Directory.CreateTempSubdirectory();
    ProfileStore Store => new(dir.FullName);
    public void Dispose() { foreach (var file in dir.GetFiles()) { file.IsReadOnly = false; file.Delete(); } dir.Delete(); }
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_open([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out nint db);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_exec(nint db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, nint cb, nint p, nint error);
    [DllImport("winsqlite3.dll", CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_close(nint db);
    [Fact]
    public void ImportOnlyPetFields()
    {
        string file = Path.Combine(dir.FullName, "mili.db");
        Assert.Equal(0, sqlite3_open(file, out var db));
        try { Assert.Equal(0, sqlite3_exec(db, """
        PRAGMA user_version=9;
        CREATE TABLE preferences(id TEXT,data TEXT);
        CREATE TABLE pet_state(id TEXT,data TEXT);
        INSERT INTO preferences VALUES('1','{"Name":"豆豆","Mute":true,"Family":{"Active":100,"Species":{"100":1,"1":1},"Others":{"1":{"Name":"一一","Pet":{"Bond":38}}}},"Note":"secret"}');
        INSERT INTO pet_state VALUES('1','{"Mood":76,"Food":42,"Temper":3,"Home":{"Private":"secret"}}');
        """, 0, 0, 0)); } finally { sqlite3_close(db); }
        var source = File.ReadAllBytes(file); new FileInfo(file).IsReadOnly = true;
        var data = Store.Load(); var c = Assert.Single(data.Pets);
        Assert.Equal(1, c.Kind); Assert.Equal(100, c.LegacyId); Assert.Equal("豆豆", c.Name);
        Assert.Equal(Temper.Timid, c.Temper); Assert.Equal(0, data.Volume);
        Assert.True(data.Invite(1, Assert.Single(data.Resting).Id));
        Store.Save(data); Assert.Equal("一一", Store.Load().Pets[1].Name);
        Assert.Equal(source, File.ReadAllBytes(file));
        Assert.DoesNotContain("secret", File.ReadAllText(Store.FilePath));
    }
    [Theory]
    [InlineData("{")]
    [InlineData("{\"Version\":12}")]
    [InlineData("{\"Pets\":[]}")]
    public void RejectInvalid(string content)
    {
        File.WriteAllText(Store.FilePath, content);
        var e = Record.Exception(() => Store.Load());
        Assert.True(e is InvalidDataException or JsonException);
        Assert.Equal(content, File.ReadAllText(Store.FilePath));
    }
    [Fact]
    public void ReadOnly()
    {
        Store.Save(new()); new FileInfo(Store.FilePath).IsReadOnly = true;
        Assert.Throws<IOException>(() => Store.Load());
    }
}
