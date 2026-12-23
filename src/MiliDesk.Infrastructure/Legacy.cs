using System.Runtime.InteropServices;
using System.Text.Json;
using MiliDesk.Core;
namespace MiliDesk.Infrastructure;

// The only SQL path is a read-only migration of the two pet records.
static class Legacy
{
    const string Library = "winsqlite3.dll";
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_open_v2([MarshalAs(UnmanagedType.LPUTF8Str)] string path, out nint db, int flags, nint vfs);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_close(nint db);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_prepare_v2(nint db, [MarshalAs(UnmanagedType.LPUTF8Str)] string sql, int length, out nint stmt, nint tail);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_step(nint stmt);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_finalize(nint stmt);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] static extern nint sqlite3_column_text(nint stmt, int index);
    [DllImport(Library, CallingConvention = CallingConvention.Cdecl)] static extern int sqlite3_column_bytes(nint stmt, int index);
    static string Read(nint db, string sql)
    {
        if (sqlite3_prepare_v2(db, sql, -1, out var s, 0) != 0) throw new InvalidDataException();
        try
        {
            if (sqlite3_step(s) != 100) throw new InvalidDataException();
            int length = sqlite3_column_bytes(s, 0);
            if (length is <= 0 or > 33554432) throw new InvalidDataException();
            return Marshal.PtrToStringUTF8(sqlite3_column_text(s, 0), length);
        }
        finally { sqlite3_finalize(s); }
    }
    sealed class Family
    {
        public int Active { get; set; }
        public Dictionary<int, int> Species { get; set; } = [];
        public Dictionary<string, int> Affinity { get; set; } = [];
        public Dictionary<int, int> Bonds { get; set; } = [];
        public Dictionary<int, Resident> Others { get; set; } = [];
    }
    sealed record Resident(string Name, Care Pet);
    sealed class Options
    {
        public string Name { get; set; } = "米粒";
        public int Size { get; set; } = 3;
        public bool Mute { get; set; }
        public bool Still { get; set; }
        public bool HideFullscreen { get; set; } = true;
        public bool Climb { get; set; } = true;
        public Family Family { get; set; } = new();
    }
    public static Profile Import(string path)
    {
        if (!File.Exists(path)) return new();
        if (sqlite3_open_v2(path, out var db, 1, 0) != 0) { if (db != 0) sqlite3_close(db); throw new IOException("旧存档只读打开失败"); }
        try
        {
            if (!int.TryParse(Read(db, "PRAGMA user_version"), out int version) || version is < 1 or > 9) throw new InvalidDataException();
            var old = JsonSerializer.Deserialize<Options>(Read(db, "SELECT data FROM preferences WHERE id='1'")) ?? throw new InvalidDataException();
            var active = JsonSerializer.Deserialize<Care>(Read(db, "SELECT data FROM pet_state WHERE id='1'")) ?? throw new InvalidDataException();
            var f = old.Family;
            Care Map(int key, string name, Care value)
            {
                value.Id = Guid.NewGuid(); value.Friends = []; value.LegacyId = key; value.Kind = f.Species.GetValueOrDefault(key, key); value.Name = name;
                return value;
            }
            if (f.Others.ContainsKey(f.Active)) throw new InvalidDataException();
            Profile p = new()
            {
                Size = Math.Clamp(old.Size, 2, 5),
                Auto = !old.Still,
                Climb = old.Climb,
                HideFull = old.HideFullscreen,
                Volume = old.Mute ? 0 : 40,
                Pets = [Map(f.Active, old.Name, active)]
            };
            foreach (var (key, resident) in f.Others) p.Resting.Add(Map(key, resident.Name, resident.Pet));
            var members = p.Pets.Concat(p.Resting).ToDictionary(c => c.LegacyId!.Value);
            void Link(int x, int y, int score)
            {
                if (x == y || !members.TryGetValue(x, out var a) || !members.TryGetValue(y, out var b)) return;
                a.Friends[b.Id] = b.Friends[a.Id] = Math.Clamp(score, 0, 100);
            }
            foreach (var (key, value) in f.Bonds) Link(key / 10, key % 10, value);
            foreach (var (key, value) in f.Affinity)
            {
                string[] pair = key.Split('-');
                if (pair.Length == 2 && int.TryParse(pair[0], out var x) && int.TryParse(pair[1], out var y))
                    Link(x, y, value);
            }
            p.Validate(); return p;
        }
        finally { sqlite3_close(db); }
    }
}
