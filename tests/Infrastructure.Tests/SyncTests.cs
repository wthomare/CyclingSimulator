using System.Net;
using System.Web;
using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Xunit;

namespace CyclingSimulator.Tests;

public sealed class SyncTests
{
    private sealed class Handler(Func<HttpRequestMessage,Task<HttpResponseMessage>> send):HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken cancel)=>send(req);
    }

    [Fact]
    public async Task BrowserCallbackRequiresExactStateAndScopeAndRefreshRotates()
    {
        Assert.Null(Strava.ReadCode("/callback?state=wrong&code=test&scope=activity:write","right"));
        Assert.Null(Strava.ReadCode("/other?state=right&code=test&scope=activity:write","right"));
        Assert.Throws<InvalidDataException>(()=>Strava.ReadCode("/callback?state=right&code=test&scope=read","right"));
        Assert.Throws<InvalidDataException>(()=>Strava.AuthorizeUrl("1&foo=evil",1337,"abc"));
        Assert.Null(Strava.ActivityUrl("3/../test"));
        int exchanges=0;
        using var http=new HttpClient(new Handler(async req=>{
            Assert.Equal("https://www.strava.com/oauth/token",req.RequestUri!.AbsoluteUri);
            string body=await req.Content!.ReadAsStringAsync();
            Assert.Contains(++exchanges==1 ? "code=accepted" : "refresh_token=first",body);
            string json=exchanges==1 ?
                """{"athlete":{"id":55},"expires_at":4102444800,"refresh_token":"first","access_token":"one"}""" :
                """{"expires_at":4102444800,"refresh_token":"next","access_token":"two"}""";
            return new(HttpStatusCode.OK){Content=new StringContent(json)};
        }));
        using var browser=new HttpClient(new HttpClientHandler{UseProxy=false});
        var api=new Strava(http);
        using var timeout=new CancellationTokenSource(TimeSpan.FromSeconds(8));
        Task? callback=null;
        var account=await api.Connect("123","dummy",url=>{
            Assert.DoesNotContain("dummy",url);
            var query=HttpUtility.ParseQueryString(new Uri(url).Query);
            string redirect=query["redirect_uri"]!;
            Assert.StartsWith("http://127.0.0.1:",redirect);
            Assert.Equal("activity:write",query["scope"]);
            callback=browser.GetStringAsync(redirect+"?code=accepted&scope=read%2Cactivity%3Awrite&state="+query["state"],timeout.Token);
        },timeout.Token);
        await callback!;
        var renewed=await api.Refresh(account,timeout.Token);
        Assert.Equal(55,renewed.Athlete);
        Assert.Equal("next",renewed.Refresh);
        Assert.DoesNotContain("dummy",renewed.ToString());
    }

    private static string Finish(RideStore store,MeasurementSource source)
    {
        var now=DateTimeOffset.UtcNow;
        string id=store.Start(now,source).Id;
        store.Append(id,1,now.AddSeconds(1),new(default,200,80,30,source),130,null,null);
        store.Finish(id,now.AddSeconds(1));
        return id;
    }

    [Fact]
    public async Task TwoDestinationsWithPollAcrossRestartAndNoVirtualAutoUpload()
    {
        string folder=Directory.CreateTempSubdirectory("destinations-").FullName;
        try
        {
            int posts=0;
            using var http=new HttpClient(new Handler(async req=>{
                Assert.Equal("www.strava.com",req.RequestUri!.Host);
                Assert.Equal("Bearer",req.Headers.Authorization!.Scheme);
                if(req.Method==HttpMethod.Post)
                {
                    posts++;
                    Assert.Equal("/api/v3/uploads",req.RequestUri.AbsolutePath);
                    var form=Assert.IsType<MultipartFormDataContent>(req.Content);
                    Assert.Equal("fit",await form.Single(v=>v.Headers.ContentDisposition?.Name=="data_type").ReadAsStringAsync());
                    return new(HttpStatusCode.Created){Content=new StringContent("""{"id_str":"998877665544332211","activity_id":null,"error":null}""")};
                }
                Assert.Equal("/api/v3/uploads/998877665544332211",req.RequestUri.AbsolutePath);
                return new(HttpStatusCode.OK){Content=new StringContent("""{"id_str":"998877665544332211","activity_id":456,"error":null}""")};
            }));
            var api=new Strava(http);
            string id;
            using(var store=new RideStore(folder))
            {
                Finish(store,MeasurementSource.Bluetooth);
                Assert.Null(store.ClaimStrava(12,DateTimeOffset.UtcNow));
                store.SetAutoOwner(12);
                string simulation=Finish(store,MeasurementSource.Virtual);
                Assert.Throws<InvalidDataException>(()=>store.QueueStrava(simulation,12));
                Assert.Null(store.ClaimStrava(12,DateTimeOffset.UtcNow));
                id=Finish(store,MeasurementSource.Bluetooth);
                store.Queue(id);
                Assert.Null(store.ClaimStrava(11,DateTimeOffset.UtcNow));
                var job=store.ClaimStrava(12,DateTimeOffset.UtcNow)!;
                Assert.Equal(store.NextTransfer(DateTimeOffset.UtcNow)!.Fit,job.Fit);
                Assert.Null(store.ClaimStrava(12,DateTimeOffset.UtcNow));
                var response=await api.Send(job,"dummy",default);
                store.SetStrava(id,response,DateTimeOffset.UtcNow);
            }
            using var reopened=new RideStore(folder);
            Assert.Equal(12,reopened.AutoOwner());
            var poll=reopened.ClaimStrava(12,DateTimeOffset.UtcNow)!;
            Assert.Empty(poll.Fit);
            reopened.SetStrava(id,await api.Send(poll,"dummy",default),DateTimeOffset.UtcNow);
            var row=reopened.Finished().Single(r=>r.Id==id);
            Assert.Equal("https://www.strava.com/activities/456",Strava.ActivityUrl(row.StravaId));
            Assert.Equal("En attente",row.Status);
            Assert.Equal("Synchronisée",row.StravaState);
            Assert.Equal(1,posts);
            Assert.Throws<InvalidDataException>(()=>reopened.QueueStrava(id,12,true));
        }
        finally { Directory.Delete(folder,true); }
    }

    [Fact]
    public void CrashBeforeAcknowledgementDoesNotRepeatPost()
    {
        string folder=Directory.CreateTempSubdirectory("interrupted-").FullName;
        try
        {
            string id;
            using(var store=new RideStore(folder))
            {
                id=Finish(store,MeasurementSource.Bluetooth);
                store.QueueStrava(id,88);
                Assert.NotNull(store.ClaimStrava(88,DateTimeOffset.UtcNow));
            }
            using var reopened=new RideStore(folder);
            Assert.Null(reopened.ClaimStrava(88,DateTimeOffset.UtcNow));
            Assert.Throws<InvalidDataException>(()=>reopened.QueueStrava(id,88));
            Assert.Throws<InvalidDataException>(()=>reopened.QueueStrava(id,99,true));
            reopened.QueueStrava(id,88,true);
            Assert.NotNull(reopened.ClaimStrava(88,DateTimeOffset.UtcNow));
        }
        finally { Directory.Delete(folder,true); }
    }

    [Theory]
    [InlineData(0,null,"Réponse à vérifier")]
    [InlineData(0,"99","En attente")]
    [InlineData(503,null,"Réponse à vérifier")]
    [InlineData(401,null,"Autorisation requise")]
    [InlineData(429,null,"En attente")]
    [InlineData(200,null,"Réponse à vérifier")]
    public async Task StravaFailuresDoNotMasqueradeAsSuccess(int status,string? upload,string expected)
    {
        using var http=new HttpClient(new Handler(req=>status==0 ? throw new TaskCanceledException() :
            Task.FromResult(new HttpResponseMessage((HttpStatusCode)status){Content=new StringContent("""{"error":"duplicate"}""")})));
        var result=await new Strava(http).Send(new("local",[1],"Test",null,0,upload),"dummy",default);
        Assert.Equal(expected,result.State);
    }

    [Fact]
    public void StravaFailedProcessingNeedsExplicitVerificationBeforeNewPost()
    {
        string folder=Directory.CreateTempSubdirectory("processing-").FullName;
        try
        {
            using var store=new RideStore(folder);
            string id=Finish(store,MeasurementSource.Bluetooth);
            var now=DateTimeOffset.UtcNow;
            store.QueueStrava(id,12);
            store.SetStrava(id,new("En attente",UploadId:"458"),now);
            store.SetStrava(id,new("Autorisation requise"),now);
            store.QueueStrava(id,12);
            Assert.Equal("458",store.ClaimStrava(12,now)!.UploadId);
            store.SetStrava(id,new("Réponse à vérifier"),now);
            Assert.Throws<InvalidDataException>(()=>store.QueueStrava(id,12));
            store.QueueStrava(id,12,true);
            var job=store.ClaimStrava(12,now)!;
            Assert.Null(job.UploadId);
            Assert.NotEmpty(job.Fit);
        }
        finally { Directory.Delete(folder,true); }
    }

    [Fact]
    public void DeliveriesAlternateWithoutBlockingOrStartingDuringRide()
    {
        var dir=Directory.CreateTempSubdirectory("delivery-poll-");
        try
        {
            using var store=new RideStore(dir.FullName);
            string id=Finish(store,MeasurementSource.Bluetooth);
            store.Queue(id);
            store.QueueStrava(id,12);
            var reply=new TaskCompletionSource<UploadResult>();
            List<string> sent=[];
            var queue=new DeliveryQueue(store,
                (_,owner,_)=>{ sent.Add($"strava-{owner}"); return Task.FromResult(new UploadResult("Synchronisée","S")); },
                (_,_,_)=>{ sent.Add("tredict"); return reply.Task; });
            var now=DateTimeOffset.UtcNow;
            DeliveryChange? Tick(int seconds,bool paused)=>queue.Poll(now.AddSeconds(seconds),paused,12,"test",default);
            Assert.Null(Tick(0,false));
            Assert.Empty(sent);
            Assert.NotNull(Tick(1,true));
            Assert.Null(Tick(10,true));
            Assert.Single(sent);
            reply.SetResult(new("Synchronisée","T"));
            Assert.Equal("Tredict",Tick(11,false)?.Destination);
            Assert.Null(Tick(12,false));
            Assert.Single(sent);
            Assert.NotNull(Tick(13,true));
            Assert.Equal("Strava",Tick(14,true)?.Destination);
            Assert.Equal(new[]{"tredict","strava-12"},sent);
            var saved=Assert.Single(store.Finished());
            Assert.Equal("T",saved.RemoteId);
            Assert.Equal("S",saved.StravaId);
        }
        finally { dir.Delete(true); }
    }

    [Fact]
    public void InterruptedTredictDeliveryRequiresExplicitRetryAndRetainsIdenticalFit()
    {
        var folder=Directory.CreateTempSubdirectory("delivery-");
        try
        {
            var now=DateTimeOffset.UtcNow;
            Transfer original;
            using(var store=new RideStore(folder.FullName))
            {
                store.Queue(Finish(store,MeasurementSource.Bluetooth));
                original=Assert.IsType<Transfer>(store.ClaimTredict(now));
                Assert.Equal("Envoi en cours",Assert.Single(store.Finished()).Status);
                Assert.Null(store.ClaimTredict(now.AddDays(1)));
            }
            using var reopened=new RideStore(folder.FullName);
            Assert.Equal("Réponse à vérifier",Assert.Single(reopened.Finished()).Status);
            Assert.Null(reopened.ClaimTredict(now.AddDays(1)));
            reopened.Queue(original.Id);
            var retry=Assert.IsType<Transfer>(reopened.ClaimTredict(now));
            Assert.Equal(original.Fit,retry.Fit);
            reopened.SetTransfer(original.Id,new("En attente"),now.AddMinutes(1));
            Assert.Null(reopened.ClaimTredict(now));
            Assert.Equal(1,reopened.ClaimTredict(now.AddMinutes(1))!.Attempts);
            reopened.SetTransfer(original.Id,new("Synchronisée","external"),now);
            reopened.SetTransfer(original.Id,new("En attente"),now);
            Assert.Null(reopened.ClaimTredict(now));
            Assert.Equal("external",Assert.Single(reopened.Finished()).RemoteId);
        }
        finally { folder.Delete(true); }
    }

    [Fact]
    public async Task TredictLimitsAmbiguousRetriesAndPreservesFitForManualRetry()
    {
        string folder=Directory.CreateTempSubdirectory("retry-").FullName;
        try
        {
            using var store=new RideStore(folder);
            using var http=new HttpClient(new Handler(req=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable))));
            string id=Finish(store,MeasurementSource.Bluetooth);
            var now=DateTimeOffset.UtcNow;
            store.Queue(id);
            var original=store.NextTransfer(now)!.Fit;
            for(int i=0;i<4;i++)
            {
                var job=store.NextTransfer(now)!;
                Assert.Equal(i,job.Attempts);
                var result=await new TredictUpload(http).Send(job,"dummy",default);
                store.SetTransfer(id,result,now);
            }
            Assert.Null(store.NextTransfer(now));
            Assert.Equal("Réponse à vérifier",Assert.Single(store.Finished()).Status);
            store.Queue(id);
            var retry=store.NextTransfer(now)!;
            Assert.Equal(0,retry.Attempts);
            Assert.Equal(original,retry.Fit);
        }
        finally { Directory.Delete(folder,true); }
    }

    [Fact]
    public async Task TredictCalendarFitIntervalsReviewUploadAndDuplicate()
    {
        string folder=Directory.CreateTempSubdirectory("cycle-").FullName;
        try
        {
            var when=new DateTimeOffset(2026,12,13,9,0,0,TimeSpan.Zero);
            using var http=new HttpClient(new Handler(async req=>{
                Assert.Equal("www.tredict.com",req.RequestUri!.Host);
                if(req.RequestUri.AbsolutePath.EndsWith("/plannedTrainingList"))
                    return new(HttpStatusCode.OK){Content=new StringContent("""
                        {"_embedded":{"plannedWorkoutList":[{"sportType":"cycling","id":"planA","date":"2026-12-13T09:00:00Z","title":"Tempo"}]}}
                        """)};
                if(req.RequestUri.AbsolutePath.EndsWith("/fit/planA"))
                    return new(HttpStatusCode.OK){Content=new ByteArrayContent(WorkoutFitTests.Fixture(low:70,high:80))};
                Assert.Equal(HttpMethod.Post,req.Method);
                Assert.EndsWith("/activity/upload",req.RequestUri.AbsolutePath);
                var form=Assert.IsType<MultipartFormDataContent>(req.Content);
                Assert.Contains("7/10",await form.Single(c=>c.Headers.ContentDisposition?.Name=="notes").ReadAsStringAsync());
                return new(HttpStatusCode.OK){Content=new StringContent("""{"error":"FILE_EXISTS","meta":[{"trainingId":"resultA"}]}""")};
            }));
            var api=new TredictReadProbe(http);
            var entry=Assert.Single(await api.Calendar("dummy",when,when.AddDays(1),default));
            var plan=WorkoutPlanReader.Read(await api.Download("dummy",entry.Id,default),entry.Name,200) with {TredictId=entry.Id};
            using var store=new RideStore(folder);
            var id=store.Start(when,MeasurementSource.Bluetooth,plan).Id;
            var progress=new TrainingProgress();
            for(int i=1;i<=145;i++)
            {
                if(i==61) progress=progress with {Intensity=110};
                double? watts=i<=60 ? 150 : i<=85 ? null : 165;
                var next=progress.Advance(plan,5,watts);
                store.Append(id,i,when.AddSeconds(i),new(default,watts,80,18,MeasurementSource.Bluetooth),
                    145,null,null,next,new(i*5),progress.Index,progress.Target(plan));
                progress=next;
            }
            store.Finish(id,when.AddSeconds(145));
            var review=RideStore.Review(folder,id,default);
            Assert.True(review.Planned);
            Assert.Equal(3,review.Steps.Length);
            Assert.True(review.Steps[0].Passed);
            Assert.False(review.Steps[1].Passed);
            Assert.Equal(165,review.Steps[1].Adjusted);
            Assert.Equal(25,review.Missing);
            Assert.False(review.Steps[2].Completed);
            Assert.Null(review.Steps[2].Passed);
            store.Rate(id,7);
            store.Queue(id);
            var upload=await new TredictUpload(http).Send(store.NextTransfer(when)!,"dummy",default);
            store.SetTransfer(id,upload,when);
            Assert.Equal("resultA",Assert.Single(store.Finished()).RemoteId);
            Assert.Null(store.NextTransfer(when.AddDays(1)));
        }
        finally { Directory.Delete(folder,true); }
    }
}
