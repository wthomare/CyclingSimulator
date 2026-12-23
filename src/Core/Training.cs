namespace CyclingSimulator.Core;

public sealed record Interval(string Name, double Length, bool Distance, int? Watts, int? Cadence = null);
public enum FtpTest { None, Twenty, Ramp }
public sealed record TrainingPlan(string Name, Interval[] Steps, int Ftp, FtpTest Test = FtpTest.None, string? TredictId=null)
{
    public static TrainingPlan Example(int ftp)
    {
        var steps = new List<Interval> { new("Échauffement", 180, false, ftp * 55 / 100) };
        for (int i = 1; i <= 3; i++)
        {
            steps.Add(new($"Effort {i}/3", 600, false, ftp * 85 / 100));
            if (i < 3) steps.Add(new("Récupération", 120, false, ftp / 2));
        }
        steps.Add(new("Retour au calme", 120, false, ftp / 2));
        return new("3 × 10 min · tempo", steps.ToArray(), ftp);
    }
}

public sealed record TrainingProgress(int Index = 0, double Progress = 0, int Intensity = 100,
    int InRange = 0, int Observed = 0, int Passed = 0, int Scored = 0, int MissingPower = 0)
{
    public int? Target(TrainingPlan plan) => Index < plan.Steps.Length && plan.Steps[Index].Watts is int w
        ? (int)Math.Round(w * Intensity / 100.0) : null;

    // One call per recorded active second. A pause or a gap never advances a step.
    public TrainingProgress Advance(TrainingPlan plan, double metres, double? watts)
    {
        if (Index >= plan.Steps.Length) return this;
        var step = plan.Steps[Index];
        var target = Target(plan);
        int hit = InRange + (target is {} goal && watts is {} w && Math.Abs(w - goal) <= goal * 0.1 ? 1 : 0);
        int count = Observed + 1;
        double next = Progress + (step.Distance ? metres : 1);
        int missing = MissingPower + (watts is null ? 1 : 0);
        if (next < step.Length) return this with { Progress = next, InRange = hit, Observed = count, MissingPower = missing };
        return this with { Index = Index + 1, Progress = 0, InRange = 0, Observed = 0, MissingPower = missing,
            Passed = Passed + (target.HasValue && hit >= 0.8 * count ? 1 : 0), Scored = Scored + (target.HasValue ? 1 : 0) };
    }
}

// A null path preserves the original 0.3.x circle for existing checkpoints.
public sealed record CircuitPosition(double Metres = 0, double Speed = 0, double Ascent = 0, Navigation? Path = null,
    double ClimbWatts = 0, int ClimbSamples = 0, int? FtpAtStart = null,
    BikeKit Kit=BikeKit.Road,double PacerKmh=0,double Gap=0,double PacerSpeed=0)
{
    public const double Radius = 110;
    public const double Length = 2 * Math.PI * Radius;
    public static double Elevation(double metres) => 4 * Math.Sin(metres / Radius);
    public static double Grade(double metres) => 400 / Radius * Math.Cos(metres / Radius);
    public double Slope() => Path?.Grade() ?? Grade(Metres);
    public double Height() => Path?.Height() ?? Elevation(Metres);
    public RoadSurface Surface() => Path is {} p ? RoadDynamics.Surface(p.Link,p.Offset) : RoadSurface.Asphalt;
    public double AirDensity() => Path is {} p ? RoadDynamics.AirDensity(p.Height()+p.Way().Road.Datum) : 1.225;
    public double Draft() => PacerKmh>0 && Path.HasValue ? RoadDynamics.Draft(Gap,PacerSpeed) : 0;
    public CircuitPosition Advance(double watts, double massKg, double heightCm, bool measured=true,double rpm=80,IRoadMotor? motor=null)
    {
        var cursor=Path;
        var (mass,cda)=RoadDynamics.Rider(massKg,heightCm,Kit);
        measured &= double.IsFinite(watts) && watts is >=0 and <=3000;
        if(!measured) watts=0;
        bool pacing=Path.HasValue && PacerKmh is >=5 and <=60;
        double gap=pacing ? Gap : 0, pacer=pacing ? PacerSpeed : 0;
        double speed = double.IsFinite(Speed) ? Math.Max(0,Speed) : 0, metres = Metres, ascent = Ascent;
        for (int i = 0; i < 30; i++)
        {
            double stand=cursor is {} road ? RidingPose.Standing(road.Grade(),rpm,watts,massKg) : 0;
            double next=RoadDynamics.Step(speed,cursor,metres,watts,mass,cda,1d/30,Kit,
                pacing ? RoadDynamics.Draft(gap,pacer) : 0,stand,motor);
            if(pacing && cursor is {} lane)
            {
                // A soft pace target. Ease off when the rider falls behind, regroup after a pass.
                double target=PacerKmh/3.6;
                double desired=Math.Clamp(target,Math.Max(0,speed-.7*gap),Math.Max(0,speed+.7*(16-gap)));
                double limit=lane.Travel(Math.Max(0,gap)).Limit(Kit);
                if(lane.Summit() && gap>=lane.Remaining()) limit=0;
                double updated=Math.Min(limit,pacer+Math.Clamp(desired-pacer,-3d/30,2d/30));
                gap+=(pacer+updated-speed-next)/60;
                // The guide waits at the top, then restarts in the downhill direction.
                if(lane.Summit()) gap=Math.Min(gap,lane.Remaining()-(speed+next)/60-1e-5);
                pacer=updated;
            }
            double end = metres + (speed + next) / 60;
            if(cursor is {} before)
            {
                var after=before.Travel(end-metres);
                if(before.Summit() && after.Sign<0)
                {
                    ascent+=Math.Max(0,before.Way().Road.At(before.Way().Road.Length).Centre.Y-before.Height());
                    next=0;
                    if(pacing) { gap=3; pacer=0; }
                }
                else ascent+=Math.Max(0,after.Height()-before.Height());
                cursor=after;
            }
            else ascent += Math.Max(0, Elevation(end) - Elevation(metres));
            metres = end;
            speed = next;
        }
        bool up=cursor is { Sign:1 } c && c.Summit() && c.Offset>=c.Way().Road.Base;
        bool count=up && measured && watts>=0;
        return new(metres,speed,ascent,cursor,up ? ClimbWatts+(count ? watts : 0) : 0,up ? ClimbSamples+(count ? 1 : 0) : 0,FtpAtStart,Kit,PacerKmh,gap,pacer);
    }
}
