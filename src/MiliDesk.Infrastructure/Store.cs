using System.Text.Json;
using Microsoft.Data.Sqlite;
using MiliDesk.Core;

namespace MiliDesk.Infrastructure;

public sealed partial class Store : IPetStore, IDisposable
{
    readonly SqliteConnection db;
    readonly object gate = new();
    Task tail = Task.CompletedTask;
    public Exception? Fault { get; private set; }
    static readonly string[] Tables = ["pet_state", "preferences", "todos", "focus_sessions", "reminders", "notice_log", "memories", "usage_ledger", "weather_cache", "care_actions"];
    public Store(string file)
    {
        string Conn(string path) => new SqliteConnectionStringBuilder { DataSource = path, Pooling = false, ForeignKeys = true }.ToString();
        bool existing = File.Exists(file);
        if (existing && File.GetAttributes(file).HasFlag(FileAttributes.ReadOnly))
            throw new IOException("存档只读，未修改文件");
        db = new(Conn(file));
        try
        {
            db.Open();
            using var cmd = db.CreateCommand(); cmd.CommandText = "PRAGMA user_version";
            var version = (long)cmd.ExecuteScalar()!;
            if (version > 9) throw new InvalidDataException("存档版本过新");
            if (version < 9)
            {
                if (existing)
                {
                    using var backup = new SqliteConnection(Conn(file + "." + DateTime.UtcNow.Ticks + ".bak"));
                    backup.Open(); db.BackupDatabase(backup);
                }
                using var tx = db.BeginTransaction();
                cmd.Transaction = tx;
                if (version == 0) foreach (string name in Tables)
                {
                    cmd.CommandText = $"CREATE TABLE {name}(id TEXT PRIMARY KEY, data TEXT NOT NULL CHECK(json_valid(data)))";
                    cmd.ExecuteNonQuery();
                }
                cmd.CommandText = "PRAGMA user_version=9"; cmd.ExecuteNonQuery(); tx.Commit();
            }
        }
        catch { db.Dispose(); throw; }
    }
    public T? Get<T>(string table, string id = "1")
    {
        if (!Tables.Contains(table)) throw new ArgumentException(nameof(table));
        lock (gate)
        {
            using var cmd = db.CreateCommand();
            cmd.CommandText = $"SELECT data FROM {table} WHERE id=$id";
            cmd.Parameters.AddWithValue("$id", id);
            return cmd.ExecuteScalar() is string data ? JsonSerializer.Deserialize<T>(data) : default;
        }
    }
    readonly object order = new();
    public Task Write(params (string table, string id, object? item)[] items)
    {
        var rows = items.Select(v => (v.table, v.id, json: v.item == null ? null : JsonSerializer.Serialize(v.item))).ToArray();
        lock (order) return tail = tail.ContinueWith(_ =>
        {
            try
            {
                lock (gate)
                {
                    using var tx = db.BeginTransaction();
                    foreach (var row in rows)
                    {
                        if (!Tables.Contains(row.table)) throw new ArgumentException("table");
                        using var cmd = db.CreateCommand(); cmd.Transaction = tx;
                        cmd.CommandText = row.json == null ? $"DELETE FROM {row.table} WHERE id=$id" :
                        $"INSERT INTO {row.table} VALUES($id,$data) ON CONFLICT(id) DO UPDATE SET data=excluded.data";
                        cmd.Parameters.AddWithValue("$id", row.id);
                        if (row.json != null) cmd.Parameters.AddWithValue("$data", row.json);
                        cmd.ExecuteNonQuery();
                    }
                    tx.Commit();
                }
            }
            catch (Exception ex) { Fault = ex; throw; }
        }, TaskScheduler.Default);
    }
    public Task SaveAsync(Care care, Preferences settings, string? action = null)
    {
        List<(string, string, object?)> rows = [("pet_state", "1", care), ("preferences", "1", settings)];
        if (action != null) rows.Add(("care_actions", action, new { Action = action, care.Last }));
        return Write(rows.ToArray());
    }
    public (Care, Preferences) Restore(IClock clock)
    {
        var p = Get<Preferences>("preferences") ?? new();
        var c = Get<Care>("pet_state") ?? new();
        if (p.Work == null || p.Forest?.Trees == null || p.Trips == null || p.Theatre?.Album == null || p.Landscape?.Calendar == null || string.IsNullOrWhiteSpace(p.Name) || p.Family is not { Others: not null, Outside: not null, Bonds: not null } f ||
            f.Others.ContainsKey(f.Active) || f.Outside.Count > 2 || f.Outside.Any(id => !f.Others.ContainsKey(id)) ||
            f.Others.Values.Any(r => r == null || r.Pet == null))
            throw new InvalidDataException("伙伴存档不完整");
        f.Upgrade(); p.Trips.Validate(f);
        foreach (var pet in f.Others.Values.Select(r => r.Pet).Append(c))
        {
            if (pet.Habits?.Play?.Length != 24 || pet.Habits.Focus?.Length != 24 || pet.Habits.Toys?.Length != 6 || pet.Journal?.Pages == null || pet.Home?.Games == null || pet.Home.Room is < 0 or >= House.RoomCount || pet.Home.Rooms == null || pet.Home.Furniture == null || pet.Home.Rooms.Values.Any(room => room == null || room.Keys.Any(k => k is < 0 or >= House.FurnitureCount)))
                throw new InvalidDataException("成长记录不完整");
        }
        c.Advance(clock.UtcNow, p, clock.Zone);
        SaveAsync(c, p).GetAwaiter().GetResult();
        return (c, p);
    }
    public async Task BackupAsync(string path)
    {
        Task pending; lock (order) pending = tail; await pending.ConfigureAwait(false);
        await Task.Run(() =>
        {
            lock (gate)
            {
                if (Fault != null) throw new IOException("Pending save failed", Fault);
                if (File.Exists(path)) throw new IOException("Backup exists");
                using var copy = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path, Pooling = false }.ToString());
                copy.Open(); db.BackupDatabase(copy);
            }
        }).ConfigureAwait(false);
    }
    public void Dispose() { try { tail.GetAwaiter().GetResult(); } finally { db.Dispose(); } }
}
