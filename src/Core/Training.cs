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
    double ClimbWatts = 0, int ClimbSamples = 0, int? FtpAtStart = null)
{
    public const double Radius = 110;
    public const double Length = 2 * Math.PI * Radius;
    public static double Elevation(double metres) => 4 * Math.Sin(metres / Radius);
    public static double Grade(double metres) => 400 / Radius * Math.Cos(metres / Radius);
    public double Slope() => Path?.Grade() ?? Grade(Metres);
    public double Height() => Path?.Height() ?? Elevation(Metres);
    public CircuitPosition Advance(double watts, double massKg, double heightCm, bool measured=true)
    {
        var cursor=Path;
        double mass = Math.Clamp(massKg, 25, 300) + 8.5;
        double speed = Speed, metres = Metres, ascent = Ascent;
        double cda = Math.Clamp(0.32 * heightCm / 175 * Math.Sqrt(mass / 83.5), 0.22, 0.55);
        for (int i = 0; i < 30; i++)
        {
            double grade = (cursor?.Grade() ?? Grade(metres)) / 100;
            double drive = 0.975 * Math.Clamp(watts, 0, 3000) / Math.Max(1, speed);
            double aero=1-0.14*RidingPose.Tuck(grade*100,speed);
            double drag = 0.5 * 1.225 * cda * aero * speed * speed;
            double gravity=mass*9.81*(grade+0.0035)/Math.Sqrt(1+grade*grade);
            double next = Math.Max(0, speed + (drive - drag - gravity) / (30 * mass));
            if(cursor is {} road) next=Math.Min(next,road.Limit());
            double end = metres + (speed + next) / 60;
            if(cursor is {} before)
            {
                var after=before.Travel(end-metres);
                if(before.Summit() && after.Sign<0)
                {
                    ascent+=Math.Max(0,before.Way().Road.At(before.Way().Road.Length).Centre.Y-before.Height());
                    next=0;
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
        return new(metres,speed,ascent,cursor,up ? ClimbWatts+(count ? watts : 0) : 0,up ? ClimbSamples+(count ? 1 : 0) : 0,FtpAtStart);
    }
}
