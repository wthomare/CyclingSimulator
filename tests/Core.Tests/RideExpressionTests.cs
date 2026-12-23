using CyclingSimulator.Core;
using Xunit;

public class RideExpressionTests
{
    [Theory]
    [InlineData(30)]
    [InlineData(60)]
    [InlineData(120)]
    public void AttackRisesThenSettlesAndHonoursContact(int hz)
    {
        var pose=new RideExpression();
        void Run(int seconds,bool clear)
        {
            for(int i=0;i<hz*seconds;i++)
                pose.Advance(1d/hz,8d*i/hz,8,64,6,0,RoadSurface.Asphalt,true,clear);
        }
        Run(2,false);
        Assert.Equal(0,pose.Standing);
        Run(2,true);
        Assert.InRange(pose.Standing,.98,1);
        Run(16,true);
        Assert.InRange(pose.Sprint,0,.01);
        pose.Advance(.02,0,0,0,0,1,RoadSurface.Cobbles,false,true);
        Assert.Equal(0,pose.Standing);
    }

    [Fact]
    public void ClimbingHasCadenceHysteresisAndNeverOverridesTheTrainer()
    {
        var pose=new RideExpression();
        double Stand(double rpm,double speed=5)
        {
            pose.Advance(.05,0,speed,rpm,4,1,RoadSurface.Asphalt,true,true);
            return pose.Standing;
        }
        Assert.Equal(0,Stand(90));
        Assert.Equal(0,Stand(73));
        Assert.Equal(1,Stand(72));
        Assert.Equal(1,Stand(75));
        Assert.Equal(0,Stand(77));
        Assert.Equal(0,Stand(30));
        Assert.Equal(0,Stand(64,1));
        double cadence=85;
        for(int i=0;i<120;i++) cadence=pose.Cadence(85,1d/60,true,true,true,6,6,3);
        Assert.Equal(64,cadence);
        Assert.Equal(90,pose.Cadence(90,.02,false,true,true,6,6,4));
        for(int i=0;i<120;i++) pose.Advance(1d/60,8d*i/60,8,90,6,0,RoadSurface.Asphalt,true,true);
        Assert.True(pose.Sprint>.9);
        Assert.Equal(0,pose.Standing);
    }

    [Fact]
    public void ReliefIsDistanceBasedAndRestingPostureNeedsAnEasyStraight()
    {
        double Vibration(RoadSurface road,bool clear,out double stretch)
        {
            var pose=new RideExpression();
            double energy=0;
            for(int i=0;i<84*60;i++)
            {
                pose.Advance(1d/60,i*.1,6,82,2,0,road,true,clear);
                energy+=pose.Impact*pose.Impact;
            }
            stretch=pose.Stretch;
            return energy;
        }
        double cobbles=Vibration(RoadSurface.Cobbles,false,out double unsafeRest);
        double smooth=Vibration(RoadSurface.Asphalt,true,out double rest);
        Assert.True(cobbles>50*smooth && smooth>0);
        Assert.Equal(0,unsafeRest);
        Assert.True(rest>.99);
    }

    [Fact]
    public void ClockAndPrecipitationHaveIndependentOverrides()
    {
        Assert.Equal(0,RideClimate.At(0,0,0).Day);
        Assert.Equal(1,RideClimate.At(360,0,0).Dusk,6);
        Assert.Equal(1,RideClimate.At(720,0,0).Day);
        Assert.Equal(0,RideClimate.At(1440,0,0).Day);
        Assert.Equal(1,RideClimate.At(0,0,0).Storm);
        Assert.Equal(0,RideClimate.At(190,0,0).Storm);
        Assert.Equal(0,RideClimate.At(0,2,1).Storm);
        Assert.Equal(1,RideClimate.At(0,2,1).Day);
        Assert.Equal(1,RideClimate.At(190,3,2).Storm);
        Assert.Equal(0,RideClimate.At(190,3,2).Day);
    }
}
