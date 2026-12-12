using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Xunit;

namespace CyclingSimulator.Tests;

public sealed class AtlasRideTests
{
    private sealed class Clock : TimeProvider
    {
        public long Millis;
        public override long TimestampFrequency=>1000;
        public override long GetTimestamp()=>Millis;
        public override DateTimeOffset GetUtcNow()=>DateTimeOffset.UnixEpoch.AddYears(55).AddMilliseconds(Millis);
    }

    [Fact]
    public void RouteChoiceAndReverseSurviveReopenInTheSameWorkout()
    {
        string folder=Directory.CreateTempSubdirectory("atlas-").FullName;
        try
        {
            var clock=new Clock();
            string id;
            CircuitPosition position;
            using(var store=new RideStore(folder))
            {
                var ride=new VirtualRide(store,clock);
                ride.SelectRoute(2);
                ride.Choose(TrainingPlan.Example(200));
                ride.Tick();
                ride.Resume();
                ride.SelectRoute(9);
                var nav=ride.View.Circuit.Path!.Value;
                Assert.Equal(2,nav.Route);
                ride.ChooseExit(nav.Way(),2);
                id=store.OpenRide()!.Id;
                Assert.Equal(2,store.LoadTraining(id).Position.Path!.Value.Choice);
                Assert.True(ride.View.WorkoutErg);
                for(int i=0;i<180;i++) { clock.Millis+=200; ride.Tick(); }
                Assert.Equal(8,ride.View.Circuit.Path!.Value.Link);
                ride.TurnAround();
                position=ride.View.Circuit;
                Assert.Equal(-1,position.Path!.Value.Sign);
                Assert.Equal(36,ride.View.Training.Progress);
                Assert.True(ride.View.WorkoutErg);
                Assert.Equal(0,position.Speed);
            }
            using var reopened=new RideStore(folder);
            var resumed=new VirtualRide(reopened,clock);
            Assert.Equal(position,resumed.View.Circuit);
            Assert.False(resumed.View.Riding);
            Assert.Equal(36,resumed.View.Training.Progress);
            Assert.Equal(id,reopened.OpenRide()!.Id);
            resumed.Finish();
            Assert.Contains("Ressacs",Assert.Single(reopened.Finished()).Caption);
            reopened.Queue(id);
            Assert.NotNull(reopened.NextTransfer(clock.GetUtcNow()));
        }
        finally { Directory.Delete(folder,true); }
    }

    [Fact]
    public void ChangedSummitIsSavedImmediatelyAndResumesPaused()
    {
        string folder=Directory.CreateTempSubdirectory("atlas-").FullName;
        try
        {
            var clock=new Clock();
            string id;
            CircuitPosition position;
            using(var store=new RideStore(folder))
            {
                var ride=new VirtualRide(store,clock);
                ride.SelectRoute(6);
                ride.GuideTo(9);
                ride.Tick();
                ride.Resume();
                id=store.OpenRide()!.Id;
                Assert.Equal(9,store.LoadTraining(id).Position.Path!.Value.Goal);
                for(int i=0;i<50;i++) { clock.Millis+=200; ride.Tick(); }
                ride.GuideTo(11);
                position=ride.View.Circuit;
                Assert.True(position.Metres>0);
                Assert.Equal(11,position.Path!.Value.Goal);
            }
            using var reopened=new RideStore(folder);
            var resumed=new VirtualRide(reopened,clock);
            Assert.False(resumed.View.Riding);
            Assert.Equal(id,reopened.OpenRide()!.Id);
            Assert.Equal(position with { Speed=0 },resumed.View.Circuit);
            resumed.TurnAround();
            Assert.Null(reopened.LoadTraining(id).Position.Path!.Value.Goal);
        }
        finally { Directory.Delete(folder,true); }
    }

    [Fact]
    public void OldCheckpointRemainsOnLegacyRing()
    {
        var old=System.Text.Json.JsonSerializer.Deserialize<CircuitPosition>("""{"Metres":333,"Speed":2,"Ascent":7}""")!;
        Assert.Null(old.Path);
        Assert.Equal(CircuitPosition.Elevation(333),old.Height());
        Assert.Null(old.Advance(120,74,175).Path);
    }
}
