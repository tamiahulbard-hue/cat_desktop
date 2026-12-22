using System.Text.Json;
using MiliDesk.Core;
namespace MiliDesk.Infrastructure;

public sealed partial class Store : ITodoStore
{
    public Planner LoadPlan()
    {
        var plan = Get<Planner>("focus_sessions") ?? new();
        plan.Todos = Get<List<Todo>>("todos") ?? [];
        plan.Queue = Get<Notices>("notice_log") ?? new();
        plan.Alerts = Get<List<Reminder>>("reminders") ?? plan.Alerts;
        return plan;
    }
    public Task SaveWorld(Care pet, Preferences prefs, Planner plan, string? action = null)
    {
        List<(string, string, object?)> rows = [
            ("pet_state","1",pet),("preferences","1",prefs),("todos","1",plan.Todos),
            ("notice_log","1",plan.Queue),("reminders","1",plan.Alerts),
            ("focus_sessions","1",new Planner{Current=plan.Current,Rounds=plan.Rounds,History=plan.History,Deleted=plan.Deleted,Last=plan.Last})];
        if (action != null) rows.Add(("care_actions", action, new { Action = action, pet.Last }));
        return Write(rows.ToArray());
    }
    public Task SavePlan(Planner p) => Write(("todos", "1", p.Todos), ("notice_log", "1", p.Queue), ("reminders", "1", p.Alerts),
        ("focus_sessions", "1", new Planner { Current = p.Current, Rounds = p.Rounds, History = p.History, Deleted = p.Deleted, Last = p.Last }));
}

public sealed class Forecast(HttpClient client, IClock clock) : IWeatherProvider
{
    public static DateOnly LocalDay(City city, DateTimeOffset now) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(now, city.Zone).DateTime);
    public async Task<City[]> FindAsync(string name, CancellationToken cancel)
    {
        if (string.IsNullOrWhiteSpace(name)) return [];
        var json = await client.GetStringAsync("https://geocoding-api.open-meteo.com/v1/search?language=zh&count=10&name=" + Uri.EscapeDataString(name.Trim()), cancel);
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("results", out var list)) return [];
        return list.EnumerateArray().Where(x => x.TryGetProperty("timezone", out _)).Select(x =>
        {
            string? Read(string k) => x.TryGetProperty(k, out var item) ? item.GetString() : null;
            return new City($"{Read("name")} · {Read("admin1")} {Read("country")}", Math.Round(x.GetProperty("latitude").GetDouble(), 2),
                Math.Round(x.GetProperty("longitude").GetDouble(), 2), Read("timezone")!);
        }).ToArray();
    }
    public async Task<Weather?> ForecastAsync(City? city, Weather? previous, CancellationToken cancel)
    {
        if (city == null) return null;
        var now = clock.UtcNow;
        var day = LocalDay(city, now);
        var old = previous?.City == city && previous.Date == day ? previous : null;
        if (old != null && now >= old.Updated && now - old.Updated < TimeSpan.FromHours(3)) return old;
        try
        {
            string url = FormattableString.Invariant($"https://api.open-meteo.com/v1/forecast?latitude={city.Lat}&longitude={city.Lon}&daily=temperature_2m_min,temperature_2m_max,precipitation_probability_max,weather_code&timezone=auto&forecast_days=2");
            using var doc = JsonDocument.Parse(await client.GetStringAsync(url, cancel));
            var d = doc.RootElement.GetProperty("daily");
            int i = 0;
            foreach (var date in d.GetProperty("time").EnumerateArray())
            {
                if (date.GetDateTime().Date == day.ToDateTime(default))
                {
                    int? Optional(string key) => d.TryGetProperty(key, out var a) && a.GetArrayLength() > i && a[i].ValueKind == JsonValueKind.Number ? a[i].GetInt32() : null;
                    return new(city, day, d.GetProperty("temperature_2m_min")[i].GetDouble(), d.GetProperty("temperature_2m_max")[i].GetDouble(), Optional("precipitation_probability_max"), Optional("weather_code"), now);
                }
                i++;
            }
            return old;
        }
        catch (Exception) when (!cancel.IsCancellationRequested) { return old; }
    }
}
