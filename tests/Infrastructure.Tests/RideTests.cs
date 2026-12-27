using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Microsoft.Data.Sqlite;
using Xunit;

namespace CyclingSimulator.Tests;

public sealed class RideTests : IDisposable
{
    private readonly string folder = Directory.CreateTempSubdirectory("cycling-ride-").FullName;
    [Theory]
    [InlineData(22,2)]
    [InlineData(20,3)]
    [InlineData(23,3)]
    public void ResumeUrbanLapWithChosenExit(int route,int exit)
    {
        var start=Navigation.Start(route);
        var path=start.Travel(start.Remaining()-75).Select(exit);
        using(var store=new RideStore(folder))
            store.Start(DateTimeOffset.UnixEpoch,initial:new(Path:path));
        using var reopened=new RideStore(folder);
        var ride=new VirtualRide(reopened,new Clock());
        Assert.Equal(path,ride.View.Circuit.Path);
        Assert.False(ride.View.Riding);
    }

    private sealed class Clock : TimeProvider
    {
        private long ticks;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => ticks;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddTicks(ticks);
        public void Step(int milliseconds) => ticks += TimeSpan.FromMilliseconds(milliseconds).Ticks;
    }

    [Fact]
    public async Task ControllerPreservesOrderAndClosesWithAPausedCheckpoint()
    {
        using var store=new RideStore(folder);
        var clock=new Clock();
        var controller=new RideController(clock);
        List<int> executed=[];
        for(int i=0;i<70;i++)
        {
            int id=i;
            controller.Enqueue((_,_)=>executed.Add(id));
        }
        controller.Enqueue((ride,_)=>ride.Resume());
        int turns=0;
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(5));
        await controller.Run(store,MeasurementSource.Virtual,null,view=>
        {
            Assert.Same(view,controller.Snapshot);
            if(++turns==1)
            {
                Assert.Equal(64,executed.Count);
                Assert.Equal(7,controller.Metrics.QueueDepth);
                Assert.False(view.Riding);
            }
            else if(turns==2)
            {
                Assert.True(view.Riding);
                clock.Step(1000);
            }
            else controller.RequestClose();
        },timeout.Token);
        Assert.Equal(Enumerable.Range(0,70),executed);
        Assert.Equal(1,controller.Metrics.Writes);
        Assert.Equal(1000,controller.Metrics.MaxGapMs);
        var resumed=new VirtualRide(store,clock);
        Assert.Equal(1,resumed.View.Seconds);
        Assert.False(resumed.View.Riding);
    }

    [Fact]
    public void CachedCommandsClearNullableSamplesAndSwitchRides()
    {
        using var store=new RideStore(folder);
        var when=DateTimeOffset.UnixEpoch;
        var source=MeasurementSource.Bluetooth;
        var first=store.Start(when,source);
        Assert.True(store.Append(first.Id,1,when,new(default,210,89,32,source),143,TrainerMode.ErgWatts,210,
            new(),new(Metres:17),0,210));
        store.Finish(first.Id,when.AddSeconds(1));
        var second=store.Start(when.AddSeconds(2),source);
        Assert.True(store.Append(second.Id,1,when.AddSeconds(3),new(default,null,null,null,source),null,null,null,
            new(),new(Metres:1)));
        Assert.False(store.Append(second.Id,1,when.AddSeconds(3),new(default,200,80,30,source),120,null,null));
        store.Finish(second.Id,when.AddSeconds(4));
        var last=RideStore.Review(folder,second.Id,default);
        Assert.Null(last.Watts);
        Assert.Null(last.Pulse);
        Assert.Null(last.Cadence);
        Assert.Equal(1,last.Missing);
        Assert.Equal(.001,store.Recent()[0].CircuitKm);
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
