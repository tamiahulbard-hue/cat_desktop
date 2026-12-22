using Microsoft.Data.Sqlite;
using MiliDesk.Infrastructure;
namespace MiliDesk.Tests;

public class Recovery
{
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
