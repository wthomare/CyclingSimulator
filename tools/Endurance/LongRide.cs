using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using System.Diagnostics;

// Four hours of virtual time, actual transactions, no user profile or radio.
internal static class LongRide
{
    private sealed class Clock : TimeProvider
    {
        public long Ticks;
        public override long TimestampFrequency=>5;
        public override long GetTimestamp()=>Ticks;
        public override DateTimeOffset GetUtcNow()=>DateTimeOffset.UnixEpoch.AddSeconds(Ticks/5d);
    }

    public static int Run()
    {
        var folder=Directory.CreateTempSubdirectory("cycling-long-");
        var clock=new Clock();
        double[] durations=new double[14400];
        double distance=0;
        string id="";
        var timer=Stopwatch.StartNew();
        long bytes=GC.GetAllocatedBytesForCurrentThread();
        for(int hour=0;hour<4;hour++)
        {
            using var store=new RideStore(folder.FullName);
            var session=new VirtualRide(store,clock);
            if(hour==0) session.SelectRoute(10);
            else if(session.View.Riding || session.View.Seconds!=hour*3600 || session.View.Circuit.Metres!=distance)
                throw new InvalidDataException("Recovery mismatch");
            session.Tick();
            session.SetTarget(TrainerMode.ErgWatts,230);
            session.Resume();
            for(int i=0;i<18000;i++)
            {
                clock.Ticks++;
                long start=Stopwatch.GetTimestamp();
                session.Tick();
                if(i%5!=4) continue;
                int second=hour*3600+i/5;
                durations[second]=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
                var view=session.View;
                if(!view.Riding || view.Seconds!=second+1 || !double.IsFinite(view.Circuit.Metres) ||
                    view.Circuit.Metres<distance) throw new InvalidDataException($"Invalid second {second+1}");
                distance=view.Circuit.Metres;
            }
            var saved=store.OpenRide()!;
            if(hour==0) id=saved.Id;
            if(saved.Id!=id || saved.Samples!=(hour+1)*3600) throw new InvalidDataException("Sample loss");
            if(hour==3) session.Finish();
            else session.Pause();
        }
        bytes=GC.GetAllocatedBytesForCurrentThread()-bytes;
        Array.Sort(durations);
        using(var verify=new RideStore(folder.FullName))
        {
            var review=RideStore.Review(folder.FullName,id,default);
            if(verify.OpenRide()!=null || review.Active!=14400 || review.Missing!=0 ||
                verify.Recent().Single().CircuitKm!=distance/1000) throw new InvalidDataException("Review mismatch");
        }
        Console.WriteLine($"LONG samples=14400 reopens=3 metres={distance:F2} tick_p95_ms={durations[13679]:F3} tick_p99_ms={durations[14255]:F3} max_ms={durations[^1]:F3} bytes={bytes} elapsed_s={timer.Elapsed.TotalSeconds:F2}");
        folder.Delete(true);
        return 0;
    }
}
