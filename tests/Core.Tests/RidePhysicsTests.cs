using CyclingSimulator.Core;
using Xunit;

namespace CyclingSimulator.Tests;

public class RidePhysicsTests
{
    [Fact]
    public void WakeDropsOffAndNeverProvidesPower()
    {
        Assert.Equal(0,RoadDynamics.Draft(-2,10));
        Assert.Equal(0,RoadDynamics.Draft(12,10));
        Assert.Equal(0,RoadDynamics.Draft(3,0));
        Assert.Equal(.32,RoadDynamics.Draft(2.5,10),6);
        Assert.True(RoadDynamics.Draft(4,10)>RoadDynamics.Draft(8,10));
        var alone=new CircuitPosition(Speed:10,Path:Navigation.Start(10));
        var assisted=alone with {PacerKmh=36,Gap=3,PacerSpeed=10};
        Assert.InRange(assisted.Advance(0,75,175).Speed,alone.Advance(0,75,175).Speed+.01,9.999);
        Assert.Equal(0,(assisted with { Speed=0 }).Advance(0,75,175).Speed);
        var overtaken=(assisted with {PacerKmh=18,PacerSpeed=5}).Advance(300,75,175);
        Assert.True(overtaken.Gap<0);
        Assert.Equal(0,overtaken.Draft());
        var fast=alone with {Speed=0,PacerKmh=60,Gap=3};
        for(int i=0;i<60;i++) fast=fast.Advance(0,75,175);
        Assert.InRange(fast.Gap,12,20);
        Assert.Equal(0,fast.Draft());
    }

    [Fact]
    public void GuideFollowsSelectedForkAndWaitsForRiderAtSummit()
    {
        var fork=Navigation.Start(0).Travel(128).Select(1);
        var guide=new CircuitPosition(Speed:6,Path:fork,PacerKmh:22,Gap:3,PacerSpeed:6);
        Assert.Equal(fork.Next(),fork.Travel(guide.Gap).Way());
        guide=guide.Advance(220,75,175);
        var rider=guide.Path!.Value;
        Assert.Equal(fork.Next(),rider.Way());
        Assert.Equal(rider.Way(),rider.Travel(guide.Gap).Way());
        var climb=Navigation.Start(9);
        var nearTop=climb.Travel(climb.Remaining()-30);
        var uphill=new CircuitPosition(Speed:3,Path:nearTop,PacerKmh:40,Gap:3,PacerSpeed:3);
        for(int i=0;i<60 && uphill.Path!.Value.Summit();i++)
        {
            uphill=uphill.Advance(260,75,175);
            var position=uphill.Path!.Value;
            if(position.Summit() && uphill.Gap>0)
                Assert.Equal(position.Way(),position.Travel(uphill.Gap).Way());
        }
        Assert.Equal(-1,uphill.Path!.Value.Sign);
        Assert.True(uphill.Gap>0);
    }

    [Fact]
    public void SurfaceChangesRollingAndCorneringInBothDirections()
    {
        var route=Navigation.Start(11);
        bool improved=false;
        foreach(int sign in new[]{1,-1})
        for(int s=1500;s<2200;s+=10)
        {
            var p=route with {Sign=sign,Offset=s};
            var ride=new CircuitPosition(Speed:6,Path:p);
            Assert.Equal(RoadSurface.Gravel,ride.Surface());
            Assert.True(p.Limit(BikeKit.Gravel)>=p.Limit());
            improved|=p.Limit(BikeKit.Gravel)>p.Limit();
        }
        Assert.True(improved);
        Assert.True(RoadDynamics.Rolling(RoadSurface.Gravel,BikeKit.Gravel)<RoadDynamics.Rolling(RoadSurface.Gravel,BikeKit.Road));
        Assert.True(RoadDynamics.Rolling(RoadSurface.Asphalt,BikeKit.Gravel)>RoadDynamics.Rolling(RoadSurface.Asphalt,BikeKit.Road));
    }

    [Fact]
    public void ElevationUsesPassDatumAndStandingIncreasesDrag()
    {
        var pass=Navigation.Start(9);
        var start=new CircuitPosition(Path:pass);
        Assert.True(start.AirDensity()<1.225);
        Assert.True((start with {Path=pass.Travel(pass.Remaining()-1)}).AirDensity()<start.AirDensity());
        var steep=Enumerable.Range(0,2000).Select(i=>Navigation.Start(6).Travel(i)).First(p=>p.Grade()>6);
        var hill=new CircuitPosition(Speed:5,Path:steep);
        Assert.True(hill.Advance(350,75,175,rpm:60).Speed<hill.Advance(350,75,175,rpm:95).Speed);
        Assert.True((hill with {Kit=BikeKit.Climbing}).Advance(350,75,175).Speed>hill.Advance(350,75,175).Speed);
        var flat=new CircuitPosition(Speed:12,Path:Navigation.Start(10));
        Assert.True((flat with {Kit=BikeKit.Aero}).Advance(300,75,175).Speed>flat.Advance(300,75,175).Speed);
    }
}
