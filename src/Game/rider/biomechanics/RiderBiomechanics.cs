using CyclingSimulator.Core.Biomechanics;
using Godot;

internal readonly record struct RiderInput(double Phase,double Standing,double Aero,float Effort,
    float Bank,bool Pedalling,double Seconds);

/// <summary>One persistent model per rider. No scene nodes, clock, sensor or I/O.
/// Each step resolves contacts, trunk, knees, accessory and arms in that order.</summary>
internal sealed class RiderBiomechanics : IDisposable
{
    private RiderWorld? world;
    internal float Bank=>world?.Bank??0;
    internal float BankTarget {get;set;}
    public void Dispose(){ world?.Dispose(); world=null; }
    internal BodyDynamics Dynamics {get;}=new();
    internal RiderSupport Support {get;}=new();
    internal RiderKinematics Torso {get;}=new();
    internal Transform3D Bottle {get;private set;}=DrinkMotion.Dock;
    private readonly ArmJoint[] joints=[new(),new()];
    private readonly LegPose[] legs=new LegPose[2];
    private readonly ArmPose[] arms=new ArmPose[2];
    internal LegPose Leg(int index)=>legs[index];
    internal ArmPose Arm(int index)=>arms[index];
    private double? previousPhase;
    private float turn,turnRate;

    private float ReachDepth()
    {
        // Lead the bottle with the torso on pickup. Start leaning sooner
        // on the way down, allowing for the response time of the spine.
        bool lowering=Support.Phase is DrinkPhase.Lower or DrinkPhase.Insert;
        float recovery=lowering ? Mathf.SmoothStep(.07f,.49f,Support.Lift)
            : Mathf.SmoothStep(0,.35f,Support.Lift);
        return .348f*Support.Bend*(1-recovery);
    }

    internal void Advance(RiderInput input)
    {
        double seconds=Math.Clamp(input.Seconds,0,.1);
        int steps=Math.Max(1,(int)Math.Ceiling(seconds*120-1e-5));
        double dt=seconds/steps;
        double arc=Math.IEEERemainder(input.Phase-(previousPhase??input.Phase),Math.Tau);
        previousPhase=input.Phase;
        for(int i=1;i<=steps;i++)
        {
            double phase=input.Phase-arc*(steps-i)/steps;
            Support.Step(dt);
            // Track the slow cornering component separately from pedal roll.
            // Match the angular spring in RiderWorld without its pedal input.
            float h=(float)dt;
            turnRate+=(100*(BankTarget-turn)-19*turnRate)*h;
            turn+=turnRate*h;
            Torso.Roll=Mathf.Clamp(Bank-turn,-.056f,.056f);
            Torso.Balance=Dynamics.Balance;
            Torso.ReachDown=ReachDepth();
            Torso.LeftSupport=Support.LeftLoad;
            Torso.Sip=Support.Sip;
            Torso.Advance(phase,Support.CanStand ? input.Standing : 0,
                Support.Drinking ? 0 : input.Aero,dt,input.Effort,input.Bank,input.Pedalling,
                Support.Left,Support.Right);
            legs[0]=RiderLimbs.Leg(-1,Torso,phase);
            // Abduct about the hip-to-ankle axis, keeping the shoe on the pedal.
            float space=Mathf.SmoothStep(.16f,.66f,Support.Reach)*(1-Mathf.SmoothStep(.38f,.62f,Support.Lift));
            legs[1]=RiderLimbs.Leg(1,Torso,phase,space);
            world??=new();
            Bottle=world.Advance(DrinkMotion.Pose(Torso.Head,Support),legs[1].Knee,Support.Lift,BankTarget+Torso.Sway,h);
            var handle=DrinkMotion.Handle(Bottle);
            for(int j=0;j<2;j++)
            {
                int side=j*2-1;
                var hand=Hand(side,j==0 ? Support.Left : Support.Right,handle);
                arms[j]=RiderLimbs.Arm(side,Torso,Support,hand,legs[j].Knee,joints[j],Dynamics.ArmLoad(j).Y,(float)dt);
            }
            Dynamics.Solve(this,(float)dt);
        }
    }

    private HandPose Hand(int side,float travel,Transform3D handle)
    {
        // Joint transforms are relative to the original hood grip. Lift over
        // the hoods for the tops and pass outside the brake lever for the drops.
        float progress=Mathf.Abs(travel);
        float t=progress*progress*(3-2*progress);

        bool high=travel>0;
        var clear=high ? new Vector3(0,.065f,.018f) : new Vector3(side*.068f,.011f,.040f);
        var pivot=RiderLimbs.Hood(side);
        float tail=Mathf.SmoothStep(0,1,Support.Tail(side));
        var grip=high ? new Vector3(side*.113f,.902f,-.445f) : new Vector3(side*.196f,.816f,-.484f).Lerp(new(side*.198f,.794f,-.442f),tail);
        // Change from a hood grip to a pronated open palm over the flat wing.
        // Both shapes share topology. Keep the glove and cuff in the same frame.
        float open=high ? Mathf.SmoothStep(.12f,.40f,t) : 0;
        float wrap=high ? Mathf.SmoothStep(.61f,1,t) : 0;
        var rotation=high ? Quaternion.Identity : new Quaternion(Vector3.Right,Mathf.Lerp(.255f,.18f,tail)*t);
        float crossing=Mathf.SmoothStep(.14f,1,t);
        float lift=Mathf.SmoothStep(0,.14f,t)*(1-Mathf.SmoothStep(.25f,.76f,t));
        var palm=pivot.Lerp(grip,crossing)+4*crossing*(1-crossing)*clear-rotation*pivot;
        palm.Y+=.058f*lift;
        if(!high)
        {
            palm.X+=side*.025f*lift*Mathf.SmoothStep(.14f,.37f,t);
            float over=Mathf.SmoothStep(.52f,.75f,t)*(1-Mathf.SmoothStep(.84f,1,t));
            palm+=new Vector3(-side*.016f,.035f,.047f)*over;
        }
        if(side>0 && Support.Reach>0)
        {
            // Give the elbow more time as the wrist passes the brake hood.
            float reach=Support.Reach+.036f*Mathf.Sin(Mathf.Tau*Support.Reach);
            float release=4*reach*(1-reach);
            // Unhook vertically, clear the brake hood on its outside,
            // then move behind the drop before descending towards the cage.
            float travelTime=Mathf.SmoothStep(.17f,1,reach);
            var centre=(palm+rotation*pivot).Lerp(handle.Origin,travelTime);
            centre.Y+=.079f*Mathf.SmoothStep(.027f,.18f,reach)*(1-Mathf.SmoothStep(.18f,.82f,reach));
            centre.X+=.108f*Mathf.SmoothStep(.06f,.38f,reach)*(1-Mathf.SmoothStep(.33f,.74f,reach));
            centre.Z-=.072f*Mathf.SmoothStep(.46f,.66f,reach)*(1-Mathf.SmoothStep(.76f,1,reach));
            centre.Z+=.080f*Mathf.SmoothStep(.12f,.42f,reach)*(1-Mathf.SmoothStep(.36f,.69f,reach));
            rotation=rotation.Slerp(handle.Basis.GetRotationQuaternion(),travelTime);
            palm=centre-rotation*pivot;
            wrap*=1-reach;
            open=open*(1-reach)+.57f*release*Mathf.SmoothStep(.12f,.29f,reach);
        }
        // The finger follows the brake blade on the drops. The tops use
        // the sculpted shape of each finger, including the opposing thumb.
        var knuckle=new Vector3(side*.211f,.937f,-.530f);
        var bend=rotation;
        var fingerScale=Vector3.One;
        // Index fingers unload independently before lifting the palm.
        float load=Torso.Leg(side<0 ? 0 : 1).X;
        float flex=.021f*load*(1-t);
        if(side>0 && Support.Reach>0)
        {
            float reachWeight=Support.Reach;
            flex=reachWeight*(.96f*(1-reachWeight));
        }
        bend*=new Quaternion(Vector3.Right,flex);
        return new(new(new Basis(rotation),palm),
            new(new Basis(bend),palm+rotation*knuckle-bend*(knuckle*fingerScale)),
            fingerScale,wrap,open-wrap,t,load,high ? 0 : t,tail);
    }
}
