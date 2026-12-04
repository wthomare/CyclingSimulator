using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Xunit;

namespace CyclingSimulator.Tests;
public class VirtualTests
{
    private sealed class Clock : TimeProvider
    {
        private long ticks;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => ticks;
        public void Advance(int ms) => ticks += TimeSpan.FromMilliseconds(ms).Ticks;
    }

    [Theory]
    [InlineData(TrainerMode.ErgWatts, 350)]
    [InlineData(TrainerMode.GradePercent, 8)]
    [InlineData(TrainerMode.ResistancePercent, 100)]
    public void ClampsAndSlewsIndependentlyOfRendering(TrainerMode mode, double maximum)
    {
        var clock = new Clock();
        var trainer = new VirtualTrainer(clock);
        trainer.Connect();
        Assert.False(trainer.TryResume());
        trainer.Tick();
        Assert.True(trainer.TryResume());
        Assert.True(trainer.TrySetTarget(mode, 10000));
        Assert.False(trainer.TrySetTarget(mode, double.NaN));
        clock.Advance(200);
        trainer.Tick();
        Assert.InRange(trainer.AppliedTarget, 0.1, 4);
        for (int i = 0; i < 18000; i++) { clock.Advance(200); trainer.Tick(); }
        Assert.Equal(maximum, trainer.AppliedTarget);
        Assert.Equal(MeasurementSource.Virtual, trainer.Latest!.Source);
        trainer.Pause();
        Assert.Equal(0, trainer.AppliedTarget);
        Assert.False(trainer.TrySetTarget(mode, 10));
    }

    [Fact]
    public void MissingDataAndReconnectNeverReplayATarget()
    {
        var clock = new Clock();
        var trainer = new VirtualTrainer(clock, gradeSupported: false);
        trainer.Connect(); trainer.Tick();
        Assert.True(trainer.TryResume());
        Assert.False(trainer.TrySetTarget(TrainerMode.GradePercent, 3));
        Assert.True(trainer.TrySetTarget(TrainerMode.ErgWatts, 100));
        clock.Advance(250); trainer.Tick();
        var beforeLoss = trainer.Latest;
        trainer.SetConditions(dropNotifications: true);
        clock.Advance(2001); trainer.Tick();
        Assert.Same(beforeLoss, trainer.Latest);
        Assert.Equal(ControlState.Suspended, trainer.State);
        Assert.False(trainer.TryResume());
        trainer.Disconnect();
        Assert.Null(trainer.Latest);
        trainer.Connect();
        trainer.SetConditions(); trainer.Tick();
        Assert.Equal(ControlState.Suspended, trainer.State);
        Assert.True(trainer.TryResume());
        clock.Advance(250); trainer.Tick();
        Assert.Equal(0, trainer.AppliedTarget);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(30, false)]
    [InlineData(90, true)]
    public void LowCadenceOrRefusalReleasesLoad(int cadence, bool reject)
    {
        var c = new Clock();
        var t = new VirtualTrainer(c);
        t.Connect(); t.Tick(); t.TryResume(); t.TrySetTarget(TrainerMode.ErgWatts, 100);
        c.Advance(250); t.Tick();
        t.SetConditions(cadence, refuseCommands: reject);
        c.Advance(250); t.Tick();
        Assert.Equal(ControlState.Suspended, t.State);
        Assert.Equal(0, t.AppliedTarget);
        if (cadence == 0) Assert.Equal(0, t.Latest!.Watts);
    }

    [Fact]
    public void HeartRateLossIsIndependent()
    {
        var c = new Clock();
        var hr = new VirtualHeartRateSensor(c);
        hr.Tick(); var first = hr.Latest;
        Assert.Equal(110, first!.Bpm);
        c.Advance(1000); hr.Tick(dropNotification: true);
        Assert.Same(first, hr.Latest);
        hr.Tick(connected: false);
        Assert.Null(hr.Latest);
        hr.Tick(); Assert.Equal(111, hr.Latest!.Bpm);
    }
}
