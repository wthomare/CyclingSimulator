using CyclingSimulator.Core;
using Xunit;

namespace CyclingSimulator.Tests;
public class SafetyTests
{
    [Theory]
    [InlineData(-1, 85, false)]
    [InlineData(0, 0, false)]
    [InlineData(0, 49, false)]
    [InlineData(2000, 50, true)]
    [InlineData(2001, 85, false)]
    [InlineData(0, 500, false)]
    public void FreshnessAndCadenceAreRequired(int ageMs, int rpm, bool allowed)
    {
        var sample = new TrainerSample(TimeSpan.Zero, null, rpm, null, MeasurementSource.Virtual);
        Assert.Equal(allowed, SensorSafety.CanLoad(sample, TimeSpan.FromMilliseconds(ageMs)));
        Assert.False(SensorSafety.CanLoad(null, TimeSpan.Zero));
    }

    [Theory]
    [InlineData(0, 1000, 20, 5)]
    [InlineData(20, -100, 1, 15)]
    [InlineData(10, 500, 0, 10)]
    public void BoundSlewAfterSchedulerDelay(double current, double request, int seconds, double expected) =>
        Assert.Equal(expected, SensorSafety.Approach(current, request, new(0, 100, 20), TimeSpan.FromSeconds(seconds)));
}
