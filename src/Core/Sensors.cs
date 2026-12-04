namespace CyclingSimulator.Core;

public enum TrainerMode { ErgWatts, GradePercent, ResistancePercent }
public enum ControlState { Disconnected, Suspended, Active }
public enum MeasurementSource { Virtual, Bluetooth }
public sealed record TrainerSample(TimeSpan ReceivedAt, double? Watts, double? CadenceRpm,
    double? SpeedKph, MeasurementSource Source);
public sealed record HeartRateSample(TimeSpan ReceivedAt, int Bpm, MeasurementSource Source);
public sealed record OperatingRange(double Minimum, double Maximum, double MaxChangePerSecond);

public interface ITrainer
{
    ControlState State { get; }
    IReadOnlyDictionary<TrainerMode, OperatingRange> Capabilities { get; }
    TrainerSample? Latest { get; }
    bool TryResume();
    bool TrySetTarget(TrainerMode mode, double value);
    void Pause();
}

public interface IHeartRateSensor
{
    HeartRateSample? Latest { get; }
}

public static class SensorSafety
{
    // Provisional bench settings. All times use the same monotonic session origin.
    public static readonly TimeSpan MaximumAge = TimeSpan.FromSeconds(2);
    public static bool CanLoad(TrainerSample? sample, TimeSpan now) =>
        sample is { CadenceRpm: >= 50 and <= 250 } && sample.ReceivedAt <= now &&
        now - sample.ReceivedAt <= MaximumAge;

    public static double Approach(double current, double target, OperatingRange range, TimeSpan elapsed)
    {
        target = Math.Clamp(target, range.Minimum, range.Maximum);
        // A delayed worker must never catch up by applying a large step.
        double step = range.MaxChangePerSecond * Math.Clamp(elapsed.TotalSeconds, 0, 0.25);
        return current + Math.Clamp(target - current, -step, step);
    }
}
