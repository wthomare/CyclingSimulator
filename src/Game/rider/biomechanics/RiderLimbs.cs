using Godot;
using CyclingSimulator.Core.Biomechanics;
using V=System.Numerics.Vector3;

internal readonly record struct LegPose(Vector3 Hip,Vector3 Knee,Vector3 Ankle,Vector3 Pedal,Quaternion Thigh,Quaternion Shin,Quaternion Shoe);
internal readonly record struct ArmPose(Transform3D Clavicle,Transform3D Upper,Transform3D Forearm,
    Transform3D Cuff,Transform3D Hinge,Transform3D Scapula,Transform3D Deltoid,HandPose Hand);
internal readonly record struct HandPose(Transform3D Palm,Transform3D Index,Vector3 FingerScale,
    float Wrap,float Open,float Travel,float WristLoad,float Drop,float Tail);

/// <summary>Bind landmarks of the metre-scale peloton rig. +X right, -Z forward.</summary>
internal static class RiderLimbs
{
    internal const float CrankLength=PedalLoad.CrankLength,ThighLength=.417f,ShinLength=.417f;
    private static V N(Vector3 v)=>new(v.X,v.Y,v.Z);
    private static Vector3 G(V v)=>new(v.X,v.Y,v.Z);
    internal static Vector3 Wrist(int side)=>new(side*.201f,.953f,-.451f);
    internal static Vector3 Hood(int side)=>new(side*.194f,.915f,-.505f);
    internal static Vector3 Sternum(int side)=>new(side*.022f,1.303f,-.265f);
    private static Transform3D Around(Vector3 origin,Vector3 target,Basis basis)=>new(basis,target-basis*origin);

    internal static LegPose Leg(int side,RiderKinematics torso,double phase,float open=0)
    {
        float stand=torso.Stand;
        var hip=torso.Pelvis*new Vector3(side*.105f,1.005f,.148f);
        float cos=(float)Math.Cos(phase);
        var pedal=BodyConstraints.Pedal(side,phase);
        float pitch=BodyConstraints.Pitch(side,phase,stand);
        var ankle=BodyConstraints.Ankle(side,phase,stand);
        var axis=ankle-hip;
        var pole=new Vector3(0,-axis.Z,axis.Y);
        var chain=LimbSolver.Solve(N(hip),N(ankle),ThighLength,ShinLength,N(pole));
        var knee=G(chain.Joint);
        var thigh=new Quaternion(new Vector3(0,-.8f,-.6f),(knee-hip).Normalized());
        var shin=new Quaternion(new Vector3(0,-.95f,Mathf.Sqrt(1-.95f*.95f)),(G(chain.End)-knee).Normalized());
        var twist=new Quaternion(axis.Normalized(),side*((.018f+.025f*stand)*(.5f+.5f*side*cos)+.49f*open));
        return new(hip,hip+twist*(knee-hip),G(chain.End),pedal,twist*thigh,thigh.Inverse()*shin,
            shin.Inverse()*twist.Inverse()*new Quaternion(Vector3.Right,pitch+.045f));
    }

    internal static ArmPose Arm(int side,RiderKinematics torso,RiderSupport support,
        HandPose hand,Vector3 knee,ArmJoint joint,float tension,float dt)
    {
        var restShoulder=new Vector3(side*.180f,1.306f,-.239f);
        var restElbow=new Vector3(side*.218f,1.055f,-.182f);
        var restWrist=Wrist(side);
        var clavicle=torso.CollarBone(side<0 ? 0 : 1);
        var sternum=clavicle*Sternum(side);
        var shoulder=clavicle*restShoulder;
        var wrist=hand.Palm*restWrist;
        float upper=restShoulder.DistanceTo(restElbow),fore=restElbow.DistanceTo(restWrist);
        // Keep a small elbow bend. Move the entire rigid collarbone about the
        // chest attachment instead of detaching the humerus to reach the bar.
        // Ease into extension over the last 35 mm of reach. A hard clamp
        // close to a straight elbow otherwise snaps its angular velocity.
        float distanceLeft=upper+fore-shoulder.DistanceTo(wrist);
        float slack=Mathf.Max(0,.036f-distanceLeft);
        float correction=slack<=.062f ? slack*slack/.124f : slack-.031f;
        float reachLimit=shoulder.DistanceTo(wrist)-correction;
        var adjusted=G(LimbSolver.Shoulder(N(sternum),N(shoulder),N(wrist),reachLimit));
        if(shoulder.DistanceSquaredTo(adjusted)>1e-12f)
        {
            var swing=new Quaternion((shoulder-sternum).Normalized(),(adjusted-sternum).Normalized());
            clavicle=Around(sternum,sternum,new Basis(swing))*clavicle;
            shoulder=clavicle*restShoulder;
        }
        var normal=(restElbow-restShoulder).Slide((restWrist-restShoulder).Normalized()).Normalized();
        var pole=torso.Chest.Basis*normal+new Vector3(side*.055f*torso.Stand,0,0);
        if(side>0 && support.Reach>0)
        {
            float raise=Mathf.SmoothStep(.04f,.51f,support.Lift);
            float drink=Mathf.SmoothStep(.46f,.96f,support.Lift);
            var reach=new Vector3(.90f,0,-.55f)
                .Lerp(new(.35f,-.46f,.75f),raise)
                .Lerp(new(.21f,-1,-.1f),drink);
            pole=pole.Lerp(reach,Mathf.SmoothStep(.30f,.98f,support.Reach));
        }

        var a=N(shoulder);
        var c=N(wrist);
        var candidate=LimbSolver.Solve(a,c,upper,fore,N(pole));
        // Steer the elbow around the moving knee before contact. Reproject
        // onto the two-link circle so the hand stays fixed to its target.
        float distance=LimbSolver.Distance(N(knee),candidate.Joint,c);
        float avoidance=1-Mathf.SmoothStep(.102f,.15f,distance);
        pole+=new Vector3(side*.18f,0,-.24f)*avoidance*(side>0 ? 1-support.Reach : 1);
        if(side>0 && support.Reach>0)
        {
            var ribs=torso.Thoracic*new Vector3(0,1.215f,-.085f);
            var preferred=BodyConstraints.Elbow(shoulder,wrist,hand.Palm*Hood(side),knee,ribs,pole,upper,fore,tension);
            pole=pole.Lerp(preferred,support.Reach);
        }
        var direction=joint.Track((wrist-shoulder).Normalized(),pole,dt,restElbow-restShoulder,restWrist-restElbow);
        var chain=LimbSolver.Solve(a,c,upper,fore,N(direction));
        var elbow=G(chain.Joint);
        var end=G(chain.End);
        var axes=joint.Resolve(restElbow-restShoulder,restWrist-restElbow,
            elbow-shoulder,end-elbow,hand.Palm.Basis,dt);
        // Keep the glenoid on the clavicular endpoint through retraction,
        // reach correction and trunk rotation. No free scapular translation.
        var blade=torso.Blade(side<0 ? 0 : 1);
        var baseBlade=blade.Basis.Slerp(clavicle.Basis,.45f);
        // Humeral elevation relative to the moving rib cage. Couple only
        // swing to the scapula; rotating the wrist must not lift the back.
        var neutral=(baseBlade*(restElbow-restShoulder)).Normalized();
        var axis=(elbow-shoulder).Normalized();
        var elevation=new Basis(new Quaternion(neutral,axis));
        var tracking=BodyConstraints.Limit(Basis.Identity,Basis.Identity.Slerp(elevation,.22f),.18f);
        var socket=tracking*baseBlade;
        var scapula=Around(restShoulder,shoulder,socket);
        // A rigid intermediate rotation preserves the cap's radius where
        // linear skinning between the blade and arm collapses the surface.
        var cap=socket.Slerp(clavicle.Basis,.28f).Slerp(axes.Sleeve,.49f);
        var deltoid=Around(restShoulder,shoulder,cap);
        return new(clavicle,Around(restShoulder,shoulder,axes.Sleeve),
            Around(restWrist,end,axes.Fore),
            Around(restWrist,wrist,axes.Cuff),Around(restShoulder,shoulder,axes.Upper),scapula,deltoid,hand);
    }
}
