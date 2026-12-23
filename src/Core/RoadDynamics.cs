namespace CyclingSimulator.Core;

public interface IRoadMotor
{
    double Integrate(double speed,double force,double mass,double seconds);
}

public enum BikeKit { Road, Climbing, Aero, Gravel }
public enum RoadSurface { Asphalt, Rough, Cobbles, Gravel }

public static class RoadDynamics
{
    // Fixed scenery coordinates shared with rendering. Route direction never moves a sector.
    public static RoadSurface Surface(int link,double offset) => (link,offset) switch
    {
        (4 or 5 or 6 or 7, >=350 and <900) => RoadSurface.Rough,
        (8 or 9 or 10 or 11, >=3600 and <4300 or >=9000 and <9650) => RoadSurface.Rough,
        (0 or 2 or 14 or 17 or 20 or 23, >=850 and <1050) => RoadSurface.Cobbles,
        (15 or 18 or 21 or 17 or 23, >=1500 and <2200) => RoadSurface.Gravel,
        (24 or 25 or 26 or 27, >=4500 and <5800) => RoadSurface.Rough,
        (25 or 27, >=10400 and <11100) => RoadSurface.Gravel,
        (24 or 26, >=17500 and <17800) => RoadSurface.Cobbles,
        _ => RoadSurface.Asphalt
    };

    // Gameplay coefficients, not measured tyre data.
    public static double Rolling(RoadSurface surface,BikeKit kit) => (surface,kit==BikeKit.Gravel) switch
    {
        (RoadSurface.Rough,true) => .0048, (RoadSurface.Rough,false) => .0058,
        (RoadSurface.Cobbles,true) => .008, (RoadSurface.Cobbles,false) => .012,
        (RoadSurface.Gravel,true) => .009, (RoadSurface.Gravel,false) => .016,
        (_,true) => .0044, _ => .0035
    };
    internal static double Grip(RoadSurface surface,bool wide) => surface switch
    {
        RoadSurface.Rough => wide ? .97 : .91,
        RoadSurface.Cobbles => wide ? .85 : .72,
        RoadSurface.Gravel => wide ? .78 : .58,
        _ => 1
    };

    public static double AirDensity(double altitude) =>
        1.225*Math.Pow(1-2.25577e-5*Math.Clamp(altitude,-500,6000),4.25588);

    public static double Draft(double gap,double pacerSpeed)
    {
        if(gap is not (>1 and <12) || !(pacerSpeed>0)) return 0;
        // Move out of the wake to pass. Ramp smoothly to peak savings at a 2.5 m centre gap.
        return .32*Math.Clamp((gap-1)/1.5,0,1)*Math.Pow(Math.Min(1,(12-gap)/9.5),2)
            *Math.Min(1,pacerSpeed/6);
    }

    internal static (double Mass,double Cda) Rider(double kg,double cm,BikeKit kit)
    {
        double mass=(double.IsFinite(kg) ? Math.Clamp(kg,25,300) : 75)+8.5;
        if(!double.IsFinite(cm)) cm=175;
        double cda=Math.Clamp(.32*cm/175*Math.Sqrt(mass/83.5),.22,.55);
        return kit switch
        {
            BikeKit.Climbing => (mass-.8,cda*1.012),
            BikeKit.Aero => (mass+.9,cda*.949),
            BikeKit.Gravel => (mass+2,cda*1.06),
            _ => (mass,cda)
        };
    }

    internal static double Step(double speed,Navigation? cursor,double metres,double power,
        double mass,double cda,double dt,BikeKit kit,double draft,double stand,IRoadMotor? motor=null)
    {
        double grade=(cursor?.Grade() ?? CircuitPosition.Grade(metres))/100;
        double rho=cursor is {} p ? AirDensity(p.Way().Road.Datum+p.Height()) : 1.225;
        var surface=cursor is {} path ? Surface(path.Link,path.Offset) : RoadSurface.Asphalt;
        double resistance=mass*9.81*(grade+Rolling(surface,kit))/Math.Sqrt(1+grade*grade);
        double dragFactor=.5*rho*cda*(1-draft);
        double inertia=kit switch { BikeKit.Climbing=>1, BikeKit.Aero=>1.35, BikeKit.Gravel=>1.6, _=>1.2 };
        double Acceleration(double v)
        {
            double drive=Math.Min(.45*mass*9.81,.975*power/Math.Max(.65,v));
            double drag=dragFactor*(1-.14*RidingPose.Tuck(grade*100,v)+.18*stand)*v*v;
            return (drive-resistance-drag)/(mass+inertia);
        }
        double midpoint=Math.Max(0,speed+Acceleration(speed)*dt*.5);
        double acceleration=Acceleration(midpoint);
        double next=Math.Max(0,motor?.Integrate(speed,acceleration*(mass+inertia),mass+inertia,dt)
            ?? speed+acceleration*dt);
        return cursor is {} road ? Math.Min(next,road.Limit(kit)) : next;
    }

    public const int DefaultDifficulty=25;
    public static double TrainerGrade(double slope,int difficulty) =>
        double.IsFinite(slope) ? Math.Clamp(slope*Math.Clamp(difficulty,0,100)/100,-2,2) : 0;
}
