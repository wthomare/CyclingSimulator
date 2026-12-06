namespace CyclingSimulator.Core;

public sealed record AthleteProfile(double HeightCm, double MassKg, string Avatar, int FtpWatts,
    int RestingBpm, int MaximumBpm)
{
    public bool IsValid => double.IsFinite(HeightCm) && HeightCm > 0 &&
        double.IsFinite(MassKg) && MassKg > 0 && FtpWatts > 0 &&
        RestingBpm > 0 && MaximumBpm > RestingBpm && Avatar is "unspecified" or "female" or "male";
}
