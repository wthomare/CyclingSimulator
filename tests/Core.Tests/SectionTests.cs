using CyclingSimulator.Core;
using Xunit;

namespace CyclingSimulator.Tests;

public class SectionTests
{
    [Fact]
    public void PowerUsesThreeDifferentConsecutiveSecondsIncludingZero()
    {
        var power=new ThreeSecondPower();
        power.Add(1,150);
        power.Add(1,600);
        power.Add(2,0);
        Assert.Null(power.Average);
        power.Add(3,180);
        Assert.Equal(110,power.Average);
        power.Add(4,300);
        Assert.Equal(160,power.Average);
        power.Add(6,270);
        Assert.Null(power.Average);
        power.Add(7,null);
        power.Add(8,350);
        power.Add(9,200);
        Assert.Null(power.Average);
        power.Add(10,double.NaN);
        Assert.Null(power.Average);
    }

    static CircuitPosition Position(int link,double s,int sign=1)=>new(s,10,Path:new(0,link,s,sign));

    [Fact]
    public void OneDirectionAndOneTracePerRoad()
    {
        int count=0;
        for(int i=0;i<RoadBook.Roads.Count;i++)
        {
            if(TimedSection.For(i) is not {} s) continue;
            count++;
            Assert.True(s.Start>0 && s.Length>0 && s.Finish<=RoadBook.Roads[i].Length);
            Assert.Equal(s.Length,s.Mark(s.MarkCount));
        }
        Assert.Equal(20,count);
        Assert.Null(TimedSection.For(-1));
    }

    [Fact]
    public void InterpolateAtBothGatesAndIncludeStops()
    {
        var watch=new SectionWatch([]);
        Passage? final=null;
        for(int x=195;x<=595;x+=10)
        {
            if(x==305) watch.Advance(Position(0,x),Position(0,x),0);
            final=watch.Advance(Position(0,x),Position(0,x+10),x==195 ? 100 : x==595 ? 300 : 200);
        }
        Assert.NotNull(final);
        Assert.Equal(41,final.Seconds,5);
        Assert.Equal(8000.0/41,final.Watts,5);
        Assert.Equal(2.5,final.Times[0]);
        Assert.Equal(5,final.At(50));
        Assert.Equal(21,final.At(200));
        Assert.Equal(39.75,final.At(387.5));
        for(double d=0;d<=400;d+=.5) Assert.Equal(d,final.DistanceAt(final.At(d)),6);
        Assert.Equal(TimingPhase.Complete,watch.Display!.Phase);
        Assert.Null(watch.Display.Gap);
    }

    [Fact]
    public void CompareWithFastestAtSameDistance()
    {
        var baseline=new Passage(0,Enumerable.Range(1,16).Select(n=>n*3.0).ToArray(),200);
        var watch=new SectionWatch([baseline,baseline with { Times=baseline.Times.Select(x=>x+5).ToArray() }]);
        for(int x=100;x<600;x+=10)
        {
            watch.Advance(Position(0,x),Position(0,x+10),240);
            if(x==100) Assert.Equal(TimingPhase.Approach,watch.Display!.Phase);
            if(x==390) Assert.Equal(-4,watch.Display!.Gap);
        }
        Assert.True(watch.Display!.Improved);
        Assert.Equal(-8,watch.Display.Gap);
        watch.Interrupt();
        watch.Advance(Position(0,193),Position(0,201),200);
        Assert.Equal(40,watch.Display!.Best);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void NeverInventACompleteAttempt(int interruption)
    {
        var watch=new SectionWatch([]);
        for(int x=190;x<610;x+=10)
        {
            if(x==300 && interruption==0) watch.Interrupt();
            int sign=x==300 && interruption==1 ? -1 : 1;
            var watts=x==300 && interruption==2 ? null : (double?)255;
            var end=Position(0,x+10,sign);
            if(x==300 && interruption==3) end=end with {Metres=x+90};
            Assert.Null(watch.Advance(Position(0,x,sign),end,watts));
        }
        Assert.Null(watch.Display);
    }

    [Theory]
    [InlineData(6)]
    [InlineData(7)]
    [InlineData(8)]
    [InlineData(9)]
    public void SummitIncludesLastPartialSplitAndReverses(int route)
    {
        var watch=new SectionWatch([]);
        var rider=new CircuitPosition(Path:Navigation.Start(route));
        var s=TimedSection.For(rider.Path!.Value.Link)!;
        Passage? result=null;
        int n=0;
        while(rider.Path!.Value.Sign==1 && ++n<20000)
        {
            var next=rider.Advance(265,75,175);
            result=watch.Advance(rider,next,265);
            rider=next;
        }
        Assert.NotNull(result);
        Assert.Equal(s.MarkCount,result.Times.Length);
        Assert.Equal(265,result.Watts,5);
        Assert.InRange(result.Seconds,n-1,n);
        Assert.Equal(result.Seconds,result.At(s.Length));
        Assert.Equal(s.Length-1,result.DistanceAt(result.At(s.Length-1)),5);
        Assert.False(watch.Display!.Improved);
    }
}
