namespace CyclingSimulator.Core;

// Presentation only. Never feed pose or weather back into trainer commands.
public readonly record struct RideClimate(double Day,double Dusk,double Storm,double SunHeight)
{
    public static RideClimate At(double seconds,int timeMode,int skyMode)
    {
        double cycle=timeMode switch {1=>.25,2=>.5,3=>0,_=>seconds/1440};
        double height=-Math.Cos(Math.Tau*cycle);
        double day=Ease((height+.22)/.61);
        double dusk=Ease(1-Math.Abs(height)/.32);
        double front=.55*Math.Cos(seconds*Math.Tau/317)+.45*Math.Cos(seconds*Math.Tau/523);
        double storm=skyMode switch {1=>0,2=>1,_=>Ease((front+.14)/.93)};
        return new(day,dusk,storm,height);
    }
    private static double Ease(double t){t=Math.Clamp(t,0,1);return t*t*(3-2*t);}
}

public sealed class RideExpression
{
    private double speed,elapsed,recovery,burst,upshift;
    public static bool Climbing(double grade,double wattsPerKg)=>grade>3 && wattsPerKg>=2.7;
    // Simulate shifting up only in virtual mode. Real cadence always
    // remains the source of the crank angle when a sensor is attached.
    public double Cadence(double measured,double dt,bool simulated,bool active,bool safe,
        double velocity,double grade,double wattsPerKg)
    {
        if(!simulated || !active || measured<=0)
        {
            upshift=0;
            return measured;
        }
        bool climbing=Climbing(grade,wattsPerKg);
        bool launching=wattsPerKg>=4.15 && burst<12;
        bool shift=safe && velocity>=7/3.6 && (climbing || launching);
        upshift+=Math.Clamp((shift ? 1 : 0)-upshift,-Math.Clamp(dt,0,.1)/1.9,Math.Clamp(dt,0,.1)/1.35);
        double eased=upshift*upshift*(3-2*upshift);
        return measured+(Math.Min(measured,64)-measured)*eased;
    }
    public double Surge {get;private set;}
    public double Sprint {get;private set;}
    public double Impact {get;private set;}
    public double Stretch {get;private set;}
    public double Standing {get;private set;}
    public void Advance(double dt,double metres,double velocity,double rpm,double wattsPerKg,
        double climbStand,RoadSurface surface,bool active,bool safe)
    {
        dt=Math.Clamp(dt,0,.1);
        double Filter(double a,double b,double rate)=>a+(b-a)*(1-Math.Exp(-rate*dt));
        double Push(double x)=>Math.Clamp(x,0,1);
        double accel=Push((velocity-speed)/1.4);
        speed=Filter(speed,velocity,1.9);
        bool pedalling=active && rpm>15;
        if(!active) speed=velocity;
        Surge=Filter(Surge,pedalling ? accel*Push(wattsPerKg/3) : 0,4);
        burst=pedalling && wattsPerKg>3.7 ? Math.Min(15,burst+dt) : Math.Max(0,burst-2*dt);
        double attack=pedalling && safe ? Push((wattsPerKg-3.7)/1.12)*Push((rpm-31)/24)*Push((15-burst)/4) : 0;
        Sprint=Filter(Sprint,attack,attack>Sprint ? 3.2 : 1.65);
        // A four-rpm dead band prevents oscillation on noisy cadence data.
        bool inBand=pedalling && safe && velocity>=7/3.6 && rpm>30 && rpm<(Standing>0 ? 77 : 73);
        Standing=inBand ? Math.Max(climbStand,Push((Sprint-.16)/.68)) : 0;
        double rough=surface switch {RoadSurface.Cobbles=>1,RoadSurface.Gravel=>.72,RoadSurface.Rough=>.48,_=>.085};
        double wave=.58*Math.Sin(4.1*metres)+.29*Math.Sin(7.7*metres+.8)+.13*Math.Sin(15*metres);
        Impact=Filter(Impact,active ? rough*Push(velocity/4)*wave : 0,34);
        if(pedalling) elapsed+=dt;
        bool relax=pedalling && safe && Standing==0 && wattsPerKg<3.1 && velocity>2;
        recovery=Filter(recovery,relax ? 1 : 0,4);
        double phase=Math.Clamp((elapsed%96-80)/8,0,1);
        Stretch=recovery*Math.Pow(Math.Sin(Math.PI*phase),2);
    }
}
