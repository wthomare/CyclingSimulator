using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using System.Diagnostics;

// Exit only a purpose-built test child with a committed WAL, no normal shutdown.
// The child cannot take a user-supplied database path.
internal static class RecoverySweep
{
    internal const int Batches=20;
    private const int Seconds=180,Interrupted=27;
    private static readonly AthleteProfile Rider=new(171,72,"unspecified",223,53,191);
    private static string DirectoryFor(Guid id)=>Path.Combine(Path.GetTempPath(),"cycling-endurance-"+id.ToString("N"));
    private sealed class Clock(int start) : TimeProvider
    {
        public long Now=start;
        public override long TimestampFrequency=>1;
        public override long GetTimestamp()=>Now;
        public override DateTimeOffset GetUtcNow()=>DateTimeOffset.UnixEpoch.AddSeconds(Now);
    }

    internal static async Task<int> Run()
    {
        var key=Guid.NewGuid();
        var dir=DirectoryFor(key);
        if(Directory.Exists(dir)) throw new IOException("Unexpected temporary directory");
        Directory.CreateDirectory(dir);
        File.WriteAllText(Path.Combine(dir,"synthetic"),key.ToString("N"));
        string exe=Path.Combine(AppContext.BaseDirectory,"Endurance.exe");
        for(int batch=0;batch<Batches;batch++)
        {
            using var child=Process.Start(new ProcessStartInfo(exe) {
                UseShellExecute=false,CreateNoWindow=true,
                ArgumentList={"--test-child",key.ToString("N"),batch.ToString()}
            })!;
            await child.WaitForExitAsync().WaitAsync(TimeSpan.FromMinutes(1));
            if(child.ExitCode!=Interrupted) throw new InvalidDataException($"Child {batch} failed ({child.ExitCode})");
            if(!File.Exists(Path.Combine(dir,"activities.sqlite3-wal"))) throw new InvalidDataException("WAL closed");
        }
        using(var db=new RideStore(dir))
        {
            var session=new VirtualRide(db,new Clock(Batches*Seconds));
            Check(db,session,Batches);
            session.Finish();
            if(db.OpenRide()!=null || db.Recent().Single().Seconds!=Seconds*Batches ||
                db.PersonalBests().Single().Source!=MeasurementSource.Virtual)
                throw new InvalidDataException("Missing history");
        }
        Console.WriteLine($"RECOVERIES interruptions={Batches} samples={Seconds*Batches} folder={dir}");
        return 0;
    }

    private static void Check(RideStore db,VirtualRide session,int batch)
    {
        if(db.LoadProfile()!=Rider || session.View.Riding || session.View.Power3s!=null ||
           session.View.Circuit.Speed!=0 || session.View.Seconds!=batch*Seconds ||
           db.OpenRide()?.LastSlot!=batch*Seconds || session.View.Circuit.Path?.Route!=10 ||
           db.Records(MeasurementSource.Virtual).Count!=1)
            throw new InvalidDataException($"Recovery mismatch {batch}");
    }

    internal static int Interrupt(Guid key,int batch)
    {
        string dir=DirectoryFor(key);
        if(File.ReadAllText(Path.Combine(dir,"synthetic"))!=key.ToString("N")) return 2;
        using var store=new RideStore(dir);
        var clock=new Clock(batch*Seconds);
        if(batch==0) store.SaveProfile(Rider);
        var session=new VirtualRide(store,clock);
        if(batch==0) session.SelectRoute(10);
        else Check(store,session,batch);
        session.Tick();
        session.SetTarget(TrainerMode.ErgWatts,280);
        session.Resume();
        for(int s=0;s<Seconds;s++)
        {
            clock.Now++;
            session.Tick();
        }
        if(!session.View.Riding || session.View.Seconds!=(batch+1)*Seconds) return 3;
        Environment.Exit(Interrupted);
        return 4;
    }
}
