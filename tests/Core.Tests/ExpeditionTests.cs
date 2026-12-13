using CyclingSimulator.Core;
using Xunit;

namespace CyclingSimulator.Tests;

public class ExpeditionTests
{
    [Fact]
    public void LegacyCheckpointCanDisplayAndExtendGuidance()
    {
        const string old="""
        {"Metres":120,"Speed":2.5,"Ascent":10,"Path":{"Route":6,"Link":8,"Offset":300,"Sign":1,"Choice":-1,"Orbit":1,"Goal":9}}
        """;
        var ride=System.Text.Json.JsonSerializer.Deserialize<CircuitPosition>(old)!;
        var path=ride.Path!.Value;
        Assert.Empty(path.Stops);
        Assert.Equal(9,path.Goal);
        Assert.Null(ride.FtpAtStart);
        var extended=path.AppendPass(10);
        Assert.Equal("2",extended.Stops);
        Assert.Equal(path,extended.UndoPass());
        Assert.Equal(extended,System.Text.Json.JsonSerializer.Deserialize<Navigation>(
            System.Text.Json.JsonSerializer.Serialize(extended)));
    }

    [Fact]
    public void FullItinerariesFollowTheRealJunctions()
    {
        foreach(int route in Enumerable.Range(0,15))
        foreach(int first in Enumerable.Range(8,4))
        {
            var p=Navigation.Start(route);
            int start=p.Link;
            var sequence=Enumerable.Range(0,4).Select(i=>8+(first-8+i)%4).Where(x=>x!=start).ToArray();
            foreach(int id in sequence) p=p.AppendPass(id);
            Assert.Equal(sequence,Expedition.Legs(p).Where(x=>x.Sign>0 && x.Summit() && x.Link!=start).Select(x=>x.Link));
            var estimate=Expedition.Estimate(p,180,75);
            Assert.True(estimate.Metres>70000 && estimate.Ascent>3000);
            Assert.True(estimate.Duration.TotalHours>2);
            var arrival=p.Travel(estimate.Metres-.01);
            Assert.Equal(sequence.Last(),arrival.Link);
            Assert.Null(arrival.Goal);
            Assert.Empty(p.Turn().Stops);
            Assert.Equal(p.Stops.Length-1,p.UndoPass().Stops.Length);
        }
    }

    [Fact]
    public void ClimbUsesOnlyPresentValuesIncludingZero()
    {
        var c=new CircuitPosition(Path:Navigation.Start(6));
        c=c.Advance(240,75,175).Advance(0,75,175,false).Advance(0,75,175);
        Assert.Equal(2,c.ClimbSamples);
        Assert.Equal(240,c.ClimbWatts);
        Assert.Equal(0,(c with { Path=c.Path!.Value.Turn() }).Advance(0,75,175).ClimbSamples);
        var steep=Enumerable.Range(0,2000).Select(i=>Navigation.Start(6).Travel(i)).First(p=>p.Grade()>6);
        Assert.Equal(1,RidingPose.From(new(Path:steep),60,300,75,true).Stand);
        Assert.Equal(0,RidingPose.From(new(Path:steep),60,300,75,false).Stand);
        Assert.Equal(1,RidingPose.From(new(Speed:14,Path:steep.Turn()),0,0,75,true).Aero);
    }
}
