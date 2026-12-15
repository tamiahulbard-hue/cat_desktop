using Microsoft.Data.Sqlite;
using MiliDesk.Infrastructure;
namespace MiliDesk.Tests;

public class Recovery
{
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
