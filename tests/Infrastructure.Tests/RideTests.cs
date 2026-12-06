using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Microsoft.Data.Sqlite;
using Xunit;

namespace CyclingSimulator.Tests;

public sealed class RideTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("cycling-ride-").FullName;
    private sealed class Clock : TimeProvider
    {
        private long ticks;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => ticks;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddTicks(ticks);
        public void Step(int milliseconds) => ticks += TimeSpan.FromMilliseconds(milliseconds).Ticks;
    }

    [Fact]
    public void OneSimulatedHourIsRecordedAcrossModesAndRecovery()
    {
        var clock = new Clock();
        string id;
        void Run(VirtualRide ride, int seconds)
        {
            for (int i = 0; i < seconds * 5; i++) { clock.Step(200); ride.Tick(); }
        }
        using (var store = new RideStore(folder))
        {
            var ride = new VirtualRide(store, clock);
            ride.Tick();
            ride.Resume();
            Run(ride, 1200);
            ride.SetTarget(TrainerMode.GradePercent, 2);
            Run(ride, 1200);
            ride.Pause();
            Run(ride, 60);
            Assert.Equal(2400, ride.View.Seconds);
            id = store.OpenRide()!.Id;
        }
        clock.Step(90000);
        using (var store = new RideStore(folder))
        {
            var ride = new VirtualRide(store, clock);
            Assert.False(ride.View.Riding);
            Assert.Equal(id, store.OpenRide()!.Id);
            ride.Tick();
            ride.SetTarget(TrainerMode.ResistancePercent, 10);
            ride.Resume();
            Run(ride, 1200);
            Assert.Equal(3600, ride.View.Seconds);
            ride.Finish();
            Assert.Null(store.OpenRide());
        }
        using var db = new SqliteConnection(new SqliteConnectionStringBuilder
        { DataSource = Path.Combine(folder,"activities.sqlite3"), Pooling = false }.ToString());
        db.Open();
        using var cmd = db.CreateCommand();
        cmd.CommandText = "SELECT count(*), count(DISTINCT mode), count(DISTINCT ride_id), max(utc_ms)-min(utc_ms) FROM sample WHERE source='Virtual'";
        using var result = cmd.ExecuteReader();
        Assert.True(result.Read());
        Assert.Equal(3600, result.GetInt32(0));
        Assert.Equal(3, result.GetInt32(1));
        Assert.Equal(1, result.GetInt32(2));
        Assert.Equal(3749000, result.GetInt64(3));
    }

    [Fact]
    public void DuplicateSampleClosedRideAndSecondWriterAreRejected()
    {
        using var store = new RideStore(folder);
        Assert.Throws<IOException>(() => new RideStore(folder));
        var utc = DateTimeOffset.UnixEpoch;
        var ride = store.Start(utc);
        bool Append() => store.Append(ride.Id, 1, utc, new(TimeSpan.Zero, 0, null, null, MeasurementSource.Virtual),
            null, TrainerMode.ErgWatts, 0);
        Assert.True(Append());
        Assert.False(Append());
        store.Finish(ride.Id, utc);
        Assert.False(Append());
        Assert.NotEqual(ride.Id, store.Start(utc).Id);
    }

    [Fact]
    public void ProfileIsExplicitAndSurvivesReopeningAndInvalidEdits()
    {
        var profile = new AthleteProfile(174.5, 68.5, "unspecified", 220, 55, 180);
        using (var store = new RideStore(folder))
        {
            Assert.Null(store.LoadProfile());
            store.SaveProfile(profile);
            Assert.Throws<ArgumentException>(() => store.SaveProfile(profile with { MaximumBpm = 50 }));
        }
        using var reopened = new RideStore(folder);
        Assert.Equal(profile, reopened.LoadProfile());
    }

    public void Dispose() => Directory.Delete(folder, recursive: true);
}
