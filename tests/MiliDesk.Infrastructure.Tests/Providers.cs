using MiliDesk.Core;
using MiliDesk.Infrastructure;
namespace MiliDesk.Tests;

public class Providers
{
    class Key : ISecretStore
    {
        public void Put(string s) => throw new NotSupportedException();
        public string? Read() => throw new InvalidOperationException();
        public string? ReadFor(string route) => Guid.NewGuid().ToString();
        public void Clear() { }
        public string Seal(string s) => s;
        public string Open(string s) => s;
    }
    [Theory]
    [InlineData("DeepSeek")]
    [InlineData("通义千问")]
    [InlineData("智谱")]
    [InlineData("兼容接口")]
    [InlineData("Ollama")]
    public async Task RoundTrip(string provider)
    {
        using var db = new Store(":memory:");
        var prefs = new Preferences { Online = true, Provider = provider, Endpoint = "https://example.com/v1/chat/completions", InputRate = 1, OutputRate = 2, Model = "demo" };
        bool local = provider == "Ollama";
        var handler = new Handler(async (r, c) =>
        {
            Assert.Equal(Models.Route(provider, prefs.Endpoint), r.RequestUri!.AbsoluteUri);
            Assert.Equal(local, r.Headers.Authorization == null);
            var body = await r.Content!.ReadAsStringAsync(c);
            Assert.Contains("messages", body);
            return await Handler.Ok(local ? """{"message":{"content":"[dance] yes"}}""" : """{"choices":[{"message":{"content":"[dance] yes"}}],"usage":{"prompt_tokens":5,"completion_tokens":4}}""");
        });
        using var http = new HttpClient(handler);
        var api = new Responses(http, new Key(), db, new FakeClock());
        var a = await api.ReplyAsync(new("Hello", [], [], "米粒", 70), prefs, default);
        Assert.True(a.Ok, a.Text); Assert.Equal("dance", a.Emotion); Assert.Equal("yes", a.Text);
        Assert.Equal(local ? 0m : .000013m, api.Usage().Total);
    }
    [Fact]
    public void NoActionsOrInsecureEndpoints()
    {
        Assert.Null(Models.Parse("[run] calc.exe").Emotion);
        Assert.Null(Models.Route("兼容接口", "http://example.com/chat/completions"));
        Assert.Null(Models.Route("兼容接口", "https://foo@example.com/chat/completions"));
        Assert.Null(Models.Route("unknown", "https://example.com/chat/completions"));
        Assert.Equal(Models.Routes["OpenAI"], Models.Route("OpenAI", "https://example.com"));
    }
}
