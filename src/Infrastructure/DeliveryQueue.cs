namespace CyclingSimulator.Infrastructure;

public readonly record struct DeliveryChange(string? Destination=null,string? State=null,bool InvalidFit=false);

// Called only on the ride worker, which owns the SQLite writer. A pending
// network task never holds the store or blocks a sensor tick.
public sealed class DeliveryQueue(RideStore store,
    Func<Transfer,long,CancellationToken,Task<UploadResult>> sendStrava,
    Func<Transfer,string,CancellationToken,Task<UploadResult>> sendTredict)
{
    private sealed record Pending(string Id,int Attempts,bool Strava,Task<UploadResult> Response);
    private Pending? pending;
    private DateTimeOffset check;
    private bool preferStrava;

    public DeliveryChange? Poll(DateTimeOffset now,bool allowStart,long athlete,string? token,CancellationToken cancel)
    {
        if(pending is {} job)
        {
            if(!job.Response.IsCompleted) return null;
            UploadResult result;
            try { result=job.Response.GetAwaiter().GetResult(); }
            catch(Exception) { result=new("Réponse à vérifier"); }
            double seconds=result.RetryAfter?.TotalSeconds ?? Math.Min(3600,15*Math.Pow(2,Math.Min(8,job.Attempts)));
            var retry=now.AddSeconds(Math.Clamp(seconds,2,86400));
            if(job.Strava) store.SetStrava(job.Id,result,retry);
            else store.SetTransfer(job.Id,result,retry);
            pending=null;
            return new DeliveryChange(job.Strava ? "Strava" : "Tredict",result.State);
        }
        if(!allowStart || cancel.IsCancellationRequested || now<check) return null;
        check=now.AddSeconds(3);
        for(int i=0;i<2;i++)
        {
            bool strava=i==0 ? preferStrava : !preferStrava;
            if(strava ? athlete<=0 : token==null) continue;
            Transfer? next;
            try { next=strava ? store.ClaimStrava(athlete,now) : store.ClaimTredict(now); }
            catch(InvalidDataException) when(strava)
            {
                preferStrava=false;
                return new DeliveryChange(InvalidFit:true);
            }
            if(next is null) continue;
            preferStrava=!strava;
            Task<UploadResult> response;
            try { response=strava ? sendStrava(next,athlete,cancel) : sendTredict(next,token!,cancel); }
            catch(Exception e) { response=Task.FromException<UploadResult>(e); }
            pending=new(next.Id,next.Attempts,strava,response);
            return new DeliveryChange();
        }
        return null;
    }
}
