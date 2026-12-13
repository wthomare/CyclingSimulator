namespace CyclingSimulator.Core;

public static class RoadDynamics
{
    // Equivalent wheel inertia contributes to acceleration only, not climbing weight.
    private const double WheelInertiaKg=1.2;
    internal static (double Mass,double Cda) Rider(double kg,double cm)
    {
        double mass=(double.IsFinite(kg) ? Math.Clamp(kg,25,300) : 75)+8.5;
        if(!double.IsFinite(cm)) cm=175;
        return (mass,Math.Clamp(.32*cm/175*Math.Sqrt(mass/83.5),.22,.55));
    }

    internal static double Step(double speed,double grade,double wheelPower,double mass,double cda,double dt=1.0/30)
    {
        double resistance=mass*9.81*(grade+.0035)/Math.Sqrt(1+grade*grade);
        double Acceleration(double v)
        {
            double drive=Math.Min(.45*mass*9.81,wheelPower/Math.Max(.65,v));
            double drag=.5*1.225*cda*(1-.14*RidingPose.Tuck(grade*100,v))*v*v;
            return (drive-resistance-drag)/(mass+WheelInertiaKg);
        }
        double midpoint=Math.Max(0,speed+Acceleration(speed)*dt*.5);
        return Math.Max(0,speed+Acceleration(midpoint)*dt);
    }

    public const int DefaultDifficulty=25;
    public static double TrainerGrade(double slope,int difficulty) =>
        double.IsFinite(slope) ? Math.Clamp(slope*Math.Clamp(difficulty,0,100)/100,-2,2) : 0;
}
