using CyclingSimulator.Core;
using System.Numerics;
using Xunit;

namespace CyclingSimulator.Tests;

public sealed class UrbanTests
{
    [Fact]
    public void GateAndPlazaPreserveThroughTrafficAndGuideBackToAllPasses()
    {
        var gate=Navigation.Start(0);
        Assert.Equal(0,gate.Next().Link);
        Assert.Equal(12,gate.Exit(3).Link);
        var inbound=gate.Select(4).Travel(130);
        Assert.Equal(UrbanRoads.Access,inbound.Link);
        Assert.Equal(600,inbound.Remaining(),2);
        var east=inbound.Travel(inbound.Remaining());
        Assert.Equal(UrbanRoads.East,east.Link);
        var west=east.Travel(east.Remaining()-10).Select(1).Travel(10);
        Assert.Equal(UrbanRoads.West,west.Link);
        var outbound=west.Travel(west.Remaining()-10).Select(2).Travel(10);
        Assert.Equal(new Way(UrbanRoads.Access,-1),outbound.Way());
        Assert.Equal(3,outbound.Next().Link);
        foreach(var p in new[]{east,west,inbound,outbound,east.Turn(),west.Turn()})
            for(int i=8;i<12;i++) Assert.True(p.GuideTo(i).DistanceToSummit()>0);
    }

    [Fact]
    public void CanopyClimbIsTimedAndRejoinsTheSamePlaza()
    {
        var path=Navigation.Start(23);
        var road=path.Way().Road;
        Assert.Equal(UrbanRoads.Skyline,path.Link);
        Assert.InRange(road.Length,3800,5000);
        Assert.Equal(150,road.Gain,2);
        Assert.InRange(road.PeakGrade,9,10);
        var section=TimedSection.For(path.Link)!;
        Assert.Equal(1750,section.Length);
        Assert.Equal(150,path.Travel(section.Finish).Height()-path.Height(),2);
        Assert.Equal(0,path.Travel(road.Length/2).Grade(),4);
        var junction=Navigation.Start(20);
        Assert.Equal(path.Way(),junction.Travel(junction.Remaining()-10).Select(3).Travel(10).Way());
        Assert.Equal(UrbanRoads.Access,path.Travel(road.Length-10).Select(2).Travel(10).Link);
        Assert.Equal(path.Way().Reverse,path.Travel(120).Turn().Travel(125).Way());
    }

    [Theory]
    [InlineData(20,2970)]
    [InlineData(21,3070)]
    [InlineData(22,6040)]
    public void UrbanLapsRepeat(int id,int metres)
    {
        var route=RoadBook.Routes[id];
        Assert.InRange(route.Length,metres-6,metres+6);
        var start=Navigation.Start(id);
        var lap=start.Travel(route.Length*3+12);
        Assert.Equal(start.Link,lap.Link);
        Assert.Equal(12,lap.Offset,5);
    }

    [Fact]
    public void UrbanStreetsClearOtherRoadsOutsideThePlazas()
    {
        for(int i=UrbanRoads.Access;i<RoadBook.Roads.Count;i++)
        {
            var street=RoadBook.Roads[i];
            for(int k=0;k<i;k++)
            {
                var other=RoadBook.Roads[k];
                for(int j=0;j<=other.Steps;j+=2)
                {
                    var p=other[j].Centre;
                    if(Math.Abs(p.X)>900 || p.Z is <-900 or >1550) continue;
                    for(int t=24;t<street.Steps-24;t+=2)
                        if(Vector3.DistanceSquared(street[t].Centre,p)<144)
                            Assert.Fail($"Road {i} at {t*street.Spacing} m intersects {k} at {j*other.Spacing} m");
                }
            }
        }
    }
}
