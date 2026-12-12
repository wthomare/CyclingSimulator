using CyclingSimulator.Core;
using Xunit;

namespace CyclingSimulator.Tests;

public sealed class AtlasTests
{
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
        Assert.Equal(10,RoadBook.Routes.Count);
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
