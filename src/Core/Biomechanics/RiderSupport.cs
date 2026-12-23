namespace CyclingSimulator.Core.Biomechanics;

public enum DrinkPhase { Idle, Approach, Grasp, Extract, Raise, Sip, Lower, Insert, Release, Return }

/// <summary>Contact sequencing for the avatar only. No trainer commands or workout state.</summary>
public sealed class RiderSupport
{
    private readonly HandPlacement hands=new();
    private double elapsed,interval;
    private bool pending,eligible;
    public const double Duration=5.8;
    public bool Drinking=>Phase!=DrinkPhase.Idle;
    public bool Pending=>pending;
    public DrinkPhase Phase {get;private set;}
    public float Left=>(float)hands.Left;
    public float Right=>(float)hands.Right;
    public float Tail(int side)=>(float)(side<0 ? hands.LeftTail : hands.RightTail);
    public float Reach {get;private set;}
    public float Lift {get;private set;}
    public float Sip {get;private set;}
    public float Tilt {get;private set;}
    public bool OnHoods=>Left==0 && Right==0;
    public bool CanStand=>!Drinking && OnHoods;
    public float LeftLoad {get;private set;}=.5f;
    public float RightLoad=>1-LeftLoad;
    public float Bend=>Ease(0,.87f,Reach)*(1-Ease(.07f,.65f,Lift));

    private static float Ease(float a,float b,float value)
    {
        float t=Math.Clamp((value-a)/(b-a),0,1);
        return t*t*(3-2*t);
    }

    public void Request()
    {
        if(!eligible || Drinking) return;
        pending=true;
        if(OnHoods) Begin();
    }

    private void Begin()
    {
        Phase=DrinkPhase.Approach;
        pending=false;
        interval=elapsed=0;
    }

    public void Observe(double grade,double speed,bool moving,bool standing,float lean,
        float effort,bool automatic,double seconds)
    {
        double dt=Math.Clamp(seconds,0,.1);
        eligible=moving && speed>.5 && !standing && MathF.Abs(lean)<.14f;
        if(moving) interval+=dt;
        if(Drinking) return;
        if(!eligible) pending=false;
        if(interval>=480 && automatic && Math.Abs(grade)<4 && effort<.72f) Request();
        // Bring each hand back to the hoods before the other releases.
        if(!Drinking) hands.Advance(grade,speed,moving,standing || pending,dt);
        if(pending && OnHoods) Begin();
    }

    public void Step(double seconds)
    {
        double dt=Math.Clamp(seconds,0,.1);
        if(Drinking)
        {
            elapsed+=dt;
            if(elapsed>=Duration) {elapsed=0;Phase=DrinkPhase.Idle;}
            bool returning=elapsed>Duration/2;
            float t=(float)Math.Min(elapsed,Duration-elapsed);
            if(Drinking) Phase=t switch {
                <.95f=>returning ? DrinkPhase.Return : DrinkPhase.Approach,
                <1.04f=>returning ? DrinkPhase.Release : DrinkPhase.Grasp,
                <1.55f=>returning ? DrinkPhase.Insert : DrinkPhase.Extract,
                <2.4f=>returning ? DrinkPhase.Lower : DrinkPhase.Raise,
                _=>DrinkPhase.Sip
            };
            Reach=Ease(0,.95f,t);
            Lift=Math.Clamp((t-1.04f)/1.36f,0,1);
            Sip=Ease(1.88f,2.4f,t);
            Tilt=Ease(2.4f,2.79f,t);
        }
        // Transfer load before picking up a hand. These are shares of handlebar
        // support, not measured forces or percentages of body weight.
        static float Free(float grip)=>4*MathF.Abs(grip)*(1-MathF.Abs(grip));
        float target=.5f+.5f*(MathF.Max(MathF.Max(Free(Right),Free(Tail(1))),Ease(0,.28f,Reach))-MathF.Max(Free(Left),Free(Tail(-1))));
        LeftLoad+=(target-LeftLoad)*(1-MathF.Exp(-18*(float)dt));
    }
}
