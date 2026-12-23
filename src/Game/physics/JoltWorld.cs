using System.Numerics;
using CyclingSimulator.Core;
using JoltPhysicsSharp;

// One world per simulation clock. Never share bodies between the ride worker and Godot.
internal class JoltWorld : IDisposable
{
    private static readonly Lazy<bool> Started = new(() => Foundation.Init(false));
    private readonly PhysicsSystem world;
    private readonly JobSystemThreadPool jobs;
    private readonly TempAllocator memory;
    private readonly List<BodyID> bodies=[];
    protected BodyInterface Physics => world.BodyInterface;
    private bool disposed;

    internal JoltWorld()
    {
        if(!Started.Value) throw new InvalidOperationException("Jolt initialization failed");
        jobs=new(new JobSystemThreadPoolConfig { maxJobs=2048,maxBarriers=8,numThreads=1 });
        memory=TempAllocator.CreateImplWithMallocFallback(1024*1024);
        using var pairs=new ObjectLayerPairFilterTable(3);
        pairs.EnableCollision(0,1); // scenery / bottle. Layer 2 is isolated.
        using var broad=new BroadPhaseLayerInterfaceTable(3,1);
        for(ushort i=0;i<3;i++) broad.MapObjectToBroadPhaseLayer(i,0);
        using var filter=new ObjectVsBroadPhaseLayerFilterTable(broad,1,pairs,3);
        world=new(new PhysicsSystemSettings {
            MaxBodies=32,MaxBodyPairs=64,MaxContactConstraints=64,
            ObjectLayerPairFilter=pairs,BroadPhaseLayerInterface=broad,ObjectVsBroadPhaseLayerFilter=filter
        });
        world.Gravity=Vector3.Zero;
    }

    protected BodyID Add(Shape shape,Vector3 position,MotionType mode,ushort layer,float mass=1)
    {
        using var owned=shape;
        using var settings=new BodyCreationSettings(shape,position,Quaternion.Identity,mode,layer) {
            AllowSleeping=false,LinearDamping=0,AngularDamping=0,
            OverrideMassProperties=OverrideMassProperties.CalculateInertia,
            MassPropertiesOverride=new MassProperties { Mass=mass }
        };
        var id=Physics.CreateAndAddBody(settings,mode==MotionType.Static ? Activation.DontActivate : Activation.Activate);
        bodies.Add(id);
        return id;
    }

    protected void Step(float dt)
    {
        var error=world.Update(dt,1,memory,jobs);
        if((int)error!=0) throw new InvalidOperationException($"Jolt update: {error}");
    }

    public void Dispose()
    {
        if(disposed) return;
        disposed=true;
        foreach(var id in bodies) Physics.RemoveAndDestroyBody(id);
        world.Dispose();
        jobs.Dispose();
        memory.Dispose();
    }
}

internal sealed class JoltRoadMotor : JoltWorld, IRoadMotor
{
    private BodyID bike;
    private float kg;

    public double Integrate(double speed,double force,double mass,double seconds)
    {
        if(kg==0)
        {
            kg=(float)mass;
            bike=Add(new SphereShape(.34f),Vector3.Zero,MotionType.Dynamic,2,kg);
        }
        // Local tangent frame. Rebase after corner braking, stops and route changes.
        Physics.SetPositionAndRotation(bike,Vector3.Zero,Quaternion.Identity,Activation.Activate);
        Physics.SetLinearVelocity(bike,Vector3.UnitX*(float)speed);
        Physics.AddForce(bike,Vector3.UnitX*(float)(force*kg/mass));
        Step((float)seconds);
        return Physics.GetLinearVelocity(bike).X;
    }
}
