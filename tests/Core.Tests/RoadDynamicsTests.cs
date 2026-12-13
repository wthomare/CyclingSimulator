using CyclingSimulator.Core;
using Xunit;

namespace CyclingSimulator.Tests;

public class RoadDynamicsTests
{
    [Theory]
    [InlineData(6,25,1.5)]
    [InlineData(-5,25,-1.25)]
    [InlineData(14,100,2)]
    [InlineData(-12,50,-2)]
    [InlineData(5,0,0)]
    [InlineData(double.NaN,100,0)]
    public void ScalesOnlyTrainerSlope(double slope,int factor,double expected) =>
        Assert.Equal(expected,RoadDynamics.TrainerGrade(slope,factor),6);

    [Fact]
    public void CoastingLosesKineticEnergyOnFlatAndGainsOnDescent()
    {
        var flat=new CircuitPosition(Speed:8,Path:Navigation.Start(10));
        var coast=flat.Advance(0,75,175);
        Assert.InRange(coast.Speed,7.77,7.87);
        Assert.Equal(coast,flat.Advance(double.NaN,75,175));
        Assert.Equal(coast,flat.Advance(200,75,175,false));
        var uphill=Navigation.Start(9).Travel(1400);
        Assert.True(uphill.Grade()>1);
        Assert.True((flat with {Path=uphill.Turn(),Speed=1}).Advance(0,75,175).Speed>1);
        Assert.True((flat with {Path=uphill,Speed=1}).Advance(0,75,175).Speed<1);
        Assert.InRange((flat with {Speed=0}).Advance(2500,75,175).Speed,0.1,4.42);
    }
}
