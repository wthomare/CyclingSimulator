using CyclingSimulator.Infrastructure;
using Xunit;

namespace CyclingSimulator.Tests;
public class FtmsTests
{
    [Fact]
    public void RequiresAdvertisedModeAndSmallReachableSteps()
    {
        byte[] erg = [0,0,0,0,8,0,0,0], range = [20,0,100,0,5,0];
        Assert.Null(FtmsBench.FromFeatures(true, erg, range));
        Assert.Null(FtmsBench.FromFeatures(false, [], range));
        Assert.Null(FtmsBench.FromFeatures(false, erg, [30,0,100,0,1,0]));
        Assert.Null(FtmsBench.FromFeatures(false, erg, [20,0,23,0,5,0]));
        Assert.Null(FtmsBench.FromFeatures(false, erg, [20,0,100,0,0,0]));
        var plan = FtmsBench.FromFeatures(false, erg, range)!;
        Assert.Equal(new byte[] {5,20,0}, plan.Minimum);
        Assert.Equal(new byte[] {5,30,0}, plan.Second);
    }

    [Fact]
    public void GradeUsesHundredthsAndReplyMatchesOpcode()
    {
        var plan = FtmsBench.FromFeatures(true, [0,0,0,0,0,0x20,0,0], [])!;
        Assert.Equal(new byte[] {0x11,0,0,20,0,35,0}, plan.Second);
        Assert.False(FtmsBench.IsResponse([0x80,5,1], 0x11));
        Assert.False(FtmsBench.IsResponse([0x80,5], 5));
        Assert.True(FtmsBench.IsResponse([0x80,5,5], 5));
    }
}
