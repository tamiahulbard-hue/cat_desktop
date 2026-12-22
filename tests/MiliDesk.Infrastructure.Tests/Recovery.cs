using Microsoft.Data.Sqlite;
using MiliDesk.Infrastructure;
namespace MiliDesk.Tests;

public class Recovery
{
    [Fact]
    public async Task MixedFieldsRefuseBadFamily()
    {
        using var db = new Store(":memory:");
        await db.Write(("preferences", "1", new { Name = "demo", Family = new { Outside = new[] { 2 } } }));
        Assert.Throws<InvalidDataException>(() => db.Restore(new MiliDesk.Core.Clock()));
        Assert.Equal(2, Assert.Single(db.Get<MiliDesk.Core.Preferences>("preferences")!.Family.Outside));
    }
    [Fact]
    public void DamagedAndFutureFilesArePreserved()
    {
        var dir = Directory.CreateTempSubdirectory();
        string path = Path.Combine(dir.FullName, "test.db");
        try
        {
            using (var con = new SqliteConnection($"Data Source={path};Pooling=False"))
            {
                con.Open(); using var cmd = con.CreateCommand(); cmd.CommandText = "PRAGMA user_version=999"; cmd.ExecuteNonQuery();
            }
            var bytes = File.ReadAllBytes(path);
            Assert.Throws<InvalidDataException>(() => new Store(path)); Assert.Equal(bytes, File.ReadAllBytes(path));
            File.SetAttributes(path, FileAttributes.ReadOnly); Assert.Throws<IOException>(() => new Store(path));
            File.SetAttributes(path, FileAttributes.Normal); File.WriteAllBytes(path, new byte[256]);
            Assert.Throws<SqliteException>(() => new Store(path)); Assert.Equal(new byte[256], File.ReadAllBytes(path));
        }
        finally { if (File.Exists(path)) { File.SetAttributes(path, FileAttributes.Normal); File.Delete(path); } dir.Delete(); }
    }
    [Fact]
    public async Task UpgradeAndBackup()
    {
        var dir = Directory.CreateTempSubdirectory(); string path = Path.Combine(dir.FullName, "mili.db");
        using (var db = new Store(path)) await db.Write(("preferences", "1", new { Name = "旧伙伴", First = false }), ("pet_state", "1", new { Bond = 51 }));
        using (var conn = new SqliteConnection($"Data Source={path};Pooling=False"))
        {
            conn.Open(); using var cmd = conn.CreateCommand(); cmd.CommandText = "PRAGMA user_version=1"; cmd.ExecuteNonQuery();
        }
        using (var db = new Store(path))
        {
            Assert.Single(dir.GetFiles("*.bak")); var (pet, prefs) = db.Restore(new MiliDesk.Core.Clock());
            Assert.False(prefs.First); Assert.Equal(51, pet.Bond); Assert.Equal("旧伙伴", prefs.Name);
            Assert.Equal("1", prefs.Family.Key); await db.BackupAsync(path + ".copy");
        }
        using (var backup = new Store(path + ".copy")) Assert.Equal(51, backup.Get<MiliDesk.Core.Care>("pet_state")!.Bond);
        foreach (var file in dir.GetFiles()) file.Delete();
        dir.Delete();
    }
    [Fact]
    public void T13_FailedMigrationPreservesOriginal()
    {
        var dir = Directory.CreateTempSubdirectory();
        string path = Path.Combine(dir.FullName, "old.db");
        using (var conn = new SqliteConnection($"Data Source={path};Pooling=False"))
        {
            conn.Open();
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "CREATE TABLE preferences(value TEXT); INSERT INTO preferences VALUES('demo')";
            cmd.ExecuteNonQuery();
        }
        Assert.Throws<SqliteException>(() => new Store(path));
        string backup = Assert.Single(Directory.GetFiles(dir.FullName, "*.bak"));
        foreach (string file in new[] { backup, path })
        {
            using var conn = new SqliteConnection($"Data Source={file};Pooling=False"); conn.Open();
            using var cmd = conn.CreateCommand(); cmd.CommandText = "SELECT value FROM preferences";
            Assert.Equal("demo", cmd.ExecuteScalar());
            cmd.CommandText = "PRAGMA user_version"; Assert.Equal(0L, cmd.ExecuteScalar());
        }
        File.Delete(path); File.Delete(backup); dir.Delete();
    }
}
