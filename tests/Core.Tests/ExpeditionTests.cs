using CyclingSimulator.Core;
using Xunit;

namespace CyclingSimulator.Tests;

public class ExpeditionTests
{
    [Theory]
    [InlineData(0,8,180,75,175)]
    [InlineData(6,10,250,62,165)]
    [InlineData(16,11,330,94,189)]
    public void ForecastTracksRecordedSimulation(int route,int goal,int watts,double kg,double height)
    {
        var path=Navigation.Start(route).GuideTo(goal);
        var estimate=Expedition.Estimate(path,watts,kg,height);
        Assert.True(estimate.Metres>1000);
        var state=new CircuitPosition(Path:path);
        int elapsed=0;
        while(state.Metres<estimate.Metres && elapsed<86400)
        {
            state=state.Advance(watts,kg,height);
            elapsed++;
        }
        Assert.InRange(Math.Abs(estimate.Duration.TotalSeconds-elapsed),0,.01*elapsed+2);
    }

    [Fact]
    public void ForecastRespondsToSizeEffortAndCancellation()
    {
        var start=Navigation.Start(0).GuideTo(8);
        var normal=Expedition.Estimate(start,180,75,175);
        Assert.True(Expedition.Estimate(start,180,75,190).Duration>normal.Duration);
        Assert.True(Expedition.Estimate(start,220,75,175).Duration<normal.Duration);
        Assert.Throws<OperationCanceledException>(()=>Expedition.Estimate(start,180,75,cancel:new(true)));
        Assert.Throws<ArgumentOutOfRangeException>(()=>Expedition.Estimate(start,double.NaN,75));
    }

    [Fact]
    public void SlideBackOnlyOnShallowDescentsAndReturnThroughHooks()
    {
        var hands=new HandPlacement();
        void Ride(double grade,int frames)
        {
            for(int i=0;i<frames;i++)
            {
                var old=(hands.LeftTail,hands.RightTail);
                hands.Advance(grade,12,true,false,1d/60);
                Assert.True(hands.LeftTail==old.LeftTail || hands.RightTail==old.RightTail);
                if(hands.LeftTail>0 || hands.RightTail>0)
                    Assert.Equal((-1d,-1d),(hands.Left,hands.Right));
            }
        }
        Ride(-3,200);
        Assert.Equal((1d,1d),(hands.LeftTail,hands.RightTail));
        Ride(-6,110);
        Assert.Equal((0d,0d),(hands.LeftTail,hands.RightTail));
        Ride(-3,120);
        Ride(4,280);
        Assert.Equal((1d,1d),(hands.Left,hands.Right));
        Assert.Equal((0d,0d),(hands.LeftTail,hands.RightTail));
    }

    [Fact]
    public void HandsFollowSustainedGradesOneAtATime()
    {
        var hands=new HandPlacement();
        void Ride(double grade,int frames,bool standing=false,bool riding=true)
        {
            for(int i=0;i<frames;i++)
            {
                var previous=(hands.Left,hands.Right);
                hands.Advance(grade,7,riding,standing,1.0/60);
                Assert.True(previous.Left==hands.Left || previous.Right==hands.Right);
                Assert.InRange(Math.Abs(previous.Left-hands.Left)+Math.Abs(previous.Right-hands.Right),0,.03);
                Assert.True(hands.Left*hands.Right>=0);
            }
        }
        Ride(5,25);
        Assert.Equal(0,hands.Left);
        Ride(5,110);
        Assert.Equal((1d,1d),(hands.Left,hands.Right));
        Ride(1.3,120);
        Assert.Equal(1,hands.Left);
        Ride(7,90,standing:true);
        Assert.Equal((0d,0d),(hands.Left,hands.Right));
        Ride(3,120);
        Ride(-4,210);
        Assert.Equal((-1d,-1d),(hands.Left,hands.Right));
        Ride(-5,90,riding:false);
        Assert.Equal((0d,0d),(hands.Left,hands.Right));
    }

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
        foreach(int route in Enumerable.Range(0,RoadBook.Routes.Count))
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
