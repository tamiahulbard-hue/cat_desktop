using MiliDesk.Core;
using MiliDesk.Infrastructure;
using Microsoft.Data.Sqlite;
namespace MiliDesk.Tests;

public class TripTests
{
    readonly DateTimeOffset now = DateTimeOffset.UnixEpoch.AddDays(100);
    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(5)]
    public async Task RouteAfterRestart(int route)
    {
        using var db = new Store(":memory:");
        var p = new Preferences(); var t = p.Trips;
        p.Family.Adopt(1, "B", default, 0);
        Assert.True(t.Depart(p.Family, [0, 1], route, 1, now, 53));
        Assert.False(t.Depart(p.Family, [1], route, 0, now, 65));
        Assert.Equal(TripState.Packing, t.State(now));
        Assert.True(t.Away(1, now.AddSeconds(10)));
        Assert.Null(t.Arrive(now.AddHours(-1)));
        Assert.True(t.Away(1, now.AddHours(-1)));
        await db.SaveWorld(new(), p, new());
        var (_, next) = db.Restore(new Clock()); t = next.Trips;
        var arrival = t.Current!.Due.ToOffset(TimeSpan.FromHours(-7));
        Assert.Equal(TripState.Returning, t.State(arrival.AddSeconds(-1)));
        var card = t.Arrive(arrival.AddHours(1))!;
        Assert.NotNull(card); Assert.Equal(2, card.Trip.Members.Length);
        for (int i = 0; i < 10; i++) Assert.Null(t.Arrive(arrival.AddHours(2)));
        Assert.Equal(2, Assert.Single(t.Inventory).Value); Assert.Single(t.Cards);
        Assert.True(File.Exists(Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, $"../../../../../assets/studio/map{route}.png"))));
    }
    [Fact]
    public void SameTodoAndDuplicateRounds()
    {
        var p = new Preferences(); var t = p.Trips; var plan = new Planner();
        var todo = new Todo(Guid.NewGuid(), "a", null); plan.Todos.Add(todo);
        t.Depart(p.Family, [0], 4, 0, now, 2, true);
        plan.Start(now, false, todo.Id); plan.Remove(todo); var id = plan.Current!.Id;
        var end = now.AddMinutes(25);
        plan.Tick(end, true, end.AddDays(1));
        var card = t.Arrive(end, plan.History.Single());
        Assert.Equal(id, card!.Session); Assert.Single(t.Cards);
        Assert.True(t.Depart(p.Family, [0], 4, 0, end, 1, true));
        Assert.Null(t.Arrive(end, plan.History.Single()));
        plan.Start(end, false, todo.Id); Assert.NotEqual(id, plan.Current!.Id);
        var trip = t.Current!.Id; Assert.True(t.Recall(trip)); Assert.False(t.Recall(trip));
        Assert.Null(t.Arrive(end.AddDays(2))); Assert.Single(t.Cards);
    }
    [Fact]
    public void RejectConflictingTrips()
    {
        var p = new Preferences();
        var t = p.Trips;
        Assert.True(t.Depart(p.Family, [0], 0, 0, now, 53));
        var trip = t.Current!;
        t.Current = trip with { Bag = -1 };
        Assert.Throws<InvalidDataException>(() => t.Validate(p.Family));
        t.Current = trip with { Members = [0, 0] };
        Assert.Throws<InvalidDataException>(() => t.Validate(p.Family));
        t.Current = trip;
        Assert.NotNull(t.Arrive(trip.Due));
        t.Validate(p.Family);
        t.Current = trip;
        Assert.Throws<InvalidDataException>(() => t.Validate(p.Family));
        t.Current = null;
        t.Cards.Add(t.Cards[0]);
        Assert.Throws<InvalidDataException>(() => t.Validate(p.Family));
    }
    [Fact]
    public async Task FailedWriteRollsBackBoth()
    {
        var dir = Directory.CreateTempSubdirectory();
        var path = Path.Combine(dir.FullName, "world.db");
        var p = new Preferences(); var plan = new Planner();
        p.Trips.Depart(p.Family, [0], 0, 0, now, 2, true); plan.Start(now);
        using (var db = new Store(path))
        {
            await db.SaveWorld(new(), p, plan);
            using var connection = new SqliteConnection($"Data Source={path};Pooling=False");
            connection.Open(); using var command = connection.CreateCommand();
            command.CommandText = "CREATE TRIGGER block BEFORE UPDATE ON focus_sessions BEGIN SELECT RAISE(ABORT, 'simulated'); END;"; command.ExecuteNonQuery();
            plan.Tick(now.AddHours(1), true, now.AddDays(1));
            p.Trips.Arrive(now.AddHours(1), plan.History.Single());
            await Assert.ThrowsAsync<SqliteException>(() => db.SaveWorld(new(), p, plan));
            Assert.Equal(0, db.LoadPlan().Rounds);
            Assert.Empty(db.Get<Preferences>("preferences")!.Trips.Inventory);
            command.CommandText = "DROP TRIGGER block"; command.ExecuteNonQuery();
            await db.SaveWorld(new(), p, plan);
        }
        using (var db = new Store(path))
        {
            Assert.Equal(1, db.LoadPlan().Rounds); var (_, next) = db.Restore(new Clock());
            Assert.Single(next.Trips.Cards); Assert.Null(next.Trips.Arrive(now.AddHours(2)));
        }
        foreach (var file in dir.GetFiles()) file.Delete(); dir.Delete();
    }
}
