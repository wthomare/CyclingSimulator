using Godot;
using CyclingSimulator.Core;
using CyclingSimulator.Core.Biomechanics;

// Pose-only solver. Positions in metres, angles in radians. All transforms
// map bind-space vertices to bicycle-local space. No state feeds back to BLE.
internal sealed class RiderKinematics
{
    // Exact critically damped response to a constant target over the substep.
    private struct Spring
    {
        private Vector3 value,velocity;
        public Vector3 Follow(Vector3 target,float frequency,float dt)
        {
            float omega=Mathf.Tau*frequency;
            float decay=Mathf.Exp(-omega*dt);
            var offset=value-target;
            var first=velocity+omega*offset;
            velocity=(velocity-first*(omega*dt))*decay;
            value=target+(offset+first*dt)*decay;
            return value;
        }
    }

    private Spring support,armLoad,sacrum,lumbar,ribs,spine,neckSwing,gaze,ocular,body;
    private Basis sight=Basis.Identity;
    private readonly Vector4[] legs=new Vector4[2];
    private readonly Transform3D[] blades=new Transform3D[2];
    private readonly Spring[] clavicles=new Spring[2];
    private readonly Transform3D[] shoulderGirdle=new Transform3D[2];
    private static readonly Vector3 Hip=new(0,1.005f,.148f);
    private static readonly Vector3 Collar=new(0,1.346f,-.224f);
    private static readonly Vector3 Skull=new(0,1.452f,-.260f);
    private static readonly Vector3 L5=new(0,1.076f,.101f);
    private static readonly Vector3 T12=new(0,1.175f,.015f);
    private static readonly Vector3 T5=new(0,1.264f,-.104f);
    private static readonly Vector3 C4=new(0,1.385f,-.242f);
    private static readonly Vector3 C2=new(0,1.423f,-.253f);
    private float turn,grade,power,respiration,contact,angularSpeed,ventilation,attention,rideTime;
    private double? previousPhase;
    internal float Stand { get; private set; }
    internal float Fatigue { get; private set; }
    internal float RiderMass { get; set; }=75;
    internal PedalLoad Load {get;private set;}
    private float watts;
    internal Vector3 Balance {get;set;}
    internal float ReachDown { get; set; }
    internal float Sip { get; set; }
    internal float LeftSupport { get; set; }=.5f;
    internal Vector4 Leg(int j)=>legs[j];
    internal Vector4 Breathing { get; private set; }
    // Air demand, jaw opening, facial tension, inspiratory flow.
    internal Vector4 Expression { get; private set; }
    internal Vector4 Secondary { get; private set; }
    private float blinkDelay=2.1f,blinkAge=1,fixationDelay=.8f,swallowAge=2,rebound,shock;
    private Vector2 fixation;
    private bool sipping;
    private uint sequence=1347;
    private float Variation()
    {
        sequence=unchecked(sequence*1664525u+1013904223u);
        return (sequence>>8)*(1f/16777216);
    }

    private void SecondaryMotion(float h)
    {
        blinkAge+=h;
        blinkDelay-=h*(1+.21f*Fatigue);
        if(blinkDelay<=0)
        {
            blinkAge=0;
            blinkDelay=2.55f+Variation()*3.26f;
        }
        float blink=Mathf.SmoothStep(0,.068f,blinkAge)*(1-Mathf.SmoothStep(.083f,.195f,blinkAge));
        fixationDelay-=h;
        if(fixationDelay<=0)
        {
            fixation=new((Variation()-.5f)*.034f,(Variation()-.5f)*.069f);
            fixationDelay=.46f+Variation()*1.28f;
        }
        // One swallow per sip. The larynx rises quickly and settles as the bottle lowers.
        if(!sipping && Sip>.98f) { sipping=true; swallowAge=0; }
        if(Sip<.2f) sipping=false;
        swallowAge+=h;
        float swallow=Mathf.SmoothStep(.28f,.47f,swallowAge)*(1-Mathf.SmoothStep(.53f,.89f,swallowAge));
        // Two damped responses to the same contact impulse, with a delayed soft-tissue response.
        shock=Mathf.Lerp(shock,Impact,1-Mathf.Exp(-h*42));
        rebound=Mathf.Lerp(rebound,shock,1-Mathf.Exp(-h*15));
        Secondary=new(blink,swallow,shock-rebound,rebound);
    }
    internal Transform3D Blade(int j)=>blades[j];
    internal Transform3D Pelvis { get; private set; }=Transform3D.Identity;
    internal Transform3D Lumbar { get; private set; }=Transform3D.Identity;
    internal Transform3D Thoracic { get; private set; }=Transform3D.Identity;
    internal Transform3D Chest { get; private set; }=Transform3D.Identity;
    internal Transform3D Neck { get; private set; }=Transform3D.Identity;
    internal Transform3D CervicalMid { get; private set; }=Transform3D.Identity;
    internal Transform3D CervicalUpper { get; private set; }=Transform3D.Identity;
    internal Transform3D Head { get; private set; }=Transform3D.Identity;
    internal Transform3D Eye(int side)
    {
        var centre=new Vector3(side*.031724f,1.498964f,-.3652865f);
        return Head*At(centre,centre,sight);
    }

    internal void LookAhead(Navigation? path,double speed)
    {
        turn=grade=0;
        if(path is not {} p || speed<.5) return;
        var road=p.Way().Road;
        var now=road.At(p.Offset).Right;
        double run=Math.Clamp(speed*1.25,4,24);
        // Look through a junction along the selected exit. Reverse roads
        // use the opposite lateral vector in the cyclist's frame.
        var target=p.Summit() && p.Remaining()<=run ? p with {Offset=road.Length} : p.Travel(run);
        var future=target.Way().Road.At(target.Offset).Right;
        if(target.Sign!=p.Sign) future=-future;
        float angle=Mathf.Atan2(now.Z*future.X-now.X*future.Z,now.X*future.X+now.Z*future.Z);
        turn=Mathf.Clamp(angle*.48f,-.32f,.32f);
        grade=Mathf.Atan((float)p.Grade()*.01f);
    }

    internal float Surge,Sprint,Impact,Stretch,Roll;
    internal float Sway {get;private set;}
    internal void Advance(double phase,double standing,double aerodynamic,double delta,
        float effort,float bank,bool pedalling,float leftGrip,float rightGrip)
    {
        float h=(float)delta;
        float angle=(float)phase;
        float arc=(float)Math.IEEERemainder(phase-(previousPhase??phase),Math.Tau);
        previousPhase=phase;
        contact=Mathf.MoveToward(contact,pedalling ? 1 : 0,h*3.3f);
        float demand=pedalling ? Mathf.Clamp(effort,0,1) : 0;
        watts=Mathf.Lerp(watts,pedalling ? Mathf.Max(0,effort)*400 : 0,1-Mathf.Exp(-h*3));
        power=Mathf.Lerp(power,demand,1-Mathf.Exp(-h*3));
        angularSpeed=Mathf.Lerp(angularSpeed,h>0 ? Mathf.Abs(arc)/h : 0,1-Mathf.Exp(-h*6));
        // Separate slow respiratory recovery from fast pedal force. The
        // abdomen leads the upper ribs and exhalation takes slightly longer.
        ventilation=Mathf.Lerp(ventilation,power,1-Mathf.Exp(-h*(power>ventilation ? .72f : .16f)));
        // Cosmetic cumulative effort, with slow recovery at low effort.
        // Independent of the physiological metrics in the ride history.
        Fatigue=Mathf.Clamp(Fatigue+h*(power*power/1200f-.00022f*(1-power)),0,1);
        respiration=(respiration+h*Mathf.Tau*(.225f+.49f*ventilation+.065f*Fatigue))%Mathf.Tau;
        float cycle=respiration+.19f*Mathf.Sin(respiration);
        float depth=.34f+.66f*ventilation+.16f*Fatigue+.11f*Sprint;
        float breath=-Mathf.Cos(cycle-.30f)*depth;
        float flow=Mathf.Sin(cycle-.12f);
        float air=Mathf.Clamp(ventilation+.16f*Fatigue,0,1);
        float strain=Mathf.Clamp(.65f*power*power+.31f*Fatigue+.21f*Sprint,0,1);
        float aperture=Mathf.SmoothStep(.10f,.92f,air)*(.62f+.30f*flow+.08f*breath);
        Expression=new(air,Mathf.Clamp(aperture,0,1),strain,flow*depth);
        attention=(attention+h*(.92f+.15f*ventilation))%24;
        // Count time on the pedals for a glance at the bars. Do not
        // consume a glance while resting or resume one after coasting.
        rideTime=pedalling ? (rideTime+h*(.92f+.15f*ventilation))%24 : 0;
        var posture=support.Follow(new((float)standing,(float)aerodynamic,(leftGrip+rightGrip)*.5f),.78f,h);
        Stand=Mathf.Clamp(posture.X,0,1);
        // Each leg contributes a separate compression lobe. Transfer of load
        // reaches the ribcage after the pelvis rather than on the same frame.
        float push=Mathf.Sin(angle-.17f);
        float left=Mathf.Max(0,-push),right=Mathf.Max(0,push);
        // Transfer load through the dead centres instead of switching
        // sides at the top of each stroke. Account for the roll spring's lag.
        float tempo=Mathf.SmoothStep(0,4.2f,angularSpeed);
        float lead=1.45f*Mathf.Atan(angularSpeed*.10f);
        Sway=(.034f+.014f*Sprint)*Stand*contact*tempo*Mathf.Sin(angle+lead-.22f);
        float drive=Mathf.Lerp(right*right-left*left,push*.78f,Stand)*contact;
        float dip=(push*push-.5f)*contact;
        Load=PedalLoad.Estimate(watts,angularSpeed,RiderMass,angle,Stand,contact);
        float torque=Load.Intensity;
        var load=armLoad.Follow(new(drive*torque,dip*torque,bank),3.7f-Stand*.97f,h);
        // Counterbalance the actual bicycle tilt, not just crank position.
        float counter=Roll*.48f*Stand;
        var shift=body.Follow(Balance+new Vector3(-.018f*(LeftSupport-.5f)+counter+drive*(.0048f+.007f*Stand+.004f*Fatigue)*torque,
            Stand*(.064f-.005f*dip-.008f*Sprint)-.0018f*dip*power-.004f*Impact,Stand*(-.096f+.005f*dip)-.009f*Surge-.058f*ReachDown),4.9f-Stand*1.35f,h);

        // Flex at the hip. Separate axial rotation and lateral tilt leave
        // enough room for both elbows to absorb the staggered hand transfer.
        float tuck=Mathf.Max(posture.Y,Mathf.Max(-posture.Z,0)*.62f);
        float upright=Mathf.Max(posture.Z,0);
        float pitch=-.048f*Sprint-.032f*Surge+.043f*Stretch+.072f*Stand-.183f*tuck+.062f*upright-.051f*Fatigue-.39f*ReachDown+.085f*Sip;
        // Successive vertebral pivots. Absolute angles allow the thorax
        // to counter-rotate against pelvic tilt without stretching the back.
        float twist=contact*torque*Mathf.Cos(angle-.24f);
        var baseAngle=sacrum.Follow(new(.53f*pitch-.012f*dip*torque,
            -(.048f+.026f*Stand)*twist,-(.036f+.042f*Stand)*drive*torque),5.4f,h);
        Pelvis=BodyConstraints.Seat(At(Hip,Hip+shift,Rotation(baseAngle)),angle,Stand);
        var waist=lumbar.Follow(new(.94f*pitch-.024f*load.Y+.009f*breath,
            -.014f*twist+.06f*turn,-.015f*load.X-.19f*bank),4.1f,h);
        Lumbar=Link(Pelvis,L5,waist);
        var back=ribs.Follow(new(1.19f*pitch-.032f*load.Y+.018f*breath,
            .02f*twist+.09f*turn,(.017f+.024f*Stand)*load.X-.30f*bank),3.6f,h);
        Thoracic=Link(Lumbar,T12,back);
        var trunk=spine.Follow(new(1.07f*pitch+.029f*breath-.040f*load.Y,
            (.032f+.043f*Stand)*load.X+.16f*turn+.017f*twist+.42f*ReachDown,
            (.034f+.016f*Stand)*load.X-.40f*load.Z-.39f*Roll*Stand-.24f*ReachDown),3.2f,h);
        trunk.X-=.015f*Impact;
        Chest=Link(Thoracic,T5,trunk);
        float brace=.11f+.30f*power+.18f*torque+.24f*Stand+.12f*Fatigue;
        float transfer=.32f*(LeftSupport-.5f);
        Breathing=new(breath,-Mathf.Cos(cycle)*depth,brace-.18f*load.X+transfer,brace+.18f*load.X-transfer);

        // Pivot each clavicle at its sternal end. The reaching shoulder
        // follows the hand while the loaded side carries the upper body.
        for(int j=0;j<2;j++)
        {
            int side=j*2-1;
            float travel=j==0 ? leftGrip : rightGrip;
            float t=Mathf.SmoothStep(0,1,Mathf.Abs(travel));
            float release=4*t*(1-t);
            float press=side*(load.X*(.018f+.025f*Stand)+.12f*transfer);
            var target=new Vector3(0,side*(press-.052f*travel+.022f*release)+(j==1 ? .42f*ReachDown : 0),
                side*(.023f*Impact+.033f*Stretch+.020f*breath+.048f*release-.026f*t-press-.076f*Fatigue)
                -(j==1 ? .33f*ReachDown : 0));
            var local=clavicles[j].Follow(target,2.65f,h);
            var pivot=RiderLimbs.Sternum(side);
            shoulderGirdle[j]=Chest*At(pivot,pivot,BodyConstraints.Limit(Basis.Identity,Rotation(local),.27f));
            var blade=new Vector3(side*.096f,1.312f,-.144f);
            blades[j]=Chest*At(blade,blade+new Vector3(side*.025f*local.Y,
                side*.084f*local.Z,-side*.053f*local.Y),Rotation(local*.74f));
            // Side-specific activation envelopes, zero degrees at top dead
            // centre. Filter the rise and release of each contraction.
            float a=angle+j*Mathf.Pi-Mathf.Pi;
            var stimulus=new Vector4(Pulse(a-.55f),Pulse(a-1.42f),Pulse(a-3.52f),Pulse(a-2.37f));
            float pressure=j==0 ? Load.LeftShare : Load.RightShare;
            stimulus.X*=.84f+.16f*pressure;
            legs[j]=legs[j].Lerp(stimulus*(contact*torque),1-Mathf.Exp(-h*22));
        }

        // The head leads a turn, the nape follows more slowly. Ease the
        // eyes down towards the bars briefly on an unobstructed straight.
        float glance=(Mathf.SmoothStep(4.0f,4.52f,rideTime)-Mathf.SmoothStep(4.84f,5.63f,rideTime))
            *(1-Mathf.SmoothStep(.025f,.13f,Mathf.Abs(turn)))*(1-Stand)*(1-tuck)*contact*(1-Sip);
        SecondaryMotion(h);
        float scan=Mathf.Sin(attention*Mathf.Tau/6)+.42f*Mathf.Sin(attention*Mathf.Tau/2.4f);
        // Prioritise the road even on a shallow bend. An idle look to
        // the opposite side must not overwhelm the look-ahead heading.
        float straight=1-Mathf.SmoothStep(0,.020f,Mathf.Abs(turn));
        float yaw=turn+.11f*trunk.Y+straight*(.038f*scan+.11f*trunk.Y);
        float nod=.011f*Impact-.046f*depth*Mathf.Cos(cycle-.97f)-(.044f+.024f*Stand)*load.Y;
        var angles=gaze.Follow(new(-.104f-.060f*Stand+.051f*tuck-.48f*grade
                +nod-.022f*breath-.205f*glance+.019f*scan-.071f*Fatigue
                -.24f*ReachDown+.18f*Sip,
            Mathf.Clamp(yaw,-.335f,.335f),-.24f*bank+.12f*trunk.Z),2.1f,h);
        var dart=fixation*(1-glance)*(1-Sip)*(.36f+.64f*straight);
        sight=Rotation(ocular.Follow(new(-.05f-.23f*glance-.60f*nod+dart.X,
            Mathf.Clamp(turn*1.23f-angles.Y+dart.Y,-.18f,.18f),0),8,h));
        angles.Z-=.55f*bank;
        var curve=neckSwing.Follow(new(-.09f*tuck-.057f*Stand+.04f*upright
                -.038f*power-.095f*glance-.026f*breath-.047f*load.Y,
            .34f*angles.Y-.013f*load.X,-.25f*bank+.022f*load.X),2.7f,h);
        Neck=Link(Chest,Collar,trunk.Lerp(curve,.69f));
        CervicalMid=Link(Neck,C4,curve);
        CervicalUpper=Link(CervicalMid,C2,curve.Lerp(angles,.62f));
        Head=Link(CervicalUpper,Skull,angles);
    }

    private static float Pulse(float angle)
    {
        float v=Mathf.Max(0,.22f+.78f*Mathf.Cos(angle));
        return v*v;
    }

    private static Basis Rotation(Vector3 angles)=>new(Quaternion.FromEuler(angles));

    private static Transform3D Link(Transform3D parent,Vector3 pivot,Vector3 angles)=>
        At(pivot,parent*pivot,BodyConstraints.Limit(parent.Basis,Rotation(angles),.56f));

    private static Transform3D At(Vector3 pivot,Vector3 position,Basis rotation) =>
        new(rotation,position-rotation*pivot);

    internal Transform3D CollarBone(int index)=>shoulderGirdle[index];
}
