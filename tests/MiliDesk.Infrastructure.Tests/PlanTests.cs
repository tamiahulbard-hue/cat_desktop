using MiliDesk.Core;
using MiliDesk.Infrastructure;
namespace MiliDesk.Tests;

public class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 10, 2, 9, 0, 0, TimeSpan.Zero);
    public TimeZoneInfo Zone => TimeZoneInfo.Utc;
    public double Seconds => 0;
}
public sealed class Handler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
{
    public int Calls;
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        Calls++; return send(request, token);
    }
    public static Task<HttpResponseMessage> Ok(string body) => Task.FromResult(new HttpResponseMessage() { Content = new StringContent(body) });
}
public class PlanTests
{
    [Fact]
    public async Task T08_PauseRestartResume()
    {
        var path = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
        var now = new FakeClock().UtcNow;
        var t = new Todo(Guid.NewGuid(), "one", now.AddHours(1));
        using (var db = new Store(path))
        {
            var p = db.LoadPlan(); p.Todos.Add(t); p.Start(now, false, t.Id);
            p.Pause(now.AddMinutes(5)); p.Remove(t); await db.SavePlan(p);
        }
        using (var db = new Store(path))
        {
            var p = db.LoadPlan(); p.Undo(); Assert.Equal(t, Assert.Single(p.Todos));
            now = now.AddHours(1); Assert.Equal(1200, p.Left(now)); p.Pause(now);
            foreach (var a in p.Alerts) a.Next = now;
            Assert.Null(p.Tick(now, true, now.AddDays(1)));
            now = now.AddHours(1);
            Assert.Equal(1, p.Tick(now, false, now.AddDays(1))!.Rank);
            var text = p.Tick(now, false, now.AddDays(1))!.Text;
            Assert.Contains("one", text); Assert.Contains("喝水", text); Assert.Contains("休息", text);
            Assert.Null(p.Tick(now, false, now.AddDays(1)));
            Assert.Single(p.History); Assert.Null(t.Done); p.Start(now, true);
            Assert.Equal(300, p.Left(now)); await db.SavePlan(p);
        }
        File.Delete(path);
    }
    [Fact]
    public async Task T09_Weather()
    {
        var time = new FakeClock();
        var handler = new Handler((r, _) =>
        {
            if (r.RequestUri!.Host.StartsWith("geocoding"))
                return Handler.Ok("""{"results":[{"name":"A","admin1":"B","latitude":1,"longitude":1,"timezone":"UTC"},{"name":"A","admin1":"C","latitude":2,"longitude":2,"timezone":"UTC"}]}""");
            if (time.UtcNow.Hour != 9) throw new HttpRequestException();
            return Handler.Ok("""{"daily":{"time":["2026-10-01","2026-10-02"],"temperature_2m_min":[10,11],"temperature_2m_max":[20,22],"precipitation_probability_max":[50,null]}}""");
        });
        using var client = new HttpClient(handler);
        var f = new Forecast(client, time);
        Assert.Null(await f.ForecastAsync(null, null, default)); Assert.Equal(0, handler.Calls);
        var cities = await f.FindAsync("A", default); Assert.Equal(2, cities.Length);
        var a = cities[1]; var w = await f.ForecastAsync(a, null, default);
        Assert.Equal(11, w!.Low); Assert.Null(w.Rain);
        Assert.Same(w, await f.ForecastAsync(a, w, default)); Assert.Equal(2, handler.Calls);
        time.UtcNow = time.UtcNow.AddHours(4);
        Assert.Same(w, await f.ForecastAsync(a, w, default)); Assert.Equal(3, handler.Calls);
        time.UtcNow = time.UtcNow.AddDays(1);
        Assert.Null(await f.ForecastAsync(a, w, default));
    }
}
