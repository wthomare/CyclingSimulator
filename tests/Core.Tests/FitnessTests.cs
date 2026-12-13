using CyclingSimulator.Core;
using Xunit;

namespace CyclingSimulator.Tests;

public class FitnessTests
{
    private static readonly AthleteProfile Rider=new(180,75,"male",200,50,180);
    private static IEnumerable<Observation> Run(int count)=>Enumerable.Range(1,count)
        .Select(i=>new Observation(i,i*1000,200,140));

    [Fact]
    public void ThreeHoursWithChangingRoadAndStableSignal()
    {
        var c=new CircuitPosition(Path:Navigation.Start(6).AppendPass(9),FtpAtStart:200);
        for(int i=0;i<10800;i++) c=c.Advance(200,75,180);
        Assert.True(c.Metres>40000 && c.Ascent>900);
        Assert.Equal(200,c.FtpAtStart);
        var stats=Fitness.Analyse(Run(10800),Rider,200);
        Assert.Equal(200,stats.Normalized);
        Assert.Equal(1,stats.Intensity);
        Assert.Equal(300,stats.Stress);
        Assert.All(stats.Curve,p=>Assert.Equal(200,p));
        Assert.Equal(10800,stats.PowerZones[3]);
        Assert.Equal(10800,stats.HeartZones[1]);
    }

    [Fact]
    public void NoBridgingOrInventingMissingMetrics()
    {
        var stats=Fitness.Analyse(Run(60).Select(x=>x.Slot==30 ? x with {Watts=null} : x),Rider,200);
        Assert.Null(stats.Curve[4]);
        Assert.Equal(200,stats.Curve[3]);
        Assert.Null(stats.Normalized);
        Assert.Null(stats.Stress);
        stats=Fitness.Analyse(Run(60).Select(x=>x.Slot>30 ? x with {UtcMs=x.UtcMs+5000} : x),Rider,null);
        Assert.Null(stats.Curve[4]);
        Assert.Null(stats.Intensity);
        Assert.Null(Fitness.Analyse([],null,null).Normalized);
        Assert.Equal(new DateTime(2026,12,7),Fitness.Since(new(2026,12,13),Period.Week));
    }

    [Fact]
    public void TrendNeedsTwoDistinctRecentDaysAndFreePower()
    {
        var now=DateTime.Today;
        var effort=Fitness.Analyse(Run(1200),Rider,180);
        var a=new Activity(now,"libre",false,100,0,effort,true);
        var b=a with {Start=a.Start.AddDays(-29)};
        Assert.Equal(190,Fitness.Trend([a,b],now,180));
        foreach(var invalid in new[]{a,b with {Simulated=true},b with {FreePower=false},b with {Start=a.Start.AddDays(-30)}})
            Assert.Null(Fitness.Trend([a,invalid],now,180));
    }

    [Fact]
    public void TestRequiresActualContinuousEffortInTheCorrectBlock()
    {
        var plan=Fitness.Protocol(200,FtpTest.Twenty);
        Assert.Null(plan.Steps[1].Watts);
        int? Estimate(IEnumerable<Observation> data)=>Fitness.Analyse(data,Rider,200,plan).Proposal;
        Assert.Null(Estimate(Run(1799)));
        Assert.Null(Estimate(Run(1800).Select(x=>x with {Erg=true})));
        Assert.Null(Estimate(Run(1800).Select(x=>x.Slot==800 ? x with {Watts=null} : x)));
        Assert.Equal(190,Estimate(Run(2100).Select(x=>x.Slot is <=600 or >1800 ? x with {Watts=400} : x)));
        var ramp=Fitness.Protocol(280,FtpTest.Ramp);
        Assert.All(ramp.Steps,s=>Assert.True(s.Watts is null or <=350));
        Assert.Null(Fitness.Analyse(Run(479),Rider,280,ramp).Proposal);
        Assert.Equal(150,Fitness.Analyse(Run(480),Rider,280,ramp).Proposal);
    }
}
