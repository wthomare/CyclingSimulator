using CyclingSimulator.Infrastructure;
using Dynastream.Fit;
using Xunit;

namespace CyclingSimulator.Tests;

public class WorkoutFitTests
{
    internal static byte[] Fixture(Sport sport = Sport.Cycling, ushort count = 2,
        ushort secondIndex = 1, uint repeatStart = 0, bool activity = false, uint? low = null, uint? high = null)
    {
        using var stream = new MemoryStream();
        var writer = new Encode(ProtocolVersion.V20);
        writer.Open(stream);
        var file = new FileIdMesg();
        file.SetType(activity ? Dynastream.Fit.File.Activity : Dynastream.Fit.File.Workout);
        file.SetManufacturer(Manufacturer.Development);
        file.SetProduct(1);
        writer.Write(file);
        var workout = new WorkoutMesg();
        workout.SetSport(sport);
        workout.SetNumValidSteps(count);
        writer.Write(workout);
        var timed = new WorkoutStepMesg();
        timed.SetMessageIndex(0);
        timed.SetDurationType(WktStepDuration.Time);
        timed.SetDurationValue(60000);
        timed.SetTargetType(low.HasValue ? WktStepTarget.Power : WktStepTarget.Open);
        if (low.HasValue)
        {
            timed.SetTargetValue(0);
            timed.SetCustomTargetValueLow(low);
            timed.SetCustomTargetValueHigh(high);
        }
        writer.Write(timed);
        var repeat = new WorkoutStepMesg();
        repeat.SetMessageIndex(secondIndex);
        repeat.SetDurationType(WktStepDuration.RepeatUntilStepsCmplt);
        repeat.SetDurationValue(repeatStart);
        repeat.SetTargetType(WktStepTarget.Open);
        repeat.SetTargetValue(3);
        writer.Write(repeat);
        writer.Close();
        return stream.ToArray();
    }

    [Fact]
    public void DecodesACompleteWorkout() => Assert.Equal(new WorkoutFitSummary(2, 1, true), WorkoutFit.Inspect(Fixture()));

    [Fact]
    public void UnspecifiedSportKeepsCalendarProvenance() =>
        Assert.False(WorkoutFit.Inspect(Fixture(sport: Sport.Generic)).CyclingDeclared);

    [Fact]
    public void RejectsCrcTruncationAndTrailingData()
    {
        byte[] file = Fixture();
        Assert.Throws<InvalidDataException>(() => WorkoutFit.Inspect(file[..^1]));
        Assert.Throws<InvalidDataException>(() => WorkoutFit.Inspect([..file, 0]));
        file[^1] ^= 0x7f;
        Assert.Throws<InvalidDataException>(() => WorkoutFit.Inspect(file));
    }

    [Fact]
    public void RejectsContradictoryOrIncompleteSteps()
    {
        foreach (var file in new[] { Fixture(sport: Sport.Running), Fixture(count: 3), Fixture(secondIndex: 0),
                                     Fixture(repeatStart: 1), Fixture(activity: true) })
            Assert.Throws<InvalidDataException>(() => WorkoutFit.Inspect(file));
    }
}
