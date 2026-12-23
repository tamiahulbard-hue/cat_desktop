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
        INSERT INTO preferences VALUES('1','{"Name":"豆豆","Mute":true,"Family":{"Active":100,"Species":{"100":1,"1":1},"Affinity":{"1-100":7},"Others":{"1":{"Name":"一一","Pet":{"Bond":38}}}},"Note":"secret"}');
        INSERT INTO pet_state VALUES('1','{"Mood":76,"Food":42,"Temper":3,"Home":{"Private":"secret"}}');
        """, 0, 0, 0)); } finally { sqlite3_close(db); }
        var source = File.ReadAllBytes(file); new FileInfo(file).IsReadOnly = true;
        var data = Store.Load(); var c = Assert.Single(data.Pets);
        Assert.Equal(1, c.Kind); Assert.Equal(100, c.LegacyId); Assert.Equal("豆豆", c.Name);
        Assert.Equal(Temper.Timid, c.Temper); Assert.Equal(0, data.Volume);
        Assert.True(data.Invite(1, Assert.Single(data.Resting).Id));
        Store.Save(data); Assert.Equal("一一", Store.Load().Pets[1].Name);
        var after = Store.Load();
        Assert.Equal(7, after.Pets[0].Friends[after.Pets[1].Id]); Assert.Equal(7, after.Pets[1].Friends[c.Id]);
        Assert.Equal(source, File.ReadAllBytes(file));
        Assert.DoesNotContain("secret", File.ReadAllText(Store.FilePath));
    }
    [Theory]
    [InlineData("{")]
    [InlineData("{}")]
    [InlineData("{\"Version\":1}")]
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
    public void FileRecoveryNeverResetsMissingPrimary()
    {
        Profile p = new(); p.Pets[0].Name = "雁子"; Store.Save(p);
        p.Pets[0].Name = "秋风"; Store.Save(p);
        File.Delete(Store.FilePath);
        Assert.Throws<InvalidDataException>(() => Store.Load());
        File.Copy(Store.FilePath + ".bak", Store.FilePath);
        Assert.Equal("雁子", Store.Load().Pets[0].Name);
    }
    [Theory]
    [MemberData(nameof(ProfileTests.Kinds), MemberType = typeof(ProfileTests))]
    public void StoryAcrossRestarts(int kind)
    {
        Profile p = Store.Load(); p.Change(0, kind);
        var pet = p.Pets[0]; pet.X = -305; pet.Y = 1300; pet.Stroke(); pet.Habits.Place(.6); Assert.True(pet.Feed());
        p.Pass = true; p.Size = 4; Store.Save(p);
        var next = Store.Load();
        Assert.True(next.Pass); Assert.Equal(4, next.Size);
        var reloaded = Assert.Single(next.Pets);
        Assert.Equal(kind, reloaded.Kind); Assert.Equal(pet.Id, reloaded.Id);
        Assert.Equal(-305d, reloaded.X); Assert.Equal(1300, reloaded.Y);
        Assert.Equal(92, reloaded.Food); Assert.Equal(1, reloaded.Habits.Pats); Assert.Equal(.6, reloaded.Habits.Spot);
    }
    [Fact]
    public void ReadOnly()
    {
        Store.Save(new()); new FileInfo(Store.FilePath).IsReadOnly = true;
        Assert.Throws<IOException>(() => Store.Load());
    }
}
