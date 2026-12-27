using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using System.Diagnostics;
using System.Globalization;

// Run in an isolated folder. No app data, network requests or Bluetooth adapters.
CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
if(args is ["--four-hours"]) return LongRide.Run();
if(args is ["--profile"]) return ProfileSweep.Run();
if(args is ["--forecast"]) return ForecastSweep.Run();
if(args is ["--control"]) return await ControlSweep.Run();
if(args is ["--audit",var path]) return RideAudit.Run(path);
if(args is ["--upgrade-copy",var source]) return UpgradeCheck.Run(source);
if(args is ["--recoveries"]) return await RecoverySweep.Run();
if(args is ["--test-child",var name,var batch] && Guid.TryParseExact(name,"N",out var key) &&
    int.TryParse(batch,out int step) && step is >=0 and <RecoverySweep.Batches)
    return RecoverySweep.Interrupt(key,step);
if(args.Length!=2 || !int.TryParse(args[0],out int seconds) || seconds is <1 or >86400 ||
    !int.TryParse(args[1],out int route) || route<0 || route>=RoadBook.Routes.Count)
{
    Console.Error.WriteLine("Usage: Endurance <wall-clock seconds 1..86400> <zero-based route> | --four-hours | --profile | --forecast | --control | --recoveries | --audit <test-folder> | --upgrade-copy <v4-test-folder>");
    return 2;
}
string dir=Directory.CreateTempSubdirectory("cycling-endurance-").FullName;
Console.WriteLine($"ENDURANCE {DateTime.UtcNow:O} {dir} route={route} seconds={seconds}");
using var store=new RideStore(dir);
var session=new VirtualRide(store,TimeProvider.System);
session.SelectRoute(route);
session.Tick();
session.SetTarget(TrainerMode.ErgWatts,250);
session.Resume();
var t=Stopwatch.StartNew();
long last=0;
double metres=0,maxMs=0,worst=0;
int nextReport=60,checkpoint=1800,transitions=0;
var previous=session.View.Circuit.Path!.Value.Link;
while(t.Elapsed.TotalSeconds<seconds && !File.Exists(Path.Combine(dir,"stop")))
{
    var mark=Stopwatch.GetTimestamp();
    session.Tick();
    var view=session.View;
    var state=view.Circuit;
    if(!view.Riding || view.Source!=MeasurementSource.Virtual || state.Path is null ||
        !double.IsFinite(state.Metres+state.Speed+state.Ascent) || state.Metres<metres ||
        state.Speed<0 || view.Seconds<last || view.Seconds>last+1)
        throw new InvalidDataException($"Invalid sample {view.Seconds} after {last} at {t.Elapsed}.");
    maxMs=Math.Max(maxMs,Stopwatch.GetElapsedTime(mark).TotalMilliseconds);
    if(view.Seconds!=last)
    {
        if(previous!=state.Path.Value.Link) transitions++;
        previous=state.Path.Value.Link;
        last=view.Seconds;
        metres=state.Metres;
        if(last%120==0) session.SetTarget(TrainerMode.ErgWatts,(last/120%3) switch {0=>285,1=>220,_=>320});
        if(last==checkpoint)
        {
            session.Pause();
            var resumed=new VirtualRide(store,TimeProvider.System);
            var recovered=resumed.View;
            if(recovered.Riding || recovered.Seconds!=last || recovered.Circuit.Path!=state.Path ||
                recovered.Circuit.Metres!=metres) throw new InvalidDataException("Checkpoint differs");
            session=resumed;
            session.Tick();
            session.SetTarget(TrainerMode.ErgWatts,250);
            session.Resume();
            checkpoint+=1800;
            Console.WriteLine($"RECOVERED {last}");
        }
        if(last>=nextReport)
        {
            worst=Math.Max(worst,maxMs);
            Console.WriteLine($"SAMPLE {t.Elapsed.TotalSeconds:F2} {last} {metres:F1} {state.Ascent:F1} {previous} {maxMs:F2} {Environment.WorkingSet/1048576}");
            nextReport+=60;
            maxMs=0;
        }
    }
    await Task.Delay(50);
}
var saved=store.OpenRide();
if(saved is null || last!=saved.Samples || saved.Source!=MeasurementSource.Virtual)
    throw new InvalidDataException("Sample count differs from SQLite");
session.Finish();
var summary=store.Recent().Single();
if(store.OpenRide()!=null || summary.Seconds!=last || summary.CircuitKm!=metres/1000)
    throw new InvalidDataException("Ride summary inconsistent");
var review=RideStore.Review(dir,saved.Id,CancellationToken.None);
var records=store.Records(MeasurementSource.Virtual);
if(review.Active!=last || review.Missing!=0 || records.Any(p=>!p.Valid()) ||
    store.Records(MeasurementSource.Bluetooth).Count!=0)
    throw new InvalidDataException("Incomplete review or conflicting record source");
Console.WriteLine($"REVIEW results={review.Results.Length} best={records.Count} missing={review.Missing}");
Console.WriteLine($"COMPLETE {DateTime.UtcNow:O} elapsed={t.Elapsed.TotalSeconds:F2} samples={last} lastSlot={saved.LastSlot} distance={metres:F1} changes={transitions} maxTickMs={Math.Max(worst,maxMs):F2}");
return 0;
