using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Xunit;

namespace CyclingSimulator.Tests;

public class LinkLossTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task DisconnectAtFirstLoadedStepLeavesVirtualTrainerSuspended(bool stopAcknowledged)
    {
        var trainer = new VirtualTrainer(TimeProvider.System);
        trainer.Connect();
        trainer.Tick();
        Assert.True(trainer.TryResume());
        var log = new List<string>();
        var guard = new FtmsLinkGuard(log.Add);
        guard.Observe(trainer.Latest!);
        var writes = new List<byte>();
        int dwell = 0;
        using var cts = new CancellationTokenSource();
        Task Send(byte[] packet, CancellationToken token) => guard.BeginWrite(packet[0] == 8, () =>
        {
            writes.Add(packet[0]);
            if (packet[0] == 5) Assert.True(trainer.TrySetTarget(TrainerMode.ErgWatts, packet[1]));
            if (packet[0] == 8 && !stopAcknowledged) throw new IOException();
            return Task.CompletedTask;
        });
        Task Hold(CancellationToken token)
        {
            if (++dwell == 2)
            {
                trainer.Disconnect();
                guard.Interrupt(FtmsInterruption.LinkLost);
                cts.Cancel();
            }
            return Task.CompletedTask;
        }
        var error = await Record.ExceptionAsync(() => FtmsSequence.RunAsync(new([5,0,0],[5,1,0],[5,2,0]),
            Send, () => guard.Cause is null, Hold, cts.Token));
        if (stopAcknowledged) Assert.IsAssignableFrom<OperationCanceledException>(error);
        else Assert.Contains("NON confirmé", error!.Message);
        trainer.Connect();
        trainer.Tick();
        guard.Observe(trainer.Latest!);
        Assert.True(guard.RadioLossObserved);
        Assert.False(guard.Fresh(trainer.Latest!.ReceivedAt));
        Assert.Throws<OperationCanceledException>(() => guard.BeginWrite(false, () => 1));
        Assert.False(trainer.TrySetTarget(TrainerMode.ErgWatts, 1));
        Assert.Equal(ControlState.Suspended, trainer.State);
        Assert.Equal(new byte[] {0,5,7,5,8}, writes);
        Assert.Contains(log, s => s.Contains("Dernière mesure"));
    }

    [Fact]
    public void StaleDataAndRadioLossAreSeparateEvidence()
    {
        var guard = new FtmsLinkGuard(_ => {});
        guard.Observe(new(TimeSpan.Zero, 75, 70, 18, MeasurementSource.Virtual));
        Assert.False(guard.Fresh(TimeSpan.FromSeconds(3)));
        Assert.True(guard.Interrupt(FtmsInterruption.StaleCadence));
        Assert.False(guard.RadioLossObserved);
        Assert.False(guard.Interrupt(FtmsInterruption.LinkLost));
        Assert.True(guard.RadioLossObserved);
    }
}
