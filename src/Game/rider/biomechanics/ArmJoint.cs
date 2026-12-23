using Godot;

// Stateful rotation about the shoulder-to-wrist line, then a flexion hinge
// and a separate pronation DOF. All vectors are in bicycle space.
internal sealed class ArmJoint
{
    private Vector3 plane;
    private float swivelSpeed,pronation,pronationSpeed;
    private bool ready;

    // Critically damped angular response with finite acceleration and speed.
    private static float Drive(float error,ref float speed,float dt,float limit)
    {
        const float frequency=44;
        float acceleration=frequency*(frequency*error-2*speed);
        speed=Mathf.Clamp(speed+Mathf.Clamp(acceleration,-75,75)*dt,-limit,limit);
        return speed*dt;
    }

    internal Vector3 Track(Vector3 axis,Vector3 hint,float dt,Vector3 bindArm,Vector3 bindFore)
    {
        var target=hint.Slide(axis);
        // Bound the pole before driving it. Transport the bind hinge into
        // the new reach plane so the limit cannot move the hand off the bottle.
        var hinge0=bindArm.Cross(bindFore).Normalized();
        var hinge=new Quaternion(bindArm.Normalized(),axis)*hinge0;
        var neutral=axis.Cross(hinge).Normalized();
        if(target.LengthSquared()>1e-6f)
        {
            float swivel=neutral.SignedAngleTo(target.Normalized(),axis);
            target=neutral.Rotated(axis,Mathf.Clamp(swivel,-.75f,.75f));
        }
        else target=plane.IsZeroApprox() ? neutral : plane.Slide(axis);
        var previous=plane.Slide(axis).Normalized();
        if(previous.LengthSquared()<.5f || dt<=0)
        {
            swivelSpeed=0;
            return plane=target.Normalized();
        }
        float error=target.LengthSquared()<1e-6f ? 0 : previous.SignedAngleTo(target.Normalized(),axis);
        return plane=previous.Rotated(axis,Drive(error,ref swivelSpeed,dt,2.65f));
    }

    private static Basis Frame(Vector3 along,Vector3 hinge)
    {
        var y=along.Normalized();
        var z=hinge.Cross(y).Normalized();
        return new(y.Cross(z),y,z);
    }

    internal (Basis Upper,Basis Fore,Basis Cuff,Basis Sleeve) Resolve(Vector3 arm0,Vector3 fore0,
        Vector3 arm,Vector3 fore,Basis palm,float dt)
    {
        var rest=arm0.Cross(fore0).Normalized();
        var hinge=arm.Cross(fore);
        if(hinge.LengthSquared()<1e-10f) hinge=plane.Cross(fore);
        hinge=hinge.Normalized();
        var upper=Frame(arm,hinge)*Frame(arm0,rest).Transposed();
        var ulna=Frame(fore,hinge)*Frame(fore0,rest).Transposed();
        var axis=fore.Normalized();
        var radial=(palm*rest).Slide(axis);
        float target=radial.LengthSquared()<1e-6f ? pronation : hinge.SignedAngleTo(radial.Normalized(),axis);
        target=Mathf.Clamp(target,-1.4f,1.4f);
        if(!ready || dt<=0){ pronation=target; pronationSpeed=0; ready=true; }
        else pronation+=Drive(target-pronation,ref pronationSpeed,dt,4.5f);
        // Keep the proximal forearm near the elbow hinge. The distal radius
        // turns with the hand. Wrist flexion only affects the end of the cuff.
        var radius=new Basis(axis,pronation)*ulna;
        // The fabric at the deltoid follows swing with only a portion of
        // internal rotation. Distal skin weights transition to the hinge.
        var swing=new Basis(new Quaternion(arm0.Normalized(),arm.Normalized()));
        return (upper,new Basis(axis,.32f*pronation)*ulna,radius.Slerp(palm,.32f),swing.Slerp(upper,.24f));
    }
}
