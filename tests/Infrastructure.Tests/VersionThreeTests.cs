using System.Net;
using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Dynastream.Fit;
using Xunit;

namespace CyclingSimulator.Tests;

public sealed class VersionThreeTests
{
    private sealed class Clock : TimeProvider
    {
        private long ticks;
        public override long TimestampFrequency=>1000;
        public override long GetTimestamp()=>ticks;
        public override DateTimeOffset GetUtcNow()=>DateTimeOffset.FromUnixTimeSeconds(1800000000).AddMilliseconds(ticks);
        public void Advance(long ms) => ticks+=ms;
    }

    [Fact]
    public void SecondEffortResumesAtSameSecondAndProducesOneFit()
    {
        var clock=new Clock();
        string folder=Directory.CreateTempSubdirectory("training-").FullName;
        try
        {
            void Run(RideSession ride,int seconds)
            {
                for (int i=0;i<seconds*5;i++) { clock.Advance(200); ride.Tick(); }
            }
            string id;
            using (var store=new RideStore(folder))
            {
                var ride=new VirtualRide(store,clock);
                ride.Tick();
                ride.Choose(TrainingPlan.Example(200));
                ride.Resume();
                Run(ride,930);
                ride.Intensity(1);
                ride.Pause();
                Run(ride,30);
                Assert.Equal(3,ride.View.Training.Index);
                Assert.Equal(30,ride.View.Training.Progress);
                id=store.OpenRide()!.Id;
            }
            byte[] fit;
            using (var store=new RideStore(folder))
            {
                var ride=new VirtualRide(store,clock);
                Assert.False(ride.View.Riding);
                Assert.Equal(172,ride.View.Training.Target(ride.View.Plan!));
                ride.Tick();
                ride.Resume();
                ride.StartErg(0);
                Run(ride,1410);
                Assert.Equal(ride.View.Plan!.Steps.Length,ride.View.Training.Index);
                Assert.True(ride.View.Circuit.Metres>CircuitPosition.Length);
                Assert.True(ride.View.Circuit.Ascent>0);
                ride.Finish();
                store.Rate(id,6);
                store.Queue(id);
                store.Queue(id);
                var job=store.NextTransfer(clock.GetUtcNow())!;
                Assert.Equal(6,job.Rpe);
                fit=job.Fit;
                using var input=new MemoryStream(fit);
                var decode=new Decode();
                var counts=new Dictionary<ushort,int>();
                decode.MesgEvent+=(_,e)=>counts[e.mesg.Num]=counts.GetValueOrDefault(e.mesg.Num)+1;
                Assert.True(decode.CheckIntegrity(input));
                Assert.True(decode.Read(input));
                Assert.Equal(2340,counts[MesgNum.Record]);
                Assert.Equal(4,counts[MesgNum.Event]);
                Assert.Equal(1,counts[MesgNum.Session]);
            }
            using var reopened=new RideStore(folder);
            Assert.Equal(fit,reopened.NextTransfer(clock.GetUtcNow())!.Fit);
            reopened.SetTransfer(id,new("Synchronisée","external-id"),clock.GetUtcNow());
            reopened.Queue(id);
            Assert.Null(reopened.NextTransfer(clock.GetUtcNow()));
            Assert.Equal("Synchronisée",Assert.Single(reopened.Finished()).Status);
        }
        finally { Directory.Delete(folder,true); }
    }

    [Fact]
    public void FitRepeatExpandsAndDoesNotInventWatts()
    {
        var plan=WorkoutPlanReader.Read(WorkoutFitTests.Fixture(),"Répétition",220);
        Assert.Equal(3,plan.Steps.Length);
        Assert.All(plan.Steps,s=>{ Assert.Equal(60,s.Length); Assert.Null(s.Watts); });
    }

    [Fact]
    public void CircuitWrapsAndCoastsWithoutNegativeSpeed()
    {
        Assert.Equal(CircuitPosition.Elevation(0),CircuitPosition.Elevation(CircuitPosition.Length),9);
        var p=new CircuitPosition(CircuitPosition.Length/2,0);
        Assert.True(p.Advance(0,70,171).Speed>0);
        Assert.Equal(0,new CircuitPosition().Advance(0,70,171).Speed);
        Assert.True(new CircuitPosition().Advance(150,70,171).Metres>0);
    }

    [Theory]
    [InlineData(70,80,150)]
    [InlineData(1150,1190,170)]
    public void ReadsMidpointOfRelativeAndAbsoluteFitPower(int lo,int hi,int expected)
    {
        var plan=WorkoutPlanReader.Read(WorkoutFitTests.Fixture(low:(uint)lo,high:(uint)hi),"Plage",200);
        Assert.All(plan.Steps,s=>Assert.Equal(expected,s.Watts));
    }

    [Fact]
    public void RadioLossSuspendsWorkoutUntilExplicitResume()
    {
        var clock=new Clock();
        string folder=Directory.CreateTempSubdirectory("training-ble-").FullName;
        try
        {
            using var store=new RideStore(folder);
            var feed=new BluetoothFeed(clock);
            var ride=new RideSession(store,clock,MeasurementSource.Bluetooth);
            ride.Select(MeasurementSource.Bluetooth,feed);
            ride.Choose(TrainingPlan.Example(200));
            feed.Bike(new(20,80,140));
            ride.Resume();
            clock.Advance(1000);
            ride.Tick();
            feed.Disconnected(false);
            clock.Advance(3000);
            feed.Bike(new(20,80,140));
            ride.Tick();
            Assert.False(ride.View.Riding);
            Assert.Equal(1,ride.View.Training.Progress);
            ride.Resume();
            clock.Advance(1000);
            ride.Tick();
            Assert.Equal(2,ride.View.Training.Progress);
            Assert.False(ride.View.WorkoutErg);
        }
        finally { Directory.Delete(folder,true); }
    }

    [Fact]
    public async Task GradeHasOneBoundedWriterAndStop()
    {
        using var cts=new CancellationTokenSource();
        var packets=new List<byte[]>();
        int ticks=0;
        Task Delay(CancellationToken _) { if (++ticks>24) cts.Cancel(); return Task.CompletedTask; }
        await Assert.ThrowsAnyAsync<OperationCanceledException>(()=>LiveErg.Run(new(0,350,1){SupportsGrade=true},
            ()=>-900,_=>{},(p,_)=>{ packets.Add(p); return Task.CompletedTask; },Delay,cts.Token,true));
        var slopes=packets.Where(p=>p[0]==17).Select(p=>(int)BitConverter.ToInt16(p,3)).ToArray();
        Assert.Equal(Enumerable.Range(0,21).Select(i=>-i*10),slopes);
        Assert.Equal(new byte[]{8,1},packets.Last());
        Assert.DoesNotContain(packets,p=>p[0]==5);
    }

    private sealed class Handler(Func<HttpRequestMessage,HttpResponseMessage> response) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage req,CancellationToken ct)=>Task.FromResult(response(req));
    }
    [Theory]
    [InlineData(200,"{\"success\":[{\"trainingId\":\"a\"}]}","Synchronisée")]
    [InlineData(200,"{\"error\":\"FILE_EXISTS\",\"meta\":[{\"trainingId\":\"a\"}]}","Synchronisée")]
    [InlineData(200,"{}","Réponse à vérifier")]
    [InlineData(200,"[]","Réponse à vérifier")]
    [InlineData(200,"{\"success\":[null]}","Réponse à vérifier")]
    [InlineData(401,"","Autorisation requise")]
    [InlineData(429,"","En attente")]
    [InlineData(503,"","En attente")]
    [InlineData(0,"","En attente")]
    public async Task UploadAcknowledgementOrRetry(int code,string json,string expected)
    {
        using var http=new HttpClient(new Handler(req=>{
            Assert.Equal(HttpMethod.Post,req.Method);
            Assert.EndsWith("/activity/upload",req.RequestUri!.AbsolutePath);
            Assert.IsType<MultipartFormDataContent>(req.Content);
            if(code==0) throw new TaskCanceledException();
            return new((HttpStatusCode)code){Content=new StringContent(json)};
        }));
        var result=await new TredictUpload(http).Send(new("local",[1,2],"Tempo",7,0),"test",default);
        Assert.Equal(expected,result.State);
    }
}
