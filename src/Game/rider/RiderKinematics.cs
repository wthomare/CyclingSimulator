using Godot;
using CyclingSimulator.Core;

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
    internal Vector4 Leg(int j)=>legs[j];
    internal Vector4 Breathing { get; private set; }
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
        double run=Math.Min(p.Remaining(),Math.Clamp(speed*1.1,4,19));
        var future=road.At(p.Offset+p.Sign*run).Right;
        float angle=Mathf.Atan2(now.Z*future.X-now.X*future.Z,now.X*future.X+now.Z*future.Z);
        turn=Mathf.Clamp(angle*.48f,-.32f,.32f);
        grade=Mathf.Atan((float)p.Grade()*.01f);
    }

    internal void Advance(double phase,double standing,double aerodynamic,double delta,
        float effort,float bank,bool pedalling,float leftGrip,float rightGrip)
    {
        float dt=(float)Math.Clamp(delta,0,.1);
        int count=Math.Max(1,Mathf.CeilToInt(dt*120-.0001f));
        float h=dt/count;
        float arc=(float)Math.IEEERemainder(phase-(previousPhase??phase),Math.Tau);
        previousPhase=phase;
        for(int i=1;i<=count;i++)
        {
            float angle=(float)phase-arc*(count-i)/count;
            contact=Mathf.MoveToward(contact,pedalling ? 1 : 0,h*3.3f);
            float demand=pedalling ? Mathf.Clamp(effort,0,1) : 0;
            power=Mathf.Lerp(power,demand,1-Mathf.Exp(-h*3));
            angularSpeed=Mathf.Lerp(angularSpeed,dt>0 ? Mathf.Abs(arc)/dt : 0,1-Mathf.Exp(-h*6));
            // Separate slow respiratory recovery from fast pedal force. The
            // abdomen leads the upper ribs and exhalation takes slightly longer.
            ventilation=Mathf.Lerp(ventilation,power,1-Mathf.Exp(-h*(power>ventilation ? .72f : .16f)));
            respiration=(respiration+h*Mathf.Tau*(.225f+.49f*ventilation))%Mathf.Tau;
            float cycle=respiration+.19f*Mathf.Sin(respiration);
            float depth=.34f+.66f*ventilation;
            float breath=-Mathf.Cos(cycle-.30f)*depth;
            attention=(attention+h*(.92f+.15f*ventilation))%24;
            // Count time on the pedals for a glance at the bars. Do not
            // consume a glance while resting or resume one after coasting.
            rideTime=pedalling ? (rideTime+h*(.92f+.15f*ventilation))%24 : 0;
            var posture=support.Follow(new((float)standing,(float)aerodynamic,(leftGrip+rightGrip)*.5f),1.04f,h);
            Stand=posture.X;
            // Each leg contributes a separate compression lobe. Transfer of load
            // reaches the ribcage after the pelvis rather than on the same frame.
            float push=Mathf.Sin(angle-.17f);
            float left=Mathf.Max(0,-push),right=Mathf.Max(0,push);
            float drive=(right*right-left*left)*contact;
            float dip=(push*push-.5f)*contact;
            float torque=Mathf.Clamp(.14f+power*8.6f/Mathf.Max(angularSpeed,5.1f),0,1);
            var load=armLoad.Follow(new(drive*torque,dip*torque,bank),3.7f,h);
            var shift=body.Follow(new(drive*(.0038f+.022f*Stand)*torque,
                Stand*(.066f-.009f*dip)-.0018f*dip*power,Stand*(-.099f+.009f*dip)),4.9f,h);

            // Flex at the hip. Separate axial rotation and lateral tilt leave
            // enough room for both elbows to absorb the staggered hand transfer.
            float tuck=Mathf.Max(posture.Y,Mathf.Max(-posture.Z,0)*.62f);
            float upright=Mathf.Max(posture.Z,0);
            float pitch=.072f*Stand-.183f*tuck+.062f*upright;
            // Successive vertebral pivots. Absolute angles allow the thorax
            // to counter-rotate against pelvic tilt without stretching the back.
            float twist=contact*torque*Mathf.Cos(angle-.24f);
            var baseAngle=sacrum.Follow(new(.53f*pitch-.012f*dip*torque,
                -.036f*twist,-.032f*drive*torque),5.4f,h);
            Pelvis=At(Hip,Hip+shift,Rotation(baseAngle));
            var waist=lumbar.Follow(new(.94f*pitch-.024f*load.Y+.009f*breath,
                -.014f*twist+.06f*turn,-.015f*load.X-.19f*bank),4.1f,h);
            Lumbar=Link(Pelvis,L5,waist);
            var back=ribs.Follow(new(1.19f*pitch-.032f*load.Y+.018f*breath,
                .02f*twist+.09f*turn,(.017f+.024f*Stand)*load.X-.30f*bank),3.6f,h);
            Thoracic=Link(Lumbar,T12,back);
            var trunk=spine.Follow(new(1.07f*pitch+.029f*breath-.040f*load.Y,
                (.032f+.043f*Stand)*load.X+.16f*turn+.017f*twist,
                (.034f+.054f*Stand)*load.X-.40f*load.Z),3.2f,h);
            Chest=Link(Thoracic,T5,trunk);
            float brace=.14f+.42f*power+.24f*Stand;
            Breathing=new(breath,-Mathf.Cos(cycle)*depth,brace-.18f*load.X,brace+.18f*load.X);

            // Pivot each clavicle at its sternal end. The reaching shoulder
            // follows the hand while the loaded side carries the upper body.
            for(int j=0;j<2;j++)
            {
                int side=j*2-1;
                float travel=j==0 ? leftGrip : rightGrip;
                float t=Mathf.SmoothStep(0,1,Mathf.Abs(travel));
                float release=4*t*(1-t);
                float press=side*load.X*(.018f+.025f*Stand);
                var target=new Vector3(0,side*(press-.052f*travel+.022f*release),
                    side*(.020f*breath+.048f*release-.026f*t-press));
                var local=clavicles[j].Follow(target,2.65f,h);
                var pivot=new Vector3(side*.022f,1.303f,-.265f);
                shoulderGirdle[j]=Chest*At(pivot,pivot,new Basis(Quaternion.FromEuler(local)));
                var blade=new Vector3(side*.096f,1.312f,-.144f);
                blades[j]=Chest*At(blade,blade+new Vector3(side*.025f*local.Y,
                    side*.084f*local.Z,-side*.053f*local.Y),Rotation(local*.74f));
                // Side-specific activation envelopes, zero degrees at top dead
                // centre. Filter the rise and release of each contraction.
                float a=angle+j*Mathf.Pi-Mathf.Pi;
                var stimulus=new Vector4(Pulse(a-.55f),Pulse(a-1.42f),Pulse(a-3.52f),Pulse(a-2.37f));
                legs[j]=legs[j].Lerp(stimulus*(contact*torque),1-Mathf.Exp(-h*22));
            }

            // The head leads a turn, the nape follows more slowly. Ease the
            // eyes down towards the bars briefly on an unobstructed straight.
            float glance=(Mathf.SmoothStep(4.0f,4.52f,rideTime)-Mathf.SmoothStep(4.84f,5.63f,rideTime))
                *(1-Mathf.SmoothStep(.025f,.13f,Mathf.Abs(turn)))*(1-Stand)*(1-tuck)*contact;
            float scan=Mathf.Sin(attention*Mathf.Tau/6)+.42f*Mathf.Sin(attention*Mathf.Tau/2.4f);
            // Prioritise the road even on a shallow bend. An idle look to
            // the opposite side must not overwhelm the look-ahead heading.
            float straight=1-Mathf.SmoothStep(0,.020f,Mathf.Abs(turn));
            float yaw=turn+.11f*trunk.Y+straight*(.038f*scan+.11f*trunk.Y);
            float nod=-.046f*depth*Mathf.Cos(cycle-.97f)-(.044f+.066f*Stand)*load.Y;
            var angles=gaze.Follow(new(-.104f-.060f*Stand+.051f*tuck-.48f*grade
                    +nod-.022f*breath-.205f*glance+.019f*scan,
                Mathf.Clamp(yaw,-.335f,.335f),-.24f*bank+.12f*trunk.Z),2.1f,h);
            sight=Rotation(ocular.Follow(new(-.05f-.23f*glance-.60f*nod,
                Mathf.Clamp(turn*1.23f-angles.Y,-.18f,.18f),0),6,h));
            angles.Z-=.55f*bank;
            var curve=neckSwing.Follow(new(-.09f*tuck-.057f*Stand+.04f*upright
                    -.038f*power-.095f*glance-.026f*breath-.047f*load.Y,
                .34f*angles.Y-.013f*load.X,-.25f*bank+.022f*load.X),2.7f,h);
            Neck=Link(Chest,Collar,trunk.Lerp(curve,.69f));
            CervicalMid=Link(Neck,C4,curve);
            CervicalUpper=Link(CervicalMid,C2,curve.Lerp(angles,.62f));
            Head=Link(CervicalUpper,Skull,angles);
        }
    }

    private static float Pulse(float angle)
    {
        float v=Mathf.Max(0,.22f+.78f*Mathf.Cos(angle));
        return v*v;
    }

    private static Basis Rotation(Vector3 angles)=>new(Quaternion.FromEuler(angles));

    private static Transform3D Link(Transform3D parent,Vector3 pivot,Vector3 angles)=>
        At(pivot,parent*pivot,Rotation(angles));

    private static Transform3D At(Vector3 pivot,Vector3 position,Basis rotation) =>
        new(rotation,position-rotation*pivot);

    // Two-link inverse kinematics. The elbow lies on the intersection of two
    // spheres. Project the bind bend direction to keep the elbow behind the bar.
    internal (Transform3D Clavicle,Transform3D Upper,Transform3D Forearm) Arm(int side,Vector3 wristShift)
    {
        var root=new Vector3(side*.180f,1.306f,-.239f);
        var elbow=new Vector3(side*.218f,1.055f,-.182f);
        var wrist=new Vector3(side*.201f,.953f,-.451f);
        var clavicle=shoulderGirdle[side<0 ? 0 : 1];
        var a=clavicle*root;
        var c=wrist+wristShift;
        var axis=(c-a).Normalized();
        float upper=root.DistanceTo(elbow),fore=elbow.DistanceTo(wrist);
        float reach=Mathf.Clamp(a.DistanceTo(c),Mathf.Abs(upper-fore)+.001f,upper+fore-.001f);
        a=c-axis*reach;
        float distance=(upper*upper-fore*fore+reach*reach)/(2*reach);
        float radius=Mathf.Sqrt(Mathf.Max(0,upper*upper-distance*distance));
        var normal=(elbow-root).Slide((wrist-root).Normalized()).Normalized();
        var pole=(Chest.Basis*normal+new Vector3(side*.055f*Stand,0,0)).Slide(axis).Normalized();
        var b=a+distance*axis+radius*pole;
        var upperBasis=new Basis(new Quaternion((elbow-root).Normalized(),(b-a).Normalized()));
        var foreBasis=new Basis(new Quaternion((wrist-elbow).Normalized(),(c-b).Normalized()));
        return (clavicle,At(root,a,upperBasis),At(wrist,c,foreBasis));
    }
}
