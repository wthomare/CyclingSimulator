using Godot;

// Mechanical limits for this rider's bind proportions. Contacts take
// precedence over the unconstrained posture requested by the springs.
internal static class BodyConstraints
{
    internal static Basis Limit(Basis basis,Basis target,float angle)
    {
        var a=basis.GetRotationQuaternion();
        var b=target.GetRotationQuaternion();
        float separation=a.AngleTo(b);
        return separation>angle ? new Basis(a.Slerp(b,angle/separation)) : target;
    }

    internal static Vector3 Pedal(int side,double phase)=>new(side*.105f,
        .31f+side*RiderLimbs.CrankLength*(float)Math.Cos(phase),
        -side*RiderLimbs.CrankLength*(float)Math.Sin(phase));
    internal static float Pitch(int side,double phase,float stand)=>
        side*.095f*(float)Math.Sin(phase)-.045f-.32f*stand;
    internal static Vector3 Ankle(int side,double phase,float stand)=>
        Pedal(side,phase)+new Vector3(0,.077f,.105f).Rotated(Vector3.Right,Pitch(side,phase,stand));

    // Project the common root onto both leg reach shells before propagating
    // the spinal chain. This avoids stretching the leg or sliding a cleat.
    internal static Transform3D Seat(Transform3D pelvis,double phase,float stand)
    {
        const float reach=RiderLimbs.ThighLength+RiderLimbs.ShinLength-.001f;
        for(int pass=0;pass<2;pass++)
        for(int s=-1;s<=1;s+=2)
        {
            var hip=pelvis*new Vector3(.105f*s,1.005f,.148f);
            var axis=hip-Ankle(s,phase,stand);
            float length=axis.Length();
            pelvis.Origin+=axis.Normalized()*(Mathf.Clamp(length,.21f,reach)-length);
        }
        return pelvis;
    }

    // Minimise wrist deviation and avoid the knee and the rib cage while
    // remaining on the two-link elbow circle. The angular motor subsequently
    // limits the velocity of the selected plane.
    internal static Vector3 Elbow(Vector3 shoulder,Vector3 wrist,Vector3 palm,Vector3 knee,
        Vector3 ribs,Vector3 pole,float upper,float fore,float tension)
    {
        var span=wrist-shoulder;
        float length=Mathf.Max(.001f,span.Length());
        var axis=span/length;
        float axial=(upper*upper-fore*fore+length*length)/(2*length);
        var centre=shoulder+axis*axial;
        float radius=Mathf.Sqrt(Mathf.Max(0,upper*upper-axial*axial));
        var basePlane=pole.Slide(axis).Normalized();
        var best=basePlane;
        float minimum=float.MaxValue;
        for(int k=-4;k<=4;k++)
        {
            float angle=k*.085f;
            var plane=basePlane.Rotated(axis,angle);
            var elbow=centre+radius*plane;
            var closest=Geometry3D.GetClosestPointToSegment(knee,elbow,wrist);
            float contact=Mathf.Max(0,.113f-knee.DistanceTo(closest));
            float torso=Mathf.Max(0,.156f-elbow.DistanceTo(ribs));
            float deviation=Mathf.Max(0,(wrist-palm).AngleTo(elbow-wrist)-.52f);
            float cost=angle*angle*(1+tension)+220*contact*contact+160*torso*torso+deviation*deviation;
            if(cost<minimum){ minimum=cost; best=plane; }
        }
        return best;
    }
}
