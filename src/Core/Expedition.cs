namespace CyclingSimulator.Core;

public readonly record struct Expedition(double Metres,double Ascent,TimeSpan Duration)
{
    // Follow the same junction choices as the ride. Include every descent except the last.
    public static IEnumerable<Navigation> Legs(Navigation path)
    {
        if(path.Goal==null) yield break;
        for(int i=0;i<48;i++)
        {
            yield return path;
            if(path.Goal==null) yield break;
            path=path.Travel(path.Remaining());
        }
        throw new InvalidDataException("Guidage sans issue.");
    }

    // Same forces, corners, junction braking and posture as the live simulation.
    // Four midpoint steps per simulated second are sufficient for a planning estimate.
    public static Expedition Estimate(Navigation start,double watts,double kg,double heightCm=175,
        double initialSpeed=0,CancellationToken cancel=default,BikeKit kit=BikeKit.Road)
    {
        if(watts is not (>0 and <=3000)) throw new ArgumentOutOfRangeException(nameof(watts));
        var (mass,cda)=RoadDynamics.Rider(kg,heightCm,kit);
        double speed=double.IsFinite(initialSpeed) ? Math.Max(0,initialSpeed) : 0;
        double metres=0,ascent=0,seconds=0;
        const double dt=.25;
        int count=0;
        foreach(var p in Legs(start))
        {
            var road=p.Way().Road;
            double end=p.Way().Reverse.Entry;
            double up=road.AscentTo(end)-road.AscentTo(p.Offset);
            ascent+=p.Sign>0 ? up : road.At(end).Centre.Y-p.Height()-up;
            metres+=p.Remaining();
            if(double.IsInfinity(seconds)) continue;
            var cursor=p;
            while(cursor.Remaining()>1e-6)
            {
                if((count++ & 255)==0) cancel.ThrowIfCancellationRequested();
                double next=RoadDynamics.Step(speed,cursor,metres,watts,mass,cda,dt,kit,0,
                    RidingPose.Standing(cursor.Grade(),80,watts,kg));
                double delta=(speed+next)*.5*dt;
                // Insufficient power to restart or a prediction beyond a useful planning horizon.
                if(delta<1e-8 || seconds>7*86400) { seconds=double.PositiveInfinity; break; }
                speed=next;
                if(delta>=cursor.Remaining())
                {
                    seconds+=dt*cursor.Remaining()/delta;
                    break;
                }
                seconds+=dt;
                cursor=cursor with {Offset=cursor.Offset+cursor.Sign*delta};
            }
            if(p.Summit()) speed=0;
        }
        return new(metres,ascent,double.IsFinite(seconds) ? TimeSpan.FromSeconds(seconds) : TimeSpan.MaxValue);
    }
}

public readonly record struct RidingPose(double Stand,double Aero,double Lean)
{
    public static double Tuck(double grade,double speed) =>
        Math.Clamp((-grade-2)/4,0,1)*Math.Clamp((speed-8)/5,0,1);

    internal static double Standing(double grade,double rpm,double watts,double kg) =>
        rpm is >=35 and <85 && grade>=5 && watts>=kg*2.7 ? 1 : 0;

    public static RidingPose From(CircuitPosition position,double rpm,double watts,double kg,bool riding)
    {
        if(!riding || position.Path is not {} p) return default;
        var road=p.Way().Road;
        var a=road.At(p.Offset-4).Right;
        var b=road.At(p.Offset+4).Right;
        double bend=(a.X*b.Z-a.Z*b.X)*p.Sign/8;
        var lean=Math.Clamp(Math.Atan(bend*position.Speed*position.Speed/9.81),-.29,.29);
        double stand=Standing(p.Grade(),rpm,watts,kg);
        return new(stand,Tuck(p.Grade(),position.Speed),lean);
    }
}
