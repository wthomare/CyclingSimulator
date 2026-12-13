using CyclingSimulator.Core;
using Xunit;

public class VisualMotionTests
{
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
