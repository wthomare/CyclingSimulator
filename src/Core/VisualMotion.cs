namespace CyclingSimulator.Core;

// Display-only signals. No simulation or resistance state enters the frame budget.
public sealed class FrameBudget
{
    private double elapsed,healthy;
    private int frames,late;
    public int Step {get;private set;}
    public float Scale=>Step switch {0=>1,1=>.90f,_=>.80f};

    public bool Sample(double seconds)
    {
        if(!double.IsFinite(seconds) || seconds<=0 || seconds>.15) return false;
        elapsed+=seconds;
        frames++;
        if(seconds>.019) late++;
        if(elapsed<3) return false;
        int previous=Step;
        if(late>.18*frames)
        {
            Step=Math.Min(2,Step+1);
            healthy=0;
        }
        else
        {
            healthy=late<.04*frames && elapsed/frames<.0175 ? healthy+elapsed : 0;
            if(healthy>=15 && Step>0) {Step--;healthy=0;}
        }
        elapsed=0;
        frames=late=0;
        return previous!=Step;
    }
}

public readonly record struct CameraMotion(double Rush,double Bank)
{
    public CameraMotion Follow(double speed,double grade,double lean,double seconds)
    {
        double flow=Math.Clamp((speed-4)/13,0,1);
        double target=flow*(.46+.54*Math.Clamp(-grade/6,0,1));
        double t=1-Math.Exp(-Math.Clamp(seconds,0,.1)*3.25);
        return new(Rush+(target-Rush)*t,Bank+(Math.Clamp(lean*.22,-.062,.062)-Bank)*t);
    }
}

public static class WheelMotion
{
    // Monotone cubic interpolation between consecutive one-second samples.
    // Keep the distance and end points exact even across a sudden stop.
    public static double Distance(double metres,double entry,double exit,double fraction)
    {
        double t=Math.Clamp(fraction,0,1);
        double a=Math.Clamp(entry,0,2*metres);
        double b=Math.Clamp(exit,0,2*metres);
        return t*(a*(1-t)*(1-t)+metres*t*(3-2*t)-b*t*(1-t));
    }

    // Derivative of Distance over the one-second telemetry interval.
    public static double Speed(double metres,double entry,double exit,double fraction)
    {
        double t=Math.Clamp(fraction,0,1);
        double a=Math.Clamp(entry,0,2*metres);
        double b=Math.Clamp(exit,0,2*metres);
        return Math.Max(0,a*(1-t)*(1-3*t)+6*metres*t*(1-t)+b*t*(3*t-2));
    }

    public static double Pedal(double phase,double rpm,double speed,double seconds)
    {
        if(rpm>0) return (phase+rpm*Math.Tau*seconds/60)%Math.Tau;
        if(speed<2) return phase;
        // Settle at the next horizontal pair of cranks without turning backwards.
        double ahead=Math.PI/2+Math.Ceiling((phase-Math.PI/2)/Math.PI)*Math.PI-phase;
        return (phase+Math.Min(ahead,seconds*3.6))%Math.Tau;
    }
}

// The virtual trainer reports its selected cadence even before the first
// metre. Use the rolling speed of the rendered wheel and a short starting
// gear until the chosen cadence is reachable. Live cadence stays independent.
public sealed class CrankMotion
{
    private const double Rollout=2.40; // metres per crank revolution in the visual starting gear
    private double coastAngle,coastTime,coastDuration,coastRate;
    private bool coasting;
    public double Phase {get;private set;}
    public double Rpm {get;private set;}

    public void Advance(double cadence,double speed,bool virtualRide,bool active,double seconds)
    {
        if(!active)
        {
            Rpm=0;
            coasting=false;
            return;
        }
        if(!double.IsFinite(seconds) || seconds<=0) return;
        double dt=Math.Min(.1,seconds);
        cadence=double.IsFinite(cadence) ? Math.Clamp(cadence,0,250) : 0;
        speed=double.IsFinite(speed) ? Math.Max(0,speed) : 0;
        if(cadence<=0)
        {
            if(!coasting)
            {
                coasting=true;
                coastRate=Rpm*Math.Tau/60;
                coastTime=0;
                coastDuration=0;
                if(coastRate>0)
                {
                    // Ease into the next horizontal pair of cranks when rolling.
                    // Near a stop avoid rotating a whole extra half-turn.
                    double minimum=coastRate*.13;
                    double target=Math.PI/2+Math.Ceiling((Phase+minimum-Math.PI/2)/Math.PI)*Math.PI;
                    coastAngle=speed>=2 && target-Phase<=coastRate*.53 ? target-Phase : minimum;
                    coastDuration=2*coastAngle/coastRate;
                }
            }
            if(coastTime>=coastDuration) return;
            double remaining=1-coastTime/coastDuration;
            coastTime=Math.Min(coastDuration,coastTime+dt);
            double next=1-coastTime/coastDuration;
            Phase=(Phase+coastAngle*(remaining*remaining-next*next))%Math.Tau;
            Rpm=coastRate*next*60/Math.Tau;
            return;
        }
        coasting=false;
        double goal=virtualRide ? Math.Min(cadence,speed*60/Rollout) : cadence;
        // Limit the first push and soften changes at each new sensor sample.
        // Trapezoidal integration keeps both feet and chain on one continuous phase.
        int steps=(int)Math.Ceiling(dt*120);
        double h=dt/steps;
        double blend=1-Math.Exp(-h/(virtualRide ? .19 : .105));
        for(int i=0;i<steps;i++)
        {
            double before=Rpm;
            double rise=virtualRide ? 34 : 155;
            Rpm+=Math.Clamp((goal-before)*blend,-105*h,rise*h);
            if(goal==0 && Rpm<.01) Rpm=0;
            Phase=(Phase+(before+Rpm)*.5*Math.Tau/60*h)%Math.Tau;
        }
    }
}

public enum Milestone { None, Summit, Kilometre, Workout, Interval }
public static class RideMilestones
{
    public static Milestone Crossed(CircuitPosition before,CircuitPosition after,int oldIndex,int index,int count)
    {
        double step=after.Metres-before.Metres;
        if(step<0 || step>45) return Milestone.None;
        if(before.Path is {} a && after.Path is {} b && a.Link==b.Link && a.Summit() &&
            b.Sign<0 && step>0 && a.Remaining()<=step+.001) return Milestone.Summit;
        if(index>oldIndex && count>0) return index>=count ? Milestone.Workout : Milestone.Interval;
        return (int)(after.Metres/1000)>(int)(before.Metres/1000) ? Milestone.Kilometre : Milestone.None;
    }
}
