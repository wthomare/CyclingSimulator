using System.Numerics;
using CyclingSimulator.Core.Biomechanics;
using Xunit;

public sealed class BiomechanicsTests
{
    [Fact]
    public void LimbsKeepBothLengthsWhenTargetsAreUnreachableOrAtThePole()
    {
        var root=new Vector3(.18f,1.306f,-.239f);
        foreach(var direction in new[]{Vector3.UnitX,Vector3.UnitY,Vector3.UnitZ,Vector3.Normalize(new Vector3(1,-2,3))})
        foreach(float d in new[]{0,.001f,.1f,.25f,.53f,.9f})
        {
            var limb=LimbSolver.Solve(root,root+d*direction,.26f,.288f,direction);
            Assert.Equal(root,limb.Start);
            Assert.InRange(Vector3.Distance(root,limb.Joint),.25999f,.26001f);
            Assert.InRange(Vector3.Distance(limb.End,limb.Joint),.28799f,.28801f);
            Assert.InRange(limb.Flexion,0,MathF.PI);
            Assert.InRange(MathF.Abs(Vector3.Distance(root,limb.End)-Math.Clamp(d,.028f,.548f)),0,.00001f);
        }
    }

    [Fact]
    public void ClaviclePivotsAboutSternumWhenWristGoesBeyondReach()
    {
        var origin=new Vector3(0,1.3f,-.24f);
        var shoulder=origin+.16f*Vector3.UnitX;
        var wrist=origin+new Vector3(.08f,-.55f,-.16f);
        var solved=LimbSolver.Shoulder(origin,shoulder,wrist,.544f);
        Assert.InRange(Vector3.Distance(origin,solved),.15999f,.16001f);
        Assert.InRange(Vector3.Distance(solved,wrist),.54399f,.54401f);
        Assert.Equal(shoulder,LimbSolver.Shoulder(origin,shoulder,origin,.544f));
    }

    [Fact]
    public void ElbowCannotFlipWhenTheBendHintChangesSign()
    {
        var solved=LimbSolver.Solve(Vector3.Zero,-Vector3.UnitY*.41f,.26f,.288f,
            -Vector3.UnitZ,Vector3.UnitZ,.08f);
        Assert.True(solved.Joint.Z>0);
        Assert.InRange(MathF.Abs(MathF.Atan2(solved.Joint.X,solved.Joint.Z)),.079f,.081f);
    }

    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void DrinkingQueuesThroughGripChangesAndBlocksStandingUntilBothHandsReturn(int hz)
    {
        var rider=new RiderSupport();
        double dt=1d/hz;
        for(int i=0;i<hz;i++) {rider.Observe(5,9,true,false,0,.4f,true,dt);rider.Step(dt);}
        Assert.InRange(rider.Left,.1f,.9f);
        rider.Request();
        Assert.True(rider.Pending);
        Assert.False(rider.Drinking);
        var seen=new HashSet<DrinkPhase>();
        int frames=0;
        for(int i=0;i<8*hz;i++)
        {
            bool climbing=frames>hz;
            rider.Observe(6,9,true,climbing,0,.5f,true,dt);
            rider.Step(dt);
            seen.Add(rider.Phase);
            Assert.InRange(rider.LeftLoad,0,1);
            if(!rider.Drinking) continue;
            frames++;
            Assert.True(rider.OnHoods);
            Assert.False(rider.CanStand);
            if(rider.Tilt>0) Assert.Equal(1,rider.Lift);
            if(rider.Phase==DrinkPhase.Sip) Assert.True(rider.LeftLoad>.99f);
        }
        Assert.Equal(Enum.GetValues<DrinkPhase>().Length,seen.Count);
        Assert.InRange(Math.Abs(frames*dt-RiderSupport.Duration),0,dt+.0001);
        Assert.True(rider.CanStand);
        Assert.False(rider.Pending);
    }

    [Fact]
    public void CornerOrStopCancelsPendingDrink()
    {
        foreach(bool moving in new[]{true,false})
        {
            var rider=new RiderSupport();
            for(int i=0;i<25;i++) rider.Observe(-5,12,true,false,0,.5f,true,.1);
            rider.Request();
            Assert.True(rider.Pending);
            rider.Observe(-5,12,moving,false,moving ? .22f : 0,.5f,true,.1);
            Assert.False(rider.Pending);
            Assert.False(rider.Drinking);
        }
    }

    [Fact]
    public void TorqueAndWeightDriveMuscleEffortWithoutInventingPowerInFreewheel()
    {
        var low=PedalLoad.Estimate(210,7,70,1.5f,0,1);
        var high=PedalLoad.Estimate(210,10,70,1.5f,0,1);
        var reverse=PedalLoad.Estimate(210,7,70,1.5f+MathF.PI,0,1);
        Assert.Equal(30,low.TorqueNm,3);
        Assert.True(low.Intensity>high.Intensity);
        Assert.True(low.Intensity>PedalLoad.Estimate(210,7,90,1.5f,0,1).Intensity);
        Assert.Equal(low.RightShare,reverse.LeftShare,5);
        Assert.Equal(1,high.LeftShare+high.RightShare,5);
        Assert.Equal(0,PedalLoad.Estimate(210,0,70,1,1,1).Intensity);
        Assert.Equal(0,PedalLoad.Estimate(0,8,70,1,0,1).TorqueNm);
    }
}
