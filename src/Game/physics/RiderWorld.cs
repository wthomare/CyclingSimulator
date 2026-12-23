using System.Numerics;
using JoltPhysicsSharp;
using Pose=Godot.Transform3D;
using V=Godot.Vector3;
using Q=Godot.Quaternion;

internal sealed class RiderWorld : JoltWorld
{
    private readonly BodyID bottle,knee,roll;
    private const float Mass=.63f;
    private bool held;
    private V lastKnee;
    private static Vector3 N(V p)=>new(p.X,p.Y,p.Z);
    private static Quaternion N(Q q)=>new(q.X,q.Y,q.Z,q.W);
    private static V G(Vector3 p)=>new(p.X,p.Y,p.Z);
    private static Q G(Quaternion q)=>new(q.X,q.Y,q.Z,q.W);

    internal RiderWorld()
    {
        bottle=Add(new CapsuleShape(.060f,.035f),N(DrinkMotion.Dock.Origin),MotionType.Dynamic,1,Mass);
        knee=Add(new SphereShape(.062f),Vector3.Zero,MotionType.Kinematic,0);
        Add(new BoxShape(new Vector3(.018f,.018f,.215f),.005f),new(0,.813f,-.115f),MotionType.Static,0);
        Add(new BoxShape(new Vector3(.17f,.015f,.016f),.005f),new(0,.889f,-.444f),MotionType.Static,0);
        // Unit inertia around Z (solid sphere I = 2/5 mr²).
        roll=Add(new SphereShape(1),Vector3.Zero,MotionType.Dynamic,2,2.5f);
    }

    internal float Bank {get;private set;}
    internal Pose Advance(Pose goal,V joint,float lift,float targetBank,float dt)
    {
        if(dt<=0) return held ? Current() : goal;
        if(!held || lastKnee.DistanceTo(joint)>.05f)
            Physics.SetPositionAndRotation(knee,N(joint),Quaternion.Identity,Activation.Activate);
        Physics.MoveKinematic(knee,N(joint),Quaternion.Identity,dt);
        lastKnee=joint;
        var omega=Physics.GetAngularVelocity(roll).Z;
        Physics.AddTorque(roll,Vector3.UnitZ*(100*(targetBank-Bank)-19*omega));

        if(!held || lift<=0)
        {
            Physics.SetPositionAndRotation(bottle,N(DrinkMotion.Dock.Origin),N(DrinkMotion.Dock.Basis.GetRotationQuaternion()),Activation.Activate);
            Physics.SetLinearVelocity(bottle,Vector3.Zero);
            Physics.SetAngularVelocity(bottle,Vector3.Zero);
        }
        held=lift>0;
        if(held)
        {
            // A force-limited grip. Collision impulses feed back to the wrist via Current().
            var now=Current();
            V velocity=G(Physics.GetLinearVelocity(bottle));
            V acceleration=((goal.Origin-now.Origin)*3600-velocity*90).LimitLength(22);
            Physics.AddForce(bottle,N(acceleration)*Mass);
            var delta=(goal.Basis*now.Basis.Transposed()).GetRotationQuaternion();
            V spin=new V(delta.X,delta.Y,delta.Z)*(delta.W<0 ? -2 : 2);
            Physics.SetAngularVelocity(bottle,N((spin*35).LimitLength(5)));
        }
        Step(dt);
        var q=Physics.GetRotation(roll);
        Bank=2*MathF.Atan2(q.Z,q.W);
        if(!held) return DrinkMotion.Dock;
        // Seat the nozzle against the moving lips, easing out of the compliant grip.
        float lockWeight=Godot.Mathf.SmoothStep(.84f,1,lift);
        return Current().InterpolateWith(goal,lockWeight);
    }

    private Pose Current()=>new(new Godot.Basis(G(Physics.GetRotation(bottle)).Normalized()),G(Physics.GetPosition(bottle)));
}
