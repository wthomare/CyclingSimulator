using CyclingSimulator.Core;
using Xunit;

public class VisualMotionTests
{
    [Fact]
    public void InterpolationPreservesRecordedDistanceAndCoastingLevelsPedals()
    {
        foreach(var (a,b) in new[]{(0,20),(11,6),(26,0),(12,12)})
        {
            double previous=0;
            for(int i=0;i<=60;i++)
            {
                double next=WheelMotion.Distance(6,a,b,i/60d);
                Assert.InRange(next,previous,6);
                previous=next;
            }
            Assert.Equal(6,previous);
        }
        double phase=WheelMotion.Pedal(0,90,8,.25);
        Assert.Equal(Math.PI*.75,phase,8);
        Assert.Equal(phase,WheelMotion.Pedal(phase,0,0,.2));
        for(int i=0;i<120;i++) phase=WheelMotion.Pedal(phase,0,10,1d/60);
        Assert.Equal(1.5*Math.PI,phase,8);
    }
    [Fact]
    public void BudgetResistsStallsAndRecoversSlowly()
    {
        var b=new FrameBudget();
        for(int i=0;i<200;i++) b.Sample(i==42 ? 2 : 1d/60);
        Assert.Equal(1,b.Scale);
        for(int i=0;i<400;i++) b.Sample(1d/40);
        Assert.Equal(.8f,b.Scale);
        for(int i=0;i<600;i++) b.Sample(1d/60);
        Assert.Equal(.8f,b.Scale);
        for(int i=0;i<1500;i++) b.Sample(1d/60);
        Assert.Equal(1,b.Scale);
    }
    [Fact]
    public void DescentIsSmoothedAndRollIsLimited()
    {
        var m=new CameraMotion();
        var first=m.Follow(23,-10,.6,.016);
        Assert.InRange(first.Rush,.001,.1);
        Assert.True(first.Rush>m.Follow(23,0,0,.016).Rush);
        for(int i=0;i<300;i++) m=m.Follow(23,-10,.6,1d/60);
        Assert.InRange(m.Bank,.06,.062);
        Assert.InRange(m.Rush,.99,1);
        for(int i=0;i<300;i++) m=m.Follow(0,0,0,1d/60);
        Assert.InRange(m.Rush,0,1e-5);
    }
    [Fact]
    public void SummitMustBePassedAndTurnAroundIsNotARecord()
    {
        for(int i=6;i<10;i++)
        {
            var p=Navigation.Start(i);
            p=p.Travel(p.Remaining()-5);
            var from=new CircuitPosition(999,Path:p);
            Assert.Equal(Milestone.Summit,RideMilestones.Crossed(from,new(1005,Path:p.Travel(6)),0,0,0));
            Assert.Equal(Milestone.None,RideMilestones.Crossed(from,new(999,Path:p with {Sign=-1}),0,0,0));
        }
        Assert.Equal(Milestone.Workout,RideMilestones.Crossed(new(999),new(1001),1,2,2));
        Assert.Equal(Milestone.Interval,RideMilestones.Crossed(new(999),new(1001),1,2,3));
        Assert.Equal(Milestone.Kilometre,RideMilestones.Crossed(new(999),new(1001),1,1,2));
        Assert.Equal(Milestone.None,RideMilestones.Crossed(new(),new(1900),0,1,2));
    }
}
