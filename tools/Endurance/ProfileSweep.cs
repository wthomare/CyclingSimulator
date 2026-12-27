using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Microsoft.Data.Sqlite;
using System.Diagnostics;

// Local CPU and managed allocations only, with an isolated, synthetic database.
internal static class ProfileSweep
{
    private static void Measure(string name,Func<double> compute)
    {
        double expected=compute();
        double[] times=new double[7];
        long[] bytes=new long[times.Length];
        for(int i=0;i<times.Length;i++)
        {
            long before=GC.GetAllocatedBytesForCurrentThread();
            long start=Stopwatch.GetTimestamp();
            double result=compute();
            times[i]=Stopwatch.GetElapsedTime(start).TotalMilliseconds;
            bytes[i]=GC.GetAllocatedBytesForCurrentThread()-before;
            if(!double.IsFinite(result) || result!=expected) throw new InvalidDataException(name);
        }
        Array.Sort(times);
        Array.Sort(bytes);
        Console.WriteLine($"{name} median_ms={times[3]:F2} managed_bytes={bytes[3]} check={expected:R}");
    }

    internal static int Run()
    {
        Measure("routes",()=>{
            double sum=0;
            for(int i=0;i<RoadBook.Routes.Count;i++)
            {
                var route=Navigation.Start(i).AppendPass(8+i%4);
                var estimate=Expedition.Estimate(route,245,75);
                sum+=estimate.Duration.TotalSeconds;
            }
            return sum;
        });
        Measure("ride",()=>{
            double sum=0;
            for(int route=0;route<RoadBook.Routes.Count;route++)
            {
                var bike=new CircuitPosition(Path:Navigation.Start(route));
                for(int s=0;s<1800;s++) bike=bike.Advance(245,75,175);
                sum+=bike.Metres+bike.Ascent;
            }
            return sum;
        });
        var dir=Directory.CreateTempSubdirectory("cycling-profile-");
        try
        {
            using(var store=new RideStore(dir.FullName))
            {
                using var db=new SqliteConnection(new SqliteConnectionStringBuilder {
                    DataSource=Path.Combine(dir.FullName,"activities.sqlite3"),Pooling=false }.ToString());
                db.Open();
                using var insert=db.CreateCommand();
                insert.CommandText="""
                    WITH RECURSIVE ticks(n) AS (SELECT 1 UNION ALL SELECT n+1 FROM ticks WHERE n<3600)
                    INSERT INTO sample(ride_id,slot,utc_ms,watts,bpm,source,mode,target)
                    SELECT $id,n,n*1000,190+n%21,132,'Bluetooth','ErgWatts',200 FROM ticks
                    """;
                var id=insert.Parameters.Add("$id",SqliteType.Text);
                for(int day=0;day<30;day++)
                {
                    var date=DateTimeOffset.UnixEpoch.AddDays(day);
                    var ride=store.Start(date,MeasurementSource.Bluetooth);
                    id.Value=ride.Id;
                    insert.ExecuteNonQuery();
                    store.Finish(ride.Id,date.AddHours(1));
                }
            }
            Measure("history",()=>RideStore.Performance(dir.FullName,null,default)
                .Sum(a=>a.Results.Quality.ErgSeconds+a.Results.Normalized!.Value));
            var cache=new PerformanceCache(dir.FullName,null);
            Measure("history_cached",()=>RideStore.ReadPerformance(dir.FullName,null,default,cache).Activities
                .Sum(a=>a.Results.Quality.ErgSeconds+a.Results.Normalized!.Value));
        }
        finally { dir.Delete(true); }
        return 0;
    }
}
