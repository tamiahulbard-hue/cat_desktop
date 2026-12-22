using System.Net;
using System.Text;
using System.Text.Json;
using MiliDesk.Core;
using MiliDesk.Infrastructure;
namespace MiliDesk.Tests;

public sealed class ChatTests : IDisposable
{
    sealed class Dummy : ISecretStore
    {
        public void Put(string key) => throw new NotSupportedException();
        public string Read() => Guid.NewGuid().ToString();
        public void Clear() { }
        public string Seal(string s) => Convert.ToBase64String(Encoding.UTF8.GetBytes(s));
        public string Open(string s) => Encoding.UTF8.GetString(Convert.FromBase64String(s));
    }
    readonly Store db = new(":memory:");
    readonly Dummy vault = new();
    readonly FakeClock time = new();
    readonly Preferences prefs = new() { Online = true };
    static readonly ChatInput query = new("Hello", [], [], "米粒", 75);
    const string Good = """{"output":[{"type":"message","content":[{"type":"output_text","text":"你好"}]}],"usage":{"input_tokens":100,"output_tokens":10}}""";
    [Fact]
    public async Task SeparateResidents()
    {
        var now = DateTimeOffset.UtcNow;
        await db.SaveMemories([new(Guid.NewGuid(), "喜好", "橘子", false, now, now)], vault);
        await db.SaveMemories([new(Guid.NewGuid(), "喜好", "萝卜", false, now, now)], vault, "2");
        Assert.Equal("橘子", db.Memories(vault, "1").Single().Text);
        Assert.Equal("萝卜", db.Memories(vault, "2").Single().Text);
    }
    [Fact]
    public async Task CheckIn()
    {
        var now = time.UtcNow; var day = DateOnly.FromDateTime(now.DateTime);
        var m = new Memory(Guid.NewGuid(), "喜好", "local", false, now, now, day);
        Assert.Null(Memory.Due([m], day.AddDays(-1), true)); Assert.Null(Memory.Due([m], day, false));
        Assert.Equal(m, Memory.Due([m], day, true));
        await db.SaveMemories([m with { Notified = true }], vault);
        Assert.Null(Memory.Due(db.Memories(vault), day, true));
        await db.SaveMemories([], vault); Assert.Null(Memory.Due(db.Memories(vault), day, true));
    }
    [Fact]
    public async Task LetterHasNoPrivateNotes()
    {
        prefs.Work.Note = "DO_NOT_SEND";
        using var client = new HttpClient(new Handler(async (req, token) =>
        {
            string raw = await req.Content!.ReadAsStringAsync(token);
            Assert.DoesNotContain("DO_NOT_SEND", raw);
            Assert.DoesNotContain("audio", raw);
            Assert.DoesNotContain("image", raw);
            return await Handler.Ok(Good);
        }));
        var api = new Responses(client, vault, db, time);
        Assert.True((await api.ReplyAsync(query, prefs, default)).Ok);
    }
    [Fact]
    public async Task SharedFacts()
    {
        var bodies = new List<string>();
        using var client = new HttpClient(new Handler(async (r, t) => { bodies.Add(await r.Content!.ReadAsStringAsync(t)); return await Handler.Ok(Good); }));
        var api = new Responses(client, vault, db, time);
        var c = new Care(); var stats = c.Highlights(new(2026, 1, 2));
        Assert.Null(stats.Yesterday);
        var q = query with { Highlights = stats with { Focus = 15267 } };
        prefs.MemoryOn = false; Assert.True((await api.ReplyAsync(q, prefs, default)).Ok);
        Assert.DoesNotContain("15267", bodies[0]);
        prefs.MemoryOn = true; Assert.True((await api.ReplyAsync(q, prefs, default)).Ok); Assert.Contains("15267", bodies[1]);
        Assert.Equal("comfort", Models.Parse("[comfort]hi").Emotion);
        Assert.Null(Models.Parse("[execute]hi").Emotion);
    }
    public void Dispose() => db.Dispose();
    [Fact]
    public async Task T10_T11_ConsentAndRecall()
    {
        var memory = new Memory(Guid.NewGuid(), "喜好", "allowed", true, time.UtcNow, time.UtcNow);
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        using (var a = new Store(path)) await a.SaveMemories([memory, memory with { Cloud = false, Text = "private" }], vault);
        var bodies = new List<string>();
        var h = new Handler(async (r, t) =>
        {
            Assert.Equal("https://api.openai.com/v1/responses", r.RequestUri!.AbsoluteUri);
            bodies.Add(await r.Content!.ReadAsStringAsync(t)); return await Handler.Ok(Good);
        });
        using var client = new HttpClient(h);
        using (var b = new Store(path))
        {
            var api = new Responses(client, vault, b, time);
            Assert.False((await api.ReplyAsync(query, new(), default)).Ok); Assert.Equal(0, h.Calls);
            Assert.True((await api.ReplyAsync(query with { Memories = b.Memories(vault).ToArray() }, prefs, default)).Ok);
            Assert.Contains("allowed", bodies[0]); Assert.DoesNotContain("private", bodies[0]);
            using var doc = JsonDocument.Parse(bodies[0]); Assert.False(doc.RootElement.GetProperty("store").GetBoolean());
            Assert.False(doc.RootElement.TryGetProperty("tools", out _));
            await b.SaveMemories([], vault);
            Assert.True((await api.ReplyAsync(query with { Memories = b.Memories(vault).ToArray() }, prefs, default)).Ok);
            Assert.DoesNotContain("allowed", bodies[1]);
            Assert.Equal(.00024m, api.Usage().Total);
        }
        using (var c = new Store(path))
        {
            prefs.Daily = 2;
            Assert.False((await new Responses(client, vault, c, time).ReplyAsync(query, prefs, default)).Ok);
            Assert.Equal(2, h.Calls);
        }
        File.Delete(path);
    }
    [Fact]
    public void T11_Limits()
    {
        var a = new Chatter { Interaction = time.UtcNow };
        var t = time.UtcNow;
        Assert.Null(a.Choose(t, true)); Assert.Null(a.Choose(t.AddHours(1), false));
        Assert.NotNull(a.Choose(t.AddHours(1), true)); Assert.Null(a.Choose(t.AddHours(2), true));
        Assert.NotNull(a.Choose(t.AddHours(3), true)); Assert.NotNull(a.Choose(t.AddHours(5), true));
        Assert.Null(a.Choose(t.AddHours(7), true)); Assert.NotNull(a.Choose(t.AddDays(1), true));
        Assert.False(Memory.Allowed("密码")); Assert.False(Memory.Allowed("Bearer"));
    }
    [Theory]
    [InlineData(401, "密钥")]
    [InlineData(429, "受限")]
    [InlineData(500, "服务")]
    [InlineData(0, "超时")]
    [InlineData(-1, "网络")]
    public async Task T12_NoRetry(int code, string hint)
    {
        var h = new Handler((_, _) => code == 0 ? throw new TaskCanceledException() : code < 0 ? throw new HttpRequestException() : Task.FromResult(new HttpResponseMessage((HttpStatusCode)code)));
        using var client = new HttpClient(h);
        var api = new Responses(client, vault, db, time);
        var result = await api.ReplyAsync(query, prefs, default);
        Assert.False(result.Ok); Assert.Contains(hint, result.Text); Assert.Equal(1, h.Calls);
        Assert.Equal(1, api.Usage().Estimated);
    }
    [Fact]
    public async Task T12_LateCancelAndBudget()
    {
        var signal = new TaskCompletionSource();
        var finish = new TaskCompletionSource();
        var h = new Handler(async (_, _) => { signal.SetResult(); await finish.Task; return await Handler.Ok(Good); });
        using var client = new HttpClient(h);
        var api = new Responses(client, vault, db, time);
        Assert.False((await api.ReplyAsync(query, new() { Online = true, Model = "" }, default)).Ok);
        Assert.False((await api.ReplyAsync(query, new() { Online = true, Budget = .0001m }, default)).Ok);
        Assert.False((await api.ReplyAsync(query with { Text = new string('X', 2000) }, prefs, default)).Ok);
        Assert.Equal(0, h.Calls);
        using var cancel = new CancellationTokenSource();
        var one = api.ReplyAsync(query, prefs, cancel.Token);
        await signal.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.False((await api.ReplyAsync(query, prefs, default)).Ok);
        cancel.Cancel(); finish.SetResult();
        Assert.False((await one).Ok); Assert.Equal(1, h.Calls); Assert.Equal(1, api.Usage().Estimated);
    }
    [Fact]
    public async Task T12_MissingUsage()
    {
        using var client = new HttpClient(new Handler((_, _) => Handler.Ok("""{"output":[{"type":"message","content":[{"type":"output_text","text":"ok"}]}]}""")));
        var api = new Responses(client, vault, db, time);
        Assert.True((await api.ReplyAsync(query, prefs, default)).Ok);
        Assert.Equal(1, api.Usage().Estimated);
    }
}
