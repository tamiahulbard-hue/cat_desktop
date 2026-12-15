using Microsoft.Data.Sqlite;
namespace MiliDesk.Tests;

public class Storage
{
    [Fact]
    public void NativeLibraryLoads()
    {
        using var db = new SqliteConnection("Data Source=:memory:");
        db.Open();
        Assert.StartsWith("3.", db.ServerVersion);
    }
}
