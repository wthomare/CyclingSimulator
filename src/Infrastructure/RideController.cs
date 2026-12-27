using System.Collections.Concurrent;
using CyclingSimulator.Core;

namespace CyclingSimulator.Infrastructure;

public sealed record RideMetrics(double GapMs,double MaxGapMs,double WriteMs,double MaxWriteMs,
    int QueueDepth,long Writes);

// Single consumer of UI commands and owner of the 5 Hz recording clock.
// The store and optional road motor are scoped by the caller to this run.
public sealed class RideController(TimeProvider clock)
{
    private readonly ConcurrentQueue<Action<RideSession,RideStore>> commands=new();
    private RideView? snapshot;
    private RideMetrics metrics=new(0,0,0,0,0,0);
    private volatile bool closing;
    public RideView? Snapshot=>Volatile.Read(ref snapshot);
    public RideMetrics Metrics=>Volatile.Read(ref metrics);
    public bool Closing=>closing;
    public void RequestClose()=>closing=true;

    public void Enqueue(Action<RideSession,RideStore> command)
    {
        if(!closing) commands.Enqueue(command);
    }

    public async Task Run(RideStore store,MeasurementSource source,IRoadMotor? motor,
        Action<RideView> afterTick,CancellationToken cancel)
    {
        var session=new RideSession(store,clock,source,motor);
        using var timer=new PeriodicTimer(TimeSpan.FromMilliseconds(200),clock);
        long? previous=null;
        double maxGap=0,maxWrite=0;
        try
        {
            do
            {
                if(closing || cancel.IsCancellationRequested) break;
                long now=clock.GetTimestamp();
                double gap=previous.HasValue ? clock.GetElapsedTime(previous.Value,now).TotalMilliseconds : 0;
                previous=now;
                session.Tick();
                // A producer cannot starve the next heartbeat with a burst of UI changes.
                for(int i=0;i<64 && !closing && commands.TryDequeue(out var command);i++)
                    command(session,store);
                if(closing || cancel.IsCancellationRequested) break;
                var view=session.View;
                Volatile.Write(ref snapshot,view);
                maxGap=Math.Max(maxGap,gap);
                maxWrite=Math.Max(maxWrite,store.LastWriteMs);
                Volatile.Write(ref metrics,new(gap,maxGap,store.LastWriteMs,maxWrite,commands.Count,store.Writes));
                afterTick(view);
            } while(await timer.WaitForNextTickAsync(cancel).ConfigureAwait(false));
        }
        finally
        {
            session.Pause();
            await session.StandDown().ConfigureAwait(false);
        }
    }
}
