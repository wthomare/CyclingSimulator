using CyclingSimulator.Core;
using System.Diagnostics;

// Deterministic accelerated outings. Keep one core busy without touching the
// native BLE transport, renderer, application database or user profile.
internal static class ForecastSweep
{
    internal static int Run()
    {
        int cases=0,errors=0;
        long seconds=0;
        double total=0,peak=0,worstMs=0,sum=0;
        var timer=Stopwatch.StartNew();
        foreach(var (w,kg,cm) in new[]{(160,75,175),(290,85,191),(120,60,158),(220,105,182),(350,64,174)})
        for(int route=0;route<RoadBook.Routes.Count;route++)
        for(int order=0;order<4;order++)
        {
            var path=Navigation.Start(route);
            for(int i=0;i<4;i++) path=path.AppendPass(8+(order+i)%4);
            var mark=Stopwatch.GetTimestamp();
            var prediction=Expedition.Estimate(path,w,kg,cm);
            double ms=Stopwatch.GetElapsedTime(mark).TotalMilliseconds;
            var state=new CircuitPosition(Path:path);
            int t=0;
            while(state.Metres<prediction.Metres && t<172800)
            {
                var old=state;
                state=state.Advance(w,kg,cm);
                if(state.Metres<old.Metres || state.Ascent<old.Ascent || !double.IsFinite(state.Metres+state.Ascent+state.Speed) ||
                    state.Speed<0 || state.Speed>60 || state.Path==null)
                    throw new InvalidDataException($"Invalid motion {route} {order} {w} {t}");
                t++;
            }
            double delta=Math.Abs(prediction.Duration.TotalSeconds-t)/t;
            bool ok=delta<=.01 && t<172800 && state.Path?.Goal==null;
            Console.WriteLine($"CASE {route} {order} {w} {kg} {cm} km={prediction.Metres/1000:F3} seconds={t} predicted={prediction.Duration.TotalSeconds:F2} deltaPct={100*delta:F4} cpuMs={ms:F2} ok={ok}");
            if(!ok) errors++;
            cases++;
            total+=prediction.Metres;
            seconds+=t;
            peak=Math.Max(peak,delta);
            worstMs=Math.Max(worstMs,ms);
            sum+=delta;
        }
        Console.WriteLine($"SWEEP cases={cases} errors={errors} kilometres={total/1000:F2} hours={seconds/3600.0:F2} meanPct={100*sum/cases:F4} worstPct={100*peak:F4} maxEstimateMs={worstMs:F2} wallSeconds={timer.Elapsed.TotalSeconds:F1}");
        return errors==0 ? 0 : 1;
    }
}
