using System.Net;
using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Xunit;

namespace CyclingSimulator.Tests;

public sealed class PerformanceTests
{
    private sealed class Handler(Func<Uri,string> response):HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken cancel)
        {
            Assert.Equal(HttpMethod.Get,req.Method);
            Assert.Equal("www.tredict.com",req.RequestUri!.Host);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) {Content=new StringContent(response(req.RequestUri))});
        }
    }

    [Fact]
    public async Task PagedImportSkipsDuplicatesAndNonCyclingAndCannotBeUploaded()
    {
        string folder=Directory.CreateTempSubdirectory("history-").FullName;
        try
        {
            using var store=new RideStore(folder);
            int downloads=0;
            using var client=new HttpClient(new Handler(uri=>{
                if(uri.AbsolutePath.EndsWith("activityList")) return uri.Query.Contains("startDate") ?
                    """{"_embedded":{"activityList":[{"sportType":"cycling","id":"A"},{"sportType":"running","id":"B"}]}}""" :
                    """{"_links":{"next":{"href":"https://www.tredict.com/api/oauth/v2/activityList?startDate=2020-02-27T18:20:33.000Z&pageSize=50"}},"_embedded":{"activityList":[{"sportType":"cycling","id":"A"}]}}""";
                Assert.EndsWith("/activity/A",uri.AbsolutePath);
                downloads++;
                return """
                {"_id":"A","sportType":"cycling","date":"2020-02-27T18:20:33.000Z","summary":{"distance":400,"durationTotal":5,"duration":5,"positionLat":3.2},
                 "seriesSampled":{"sampleSize":1,"endOffset":0,"data":{"power":[100,200,300,400,0]}}}
                """;
            }));
            var api=new TredictReadProbe(client);
            Assert.Equal((1,0),await api.ImportHistory("dummy",folder,default));
            Assert.Equal((0,0),await api.ImportHistory("dummy",folder,default));
            Assert.Equal(1,downloads);
            var row=Assert.Single(RideStore.Performance(folder,null,default));
            Assert.Equal(200,row.Results.Curve[1]);
            Assert.Null(row.Results.Stress);
            Assert.Empty(store.Finished());
            Assert.DoesNotContain("positionLat",File.ReadAllText(Directory.GetFiles(Path.Combine(folder,"imports")).Single()));
        }
        finally { Directory.Delete(folder,true); }
    }

    [Fact]
    public async Task RefuseForeignPage()
    {
        string folder=Directory.CreateTempSubdirectory("history-").FullName;
        try
        {
            using var store=new RideStore(folder);
            using var client=new HttpClient(new Handler(uri=>
                """{"_links":{"next":{"href":"https://example.org/api/oauth/v2/activityList?pageSize=50"}},"_embedded":{"activityList":[]}}"""));
            await Assert.ThrowsAsync<InvalidDataException>(()=>new TredictReadProbe(client).ImportHistory("dummy",folder,default));
        }
        finally { Directory.Delete(folder,true); }
    }

    [Fact]
    public void ReadOnlyAnalysisKeepsInitialFtpAndExcludesUnfinishedSessions()
    {
        string folder=Directory.CreateTempSubdirectory("history-").FullName;
        try
        {
            using var store=new RideStore(folder);
            var start=DateTimeOffset.UtcNow;
            var id=store.Start(start,initial:new(FtpAtStart:200)).Id;
            for(int i=1;i<=60;i++)
                store.Append(id,i,start.AddSeconds(i),new(default,200,80,30,MeasurementSource.Virtual),140,TrainerMode.ErgWatts,200);
            Assert.Empty(RideStore.Performance(folder,null,default));
            store.Finish(id,start.AddSeconds(60));
            store.Rate(id,6);
            var stats=Assert.Single(RideStore.Performance(folder,new(175,70,"male",250,55,180),default));
            Assert.True(stats.Simulated);
            Assert.Equal(6,stats.Rpe);
            Assert.Equal(60,stats.Results.Quality.ErgHits);
            Assert.Equal(200d/140,stats.Results.Quality.WattsPerBeat!.Value,6);
            Assert.Equal(1,stats.Results.Intensity);
            Assert.Null(stats.Results.Proposal);
        }
        finally { Directory.Delete(folder,true); }
    }
}
