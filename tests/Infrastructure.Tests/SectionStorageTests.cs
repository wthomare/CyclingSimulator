using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Microsoft.Data.Sqlite;
using Xunit;

namespace CyclingSimulator.Tests;

public sealed class SectionStorageTests : IDisposable
{
    private readonly string folder=Directory.CreateTempSubdirectory("timed-ride-").FullName;
    public void Dispose()=>Directory.Delete(folder,true);

    [Fact]
    public void PowerClearsAtPauseAndHistoryShowsActualCourseLength()
    {
        using var store=new RideStore(folder);
        var clock=new Clock();
        var session=new VirtualRide(store,clock);
        void Advance(){ clock.Seconds++; session.Tick(); }
        session.Tick();
        session.Resume();
        Advance(); Advance(); Advance();
        Assert.NotNull(session.View.Power3s);
        session.Pause();
        Assert.Null(session.View.Power3s);
        session.Resume();
        Advance(); Advance();
        Assert.Null(session.View.Power3s);
        var km=session.View.Circuit.Metres/1000;
        session.Finish();
        var summary=Assert.Single(store.Recent());
        Assert.Equal(km,summary.CircuitKm);
        Assert.NotEqual(summary.DistanceKm,summary.CircuitKm);
    }

    [Fact]
    public void PacedRideKeepsKitOnRecoveryWithoutOverwritingSoloTimes()
    {
        using var store=new RideStore(folder);
        var clock=new Clock();
        var session=new VirtualRide(store,clock);
        session.ConfigureBike(BikeKit.Aero,36);
        session.SelectRoute(10);
        session.Tick();
        session.SetTarget(TrainerMode.ErgWatts,250);
        session.Resume();
        session.ConfigureBike(BikeKit.Road,0);
        for(int i=0;i<180;i++) { clock.Seconds++; session.Tick(); }
        var snapshot=session.View.Circuit;
        Assert.True(snapshot.Metres>1250);
        Assert.Equal(BikeKit.Aero,snapshot.Kit);
        Assert.Equal(36,snapshot.PacerKmh);
        var recovered=new VirtualRide(store,clock);
        Assert.Equal(snapshot with { Speed=0,PacerSpeed=0 },recovered.View.Circuit);
        recovered.TurnAround();
        Assert.Equal(3,recovered.View.Circuit.Gap);
        recovered.Finish();
        Assert.Empty(store.Records(MeasurementSource.Virtual));
    }

    private sealed class Clock : TimeProvider
    {
        public int Seconds;
        public override long TimestampFrequency=>1;
        public override long GetTimestamp()=>Seconds;
        public override DateTimeOffset GetUtcNow()=>DateTimeOffset.UnixEpoch.AddSeconds(Seconds);
    }

    private static SavedRide Ride(RideStore store,int watts,int interruption=0)
    {
        var clock=new Clock();
        var session=new VirtualRide(store,clock);
        session.SelectRoute(10);
        session.Tick();
        session.SetTarget(TrainerMode.ErgWatts,watts);
        session.Resume();
        var ride=store.OpenRide()!;
        bool interrupted=false;
        for(int i=0;i<500 && session.View.Circuit.Metres<1250;i++)
        {
            if(!interrupted && session.View.Circuit.Metres>500)
            {
                interrupted=true;
                if(interruption==1) {session.Pause();session.Resume();}
                if(interruption==2)
                {
                    session=new VirtualRide(store,clock);
                    Assert.False(session.View.Riding);
                    session.Tick();
                    session.Resume();
                }
                if(interruption==3) clock.Seconds++;
            }
            clock.Seconds++;
            session.Tick();
        }
        Assert.True(session.View.Circuit.Metres>=1250);
        session.Finish();
        return ride;
    }

    [Fact]
    public void ReopenRetainsTheRecordAndPreviousComparison()
    {
        string a,b;
        using(var store=new RideStore(folder))
        {
            a=Ride(store,175).Id;
            b=Ride(store,280).Id;
        }
        using var reopened=new RideStore(folder);
        var pb=Assert.Single(reopened.Records(MeasurementSource.Virtual));
        Assert.Empty(reopened.Records(MeasurementSource.Bluetooth));
        var first=Assert.Single(RideStore.Review(folder,a,default).Results);
        var second=Assert.Single(RideStore.Review(folder,b,default).Results);
        Assert.Null(first.Previous);
        Assert.Equal(first.Seconds,second.Previous);
        Assert.True(first.Seconds>second.Seconds);
        Assert.Equal(pb.Seconds,second.Seconds);
        var summary=Assert.Single(reopened.PersonalBests());
        Assert.Equal(MeasurementSource.Virtual,summary.Source);
        Assert.Equal(2,summary.Attempts);
        Assert.Equal(second.Seconds,summary.BestSeconds);
        Assert.Equal(second.Watts,summary.BestWatts);
        Ride(reopened,190);
        var slower=Assert.Single(reopened.PersonalBests());
        Assert.Equal(3,slower.Attempts);
        Assert.True(slower.LatestSeconds>slower.BestSeconds);
        Assert.Equal(summary.BestSeconds,slower.BestSeconds);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void KeepTheRideButDiscardInterruptedEffort(int reason)
    {
        using var store=new RideStore(folder);
        string id=Ride(store,175,reason).Id;
        Assert.Empty(store.Records(MeasurementSource.Virtual));
        Assert.Empty(store.PersonalBests());
        Assert.Empty(RideStore.Review(folder,id,default).Results);
        Assert.Single(store.Recent());
    }

    [Fact]
    public void InvalidResultRollsBackTheEntireSample()
    {
        using var store=new RideStore(folder);
        var utc=DateTimeOffset.UnixEpoch;
        var ride=store.Start(utc);
        var sample=new TrainerSample(default,175,80,21,MeasurementSource.Virtual);
        bool Insert(Passage result)=>store.Append(ride.Id,1,utc,sample,null,null,null,circuit:new(),passage:result);
        Assert.Throws<InvalidDataException>(()=>Insert(new(0,[3,2],150)));
        Assert.Equal(0,store.OpenRide()!.Samples);
        var valid=new Passage(0,Enumerable.Range(1,16).Select(n=>2d*n).ToArray(),210);
        Assert.True(Insert(valid));
        Assert.False(Insert(valid));
        Assert.Single(store.Records(MeasurementSource.Virtual));
    }

    [Fact]
    public void DamagedPacingSamplesFallBackWithoutTouchingTheHistory()
    {
        double first;
        using(var seed=new RideStore(folder))
        {
            Ride(seed,175);
            first=Assert.Single(seed.Records(MeasurementSource.Virtual)).Seconds;
            Ride(seed,260);
        }
        using(var db=new SqliteConnection($"Data Source={Path.Combine(folder,"activities.sqlite3")};Pooling=False"))
        {
            db.Open();
            using var cmd=db.CreateCommand();
            cmd.CommandText="UPDATE section_result SET marks='[' WHERE sequence=(SELECT max(sequence) FROM section_result)";
            cmd.ExecuteNonQuery();
        }
        using var store=new RideStore(folder);
        Assert.Equal(first,Assert.Single(store.Records(MeasurementSource.Virtual)).Seconds);
        Assert.Equal(2,Assert.Single(store.PersonalBests()).Attempts);
        Assert.Equal(2,store.Recent().Count);
    }

    [Fact]
    public void FailedMigrationRollsBackAndKeepsTheOriginalRide()
    {
        using(var seed=new RideStore(folder)) Ride(seed,180);
        string connection=$"Data Source={Path.Combine(folder,"activities.sqlite3")};Pooling=False";
        using(var db=new SqliteConnection(connection))
        {
            db.Open();
            using var cmd=db.CreateCommand();
            // Simulate an interrupted third-party schema change. CREATE TABLE must fail closed.
            cmd.CommandText="PRAGMA user_version=4";
            cmd.ExecuteNonQuery();
        }
        Assert.Throws<SqliteException>(()=>new RideStore(folder));
        using var original=new SqliteConnection(connection);
        original.Open();
        using var query=original.CreateCommand();
        query.CommandText="PRAGMA user_version";
        Assert.Equal(4L,query.ExecuteScalar());
        query.CommandText="SELECT count(*) FROM section_result";
        Assert.Equal(1L,query.ExecuteScalar());
        Assert.Single(Directory.GetFiles(folder,"activities-before-v5-*.sqlite3"));
    }

    [Fact]
    public void BackupContainsTheUnmodifiedV4Checkpoint()
    {
        string id;
        using(var seed=new RideStore(folder)) id=seed.Start(DateTimeOffset.UnixEpoch,initial:new(420)).Id;
        using(var db=new SqliteConnection($"Data Source={Path.Combine(folder,"activities.sqlite3")};Pooling=False"))
        {
            db.Open();
            using var cmd=db.CreateCommand();
            cmd.CommandText="DROP TABLE section_result; PRAGMA user_version=4;";
            cmd.ExecuteNonQuery();
        }
        using(var upgraded=new RideStore(folder)) Assert.Equal(420,upgraded.LoadTraining(id).Position.Metres);
        using var reopened=new RideStore(folder);
        Assert.Equal(id,reopened.OpenRide()!.Id);
        string file=Assert.Single(Directory.GetFiles(folder,"activities-before-v5-*.sqlite3"));
        using var copy=new SqliteConnection($"Data Source={file};Mode=ReadOnly;Pooling=False");
        copy.Open();
        using var sql=copy.CreateCommand();
        sql.CommandText="PRAGMA user_version";
        Assert.Equal(4L,sql.ExecuteScalar());
        sql.CommandText="SELECT id FROM ride WHERE finished_utc IS NULL";
        Assert.Equal(id,sql.ExecuteScalar());
    }
}
