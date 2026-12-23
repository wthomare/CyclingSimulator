using CyclingSimulator.Core;
using Xunit;

public class CrankMotionTests
{
    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void VirtualStartUsesRollingWheelBeforeReachingSelectedCadence(int hz)
    {
        var crank=new CrankMotion();
        for(int i=0;i<hz;i++) crank.Advance(85,0,true,true,1d/hz);
        Assert.Equal(0,crank.Phase);
        for(int i=1;i<=9*hz;i++)
        {
            double before=crank.Rpm;
            double wheel=.55*i/hz;
            crank.Advance(85,wheel,true,true,1d/hz);
            Assert.InRange(crank.Rpm,before,Math.Min(85,wheel*25));
            Assert.True(crank.Rpm-before<=34d/hz+.001);
            if(i==2*hz) Assert.InRange(crank.Rpm,23,27);
        }
        Assert.InRange(crank.Rpm,84.99,85);
    }

    [Fact]
    public void SensorCadenceIsIndependentOfRoadSpeedAndPauseFreezesPhase()
    {
        var crank=new CrankMotion();
        for(int i=0;i<180;i++) crank.Advance(92,.12,false,true,1d/60);
        Assert.InRange(crank.Rpm,91.99,92);
        double angle=crank.Phase;
        crank.Advance(92,5,false,false,.1);
        Assert.Equal(angle,crank.Phase);
        Assert.Equal(0,crank.Rpm);
        crank.Advance(92,5,false,true,.02);
        Assert.InRange(crank.Rpm,1,4);
    }

    [Fact]
    public void FreewheelReleasesProgressivelyAndRestartDoesNotJump()
    {
        var crank=new CrankMotion();
        for(int i=0;i<240;i++) crank.Advance(85,8,true,true,1d/60);
        crank.Advance(0,8,true,true,.02);
        Assert.InRange(crank.Rpm,70,85);
        for(int i=0;i<100;i++) crank.Advance(0,8,true,true,.02);
        Assert.Equal(0,crank.Rpm);
        Assert.InRange(Math.Abs(Math.Cos(crank.Phase)),0,1e-6);
        crank.Advance(85,8,true,true,.02);
        Assert.InRange(crank.Rpm,.1,.7);
    }

    [Fact]
    public void SpeedMatchesInterpolatedWheelDistance()
    {
        foreach(var (a,b) in new[]{(0d,4d),(12d,6d),(10d,0d)})
        for(int i=1;i<100;i++)
        {
            double t=i*.01,h=1e-5;
            double v=(WheelMotion.Distance(3,a,b,t+h)-WheelMotion.Distance(3,a,b,t-h))/(2*h);
            Assert.Equal(v,WheelMotion.Speed(3,a,b,t),7);
        }
    }
}
