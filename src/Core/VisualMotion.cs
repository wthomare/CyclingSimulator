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

    public static double Pedal(double phase,double rpm,double speed,double seconds)
    {
        if(rpm>0) return (phase+rpm*Math.Tau*seconds/60)%Math.Tau;
        if(speed<2) return phase;
        // Settle at the next horizontal pair of cranks without turning backwards.
        double ahead=Math.PI/2+Math.Ceiling((phase-Math.PI/2)/Math.PI)*Math.PI-phase;
        return (phase+Math.Min(ahead,seconds*3.6))%Math.Tau;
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
