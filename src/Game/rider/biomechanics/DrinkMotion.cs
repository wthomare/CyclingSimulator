using Godot;
using CyclingSimulator.Core.Biomechanics;

// Solve in the bicycle frame, with the drinking valve as the pivot at contact.
internal static class DrinkMotion
{
    internal static readonly Transform3D Dock=new(new Basis(Vector3.Right,-.823f),new(0,.615f,-.171f));
    internal static readonly Vector3 Grip=new(.034f,.037f,.006f);
    internal static readonly Vector3 Mouth=new(0,1.431f,-.404f);
    internal const float ValveHeight=.123f;

    internal static Transform3D Pose(Transform3D head,RiderSupport support)
    {
        float lift=support.Lift;
        float pull=Mathf.SmoothStep(0,.26f,lift);
        float exit=Mathf.SmoothStep(.16f,.50f,lift);
        float raise=Mathf.SmoothStep(.11f+.07f*Mathf.SmoothStep(.37f,.59f,lift),1,lift);
        float rotate=Mathf.SmoothStep(.19f,.99f,lift);
        // Keep the bottom below the valve until the nozzle reaches the lips.
        // On the return stroke first lower the bottom, then release the valve.
        float tilt=support.Tilt;
        var axis=(head.Basis*new Vector3(-.34f,.055f-.31f*tilt,.92f)).Normalized();
        var mouth=head*Mouth;
        var target=new Transform3D(new Basis(new Quaternion(Vector3.Up,axis)),mouth-axis*ValveHeight);
        var start=Dock.Origin+Dock.Basis.Y*(.121f*pull)+new Vector3(.206f,-.002f,-.043f)*exit;
        var pose=Dock.InterpolateWith(target,rotate);
        pose.Basis*=new Basis(Vector3.Up,-.66f*exit-.48f*rotate);
        pose.Origin=start.Lerp(target.Origin,raise)
            +new Vector3(.071f,0,.043f-.135f*Mathf.SmoothStep(.35f,.71f,lift))*(4*raise*(1-raise));
        pose.Origin.Z+=.038f*Mathf.SmoothStep(.38f,.54f,lift)*(1-Mathf.SmoothStep(.59f,.75f,lift));
        return pose;
    }

    internal static readonly Basis PalmBasis=new Basis(Vector3.Up,1.04f)*new Basis(Vector3.Right,.015f);

    internal static Transform3D Handle(Transform3D bottle)
    {
        return new(bottle.Basis*PalmBasis,bottle*Grip);
    }
}
