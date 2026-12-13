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

    private Spring support,armLoad,spine,neckSwing,gaze,body;
    private readonly Spring[] clavicles=new Spring[2];
    private readonly Transform3D[] shoulderGirdle=new Transform3D[2];
    private static readonly Vector3 Hip=new(0,1.005f,.148f);
    private static readonly Vector3 Collar=new(0,1.346f,-.224f);
    private static readonly Vector3 Skull=new(0,1.433f,-.276f);
    private static readonly Vector3 NeckAxis=Skull-Collar;
    private float turn,grade,power,respiration,contact;
    private double? previousPhase;
    internal float Stand { get; private set; }
    internal Vector3 HipShift { get; private set; }
    internal Transform3D Chest { get; private set; }=Transform3D.Identity;
    internal Transform3D Neck { get; private set; }=Transform3D.Identity;
    internal Transform3D Head { get; private set; }=Transform3D.Identity;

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
            power=Mathf.Lerp(power,effort,1-Mathf.Exp(-h*(effort>power ? 1.65f : .45f)));
            respiration=(respiration+h*Mathf.Tau*(.235f+.43f*power))%Mathf.Tau;
            float breath=Mathf.Sin(respiration);
            var posture=support.Follow(new((float)standing,(float)aerodynamic,(leftGrip+rightGrip)*.5f),1.04f,h);
            Stand=posture.X;
            // Each leg contributes a separate compression lobe. Transfer of load
            // reaches the ribcage after the pelvis rather than on the same frame.
            float push=Mathf.Sin(angle-.17f);
            float left=Mathf.Max(0,-push),right=Mathf.Max(0,push);
            float drive=(right*right-left*left)*contact;
            float dip=(push*push-.5f)*contact;
            float torque=.24f+.76f*power;
            var load=armLoad.Follow(new(drive*torque,dip*torque,bank),3.7f,h);
            HipShift=body.Follow(new(-drive*(.0028f+.018f*Stand)*torque,
                Stand*(.066f-.009f*dip)-.0018f*dip*power,Stand*(-.099f+.009f*dip)),4.9f,h);

            // Flex at the hip. Separate axial rotation and lateral tilt leave
            // enough room for both elbows to absorb the staggered hand transfer.
            float tuck=Mathf.Max(posture.Y,Mathf.Max(-posture.Z,0)*.62f);
            var trunk=spine.Follow(new(.072f*Stand-.177f*tuck+.052f*Mathf.Max(posture.Z,0)
                    +.006f*breath*power-.016f*load.Y,
                (.014f+.036f*Stand)*load.X+.16f*turn,
                (.019f+.052f*Stand)*load.X-.40f*load.Z),3.2f,h);
            var centre=Hip+HipShift+new Vector3(.009f*load.X*Stand,
                (.0014f+.0033f*power)*breath-.0035f*load.Y,
                -.002f*breath-.0035f*load.Y);
            Chest=At(Hip,centre,new Basis(Quaternion.FromEuler(trunk)));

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
                    side*(.009f*breath+.048f*release-.026f*t-press));
                var local=clavicles[j].Follow(target,2.65f,h);
                var pivot=new Vector3(side*.022f,1.303f,-.265f);
                shoulderGirdle[j]=Chest*At(pivot,pivot,new Basis(Quaternion.FromEuler(local)));
            }

            // Attach the neck to the thorax. Constrain cervical length, then
            // stabilize skull orientation relative to the road and horizon.
            var c7=Chest*Collar;
            var cervical=neckSwing.Follow(new(-.053f*tuck+.005f*breath,-.24f*trunk.Y,
                -.55f*trunk.Z+.017f*load.X),1.85f,h);
            var cervicalBasis=Chest.Basis*new Basis(Quaternion.FromEuler(cervical));
            Neck=At(Collar,c7,cervicalBasis);
            var at=c7+cervicalBasis*NeckAxis;
            var angles=gaze.Follow(new(-.038f-.036f*tuck-.044f*Stand-.38f*grade+
                    .006f*Mathf.Sin(respiration-.42f)+.0018f*load.Y,
                turn+.11f*trunk.Y,-.24f*bank+.12f*trunk.Z),1.55f,h);
            // Keep the horizon stable through the fast part of bicycle sway.
            angles.Z-=.55f*bank;
            Head=At(Skull,at,new Basis(Quaternion.FromEuler(angles)));
        }
    }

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
