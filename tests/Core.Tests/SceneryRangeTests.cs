using CyclingSimulator.Core;
using Xunit;

public class SceneryRangeTests
{
    [Fact]
    public void DistanceDoublesWithoutClippingRoadsOrChangingHorizonContrast()
    {
        var low=SceneryRange.For(0,false,0);
        var high=SceneryRange.For(1,false,0);
        var ultra=SceneryRange.For(2,false,0);
        Assert.False(low.Structures);
        Assert.True(high.Structures && ultra.Structures);
        Assert.Equal(1450f,low.Road);
        Assert.Equal(2175f,high.Road);
        Assert.Equal(2900f,ultra.Road);
        Assert.Equal(1460f,ultra.Portal);
        Assert.Equal(1700f,ultra.Landmark);
        foreach(var range in new[]{low,high,ultra})
        {
            // Half a 300 m road tile can protrude past its centre.
            Assert.True(range.Road+150<range.Far);
            Assert.Equal(low.FogDensity*low.Road,range.FogDensity*range.Road,5);
        }
    }

    [Fact]
    public void AutoRetainsRouteMarkersAndRestoresRangeAfterSlowFrames()
    {
        var budget=new FrameBudget();
        SceneryRange Auto()=>SceneryRange.For(budget.Step==2 ? 0 : 1,true,budget.Step);
        Assert.Equal(2,Auto().Tier);
        for(int i=0;i<110;i++) budget.Sample(.03);
        Assert.Equal(1,Auto().Tier);
        for(int i=0;i<110;i++) budget.Sample(.03);
        Assert.Equal(0,Auto().Tier);
        Assert.True(Auto().Structures);
        for(int i=0;i<2400;i++) budget.Sample(1d/60);
        Assert.Equal(2,Auto().Tier);
    }
}
