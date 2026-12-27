using CyclingSimulator.Core;
using Xunit;

namespace CyclingSimulator.Tests;

public sealed class AtlasTests
{
    [Theory]
    [InlineData(15,36475,110)]
    [InlineData(16,38872,500)]
    [InlineData(17,39596,1233)]
    [InlineData(18,35919,799)]
    public void HorizonsPreservesTheOldExitsAndSupportsReverseTravel(int id,int metres,int gain)
    {
        var route=RoadBook.Routes[id];
        Assert.InRange(route.Length,metres-1,metres+1);
        Assert.InRange(route.Gain,gain-1,gain+1);
        var start=Navigation.Start(id);
        var reverse=start.Travel(200).Turn();
        var next=reverse.Travel(route.Length);
        Assert.Equal(reverse.Link,next.Link);
        Assert.Equal(-1,next.Sign);
        Assert.Equal(reverse.Offset,next.Offset,4);
        int first=12+3*(id-15);
        var old=new Navigation(id-5,first+2,RoadBook.Roads[first+2].Length-40);
        Assert.Equal(new Way(first+1,1),old.Exit(0));
        Assert.Equal(new Way(first+2,1),old.Exit(1));
        Assert.Equal(new Way(first,-1),old.Exit(2));
        Assert.Equal(start.Way(),old.Exit(3));
    }

    [Theory]
    [InlineData(6,13796,1135.4)]
    [InlineData(7,21646,1593.0)]
    [InlineData(8,18967,1404.9)]
    [InlineData(9,8662,584.1)]
    public void FromFootToSummitAndBack(int id,double metres,double rise)
    {
        var route=RoadBook.Routes[id];
        Assert.InRange(route.Length,metres-1,metres+1);
        Assert.InRange(route.Gain,rise-1,rise+1);
        var foot=Navigation.Start(id);
        var p=new CircuitPosition(Path:foot);
        int seconds=0;
        while(p.Path!.Value.Sign==1 && seconds++<15000) p=p.Advance(250,75,175);
        Assert.Equal(-1,p.Path.Value.Sign);
        Assert.InRange(p.Ascent,rise-1,rise+1);
        Assert.InRange(p.Metres,metres-1,metres+2);
        double total=p.Ascent;
        for(int i=0;i<30;i++) p=p.Advance(0,75,175);
        Assert.True(p.Speed>0);
        Assert.InRange(p.Ascent,total,total+.1);
        while(p.Path!.Value.Link==foot.Link && seconds++<20000) p=p.Advance(110,75,175);
        Assert.True(p.Path.Value.Link<8);
        Assert.True(double.IsFinite(p.Speed));
        Assert.True(p.Metres>=2*route.Length+foot.Offset);
    }

    [Fact]
    public void RoutesAreContinuousAcrossEveryExitAndDirection()
    {
        Assert.Equal(24,RoadBook.Routes.Count);
        for(int i=0;i<RoadBook.Roads.Count;i++)
        {
            var road=RoadBook.Roads[i];
            for(int j=1;j<=road.Steps;j++)
            {
                Assert.InRange(System.Numerics.Vector3.Distance(road[j-1].Centre,road[j].Centre),1.85f,2.01f);
                Assert.InRange(road.GradeAt(j*road.Spacing),-16,16);
            }
            foreach(int sign in new[]{-1,1})
            {
                var p=new Navigation(0,i,sign>0 ? road.Length-1 : 1,sign,-1,sign);
                for(int choice=0;choice<p.Options();choice++)
                {
                    var q=p.Select(choice).Travel(1.25);
                    Assert.Equal(p.Exit(choice),q.Way());
                    Assert.Equal(-q.Grade(),q.Turn().Grade(),6);
                    Assert.Equal(.25,Math.Abs(q.Offset-q.Way().Entry),6);
                    Assert.True(System.Numerics.Vector3.Distance(road.At(p.Offset).Centre,q.Way().Road.At(q.Offset).Centre)<1.26);
                }
            }
        }
    }

    [Fact]
    public void EachLoopRepeatsWithoutDriftAndChoiceExpiresAtTheNode()
    {
        for(int id=0;id<6;id++)
        {
            var p=Navigation.Start(id);
            Assert.Equal(130,p.Remaining(),6);
            var route=RoadBook.Routes[id];
            p=p.Travel(130.5);
            foreach(int expected in route.Links)
            {
                Assert.Equal(expected,p.Link);
                Assert.Equal(p,p.Select(2));
                Assert.Equal(p,p.Turn().Turn());
                p=p.Travel(p.Way().Road.Length);
            }
            Assert.Equal(route.Links[0],p.Link);
            var q=p.Travel(route.Length*100);
            Assert.Equal(p.Link,q.Link);
            Assert.Equal(p.Offset,q.Offset,5);
            var branch=Navigation.Start(id).Select(1).Select(2).Travel(145);
            Assert.Equal(8,branch.Link);
            Assert.Equal(-1,branch.Choice);
            Assert.Equal(15,branch.Offset,6);
        }
    }

    [Fact]
    public void EveryPairUsesTheFirstDescentThenOnlyShortConnectors()
    {
        for(int first=8;first<12;first++)
        for(int second=8;second<12;second++)
        {
            if(first==second) continue;
            var p=Navigation.Start(first-2).GuideTo(second);
            Assert.Equal(second,p.Goal);
            double distance=p.DistanceToSummit();
            Assert.Equal(new Way(second,1),p.Travel(distance-.01).Way());
            Assert.Equal(new Way(second,-1),p.Travel(distance+.01).Way());
            p=p.Travel(p.Remaining()+1);
            Assert.Equal(new Way(first,-1),p.Way());
            int legs=(Math.Abs(second-first)==2 ? 4 : 2);
            for(int i=0;i<legs;i++)
            {
                p=p.Travel(p.Remaining()+1);
                Assert.InRange(p.Link,12,23);
                Assert.False(p.Way().Loop);
                Assert.Equal(second,p.Goal);
            }
            p=p.Travel(p.Remaining()+1);
            Assert.Equal(new Way(second,1),p.Way());
            Assert.Null(p.Goal);
        }
    }

    [Fact]
    public void AllValleysAreReachableInBothDirectionsAndCanGuideBackOut()
    {
        for(int i=0;i<RoadBook.Roads.Count;i++)
        foreach(int sign in new[]{1,-1})
        for(int target=8;target<12;target++)
        {
            if(target==i) continue;
            var p=new Navigation(0,i,100,sign,-1,sign).GuideTo(target);
            for(int turn=0;turn<12 && p.Goal!=null;turn++)
                p=p.Travel(p.Remaining()+.05);
            Assert.Equal(new Way(target,1),p.Way());
            Assert.Null(p.Goal);
        }
    }

    [Fact]
    public void VisitEachValleyFromCentralLoopAndExitEitherWay()
    {
        for(int i=0;i<4;i++)
        {
            int link=(i+3)%4;
            var p=new Navigation(0,link,RoadBook.Roads[link].Length-10);
            var approach=p.Select(3).Travel(11);
            Assert.Equal(12+3*i,approach.Link);
            var fork=approach.Travel(approach.Remaining()-10);
            var valley=fork.Select(1).Travel(11);
            Assert.Equal(14+3*i,valley.Link);
            var end=valley.Travel(valley.Remaining()-10);
            Assert.Equal(fork.Next(),end.Travel(11).Way());
            Assert.Equal(fork.Way().Reverse,end.Select(2).Travel(11).Way());
            Assert.Equal(valley.Way(),end.Select(1).Travel(11).Way());
        }
    }

    [Fact]
    public void NewRoutesRepeatWithDistinctTerrainAndShortPasses()
    {
        Assert.InRange(RoadBook.Roads.Take(24).Sum(r=>r.Length),221850,221853);
        Assert.InRange(RoadBook.Roads.Take(28).Sum(r=>r.Length),372712,372715);
        for(int id=10;id<RoadBook.Routes.Count;id++)
        {
            var route=RoadBook.Routes[id];
            var p=Navigation.Start(id);
            Assert.Equal(route.Links[0],p.Link);
            foreach(int link in route.Links)
            {
                Assert.Equal(link,p.Link);
                p=p.Travel(p.Remaining()+.02);
            }
            Assert.Equal(route.Links[0],p.Link);
            var q=p.Travel(route.Length*10);
            Assert.Equal(p.Link,q.Link);
            Assert.Equal(p.Offset,q.Offset,4);
        }
        Assert.Equal(0,RoadBook.Routes[10].Gain);
        Assert.Equal(0,Navigation.Start(10).Way().Road.PeakGrade);
        Assert.InRange(Navigation.Start(11).Way().Road.PeakGrade,3,4.2);
        Assert.InRange(Navigation.Start(12).Way().Road.PeakGrade,6,8);
        var nav=Navigation.Start(6).GuideTo(11);
        Assert.Equal(nav,nav.GuideTo(16));
        Assert.Null(nav.Turn().Goal);
        var atBase=nav.Travel(nav.Remaining()+nav.Way().Road.Length-90);
        Assert.Null(atBase.Select(0).Goal);
        Assert.Equal(11,atBase.Select(atBase.Default()).Goal);
    }

    [Fact]
    public void ReversalKeepsStatisticsAndDoesNotInventAscent()
    {
        var uphill=new CircuitPosition(750,0,50,Navigation.Start(7).Travel(750));
        var downhill=uphill with { Path=uphill.Path!.Value.Turn() };
        Assert.Equal(uphill.Height(),downhill.Height());
        Assert.Equal(-uphill.Slope(),downhill.Slope());
        var next=downhill.Advance(0,74,176);
        Assert.True(next.Speed>0);
        Assert.True(next.Metres>750);
        Assert.Equal(50,next.Ascent);
    }
}
