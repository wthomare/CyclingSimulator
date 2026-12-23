using CyclingSimulator.Core;
using Godot;

// A single fixed mesh and articulated legs, no shadow pass. The guide moves into the adjacent
// lane during overtakes so it never intersects the player's bike.
internal partial class PaceBeacon : MeshInstance3D
{
    private readonly MeshInstance3D[] limbs=new MeshInstance3D[6];
    private double previousGap,gap,lastMetres=double.NaN;
    public override void _Ready()
    {
        Name="PaceBeacon";
        Visible=false;
        CastShadow=ShadowCastingSetting.Off;
    }

    public void Observe(CircuitPosition p)
    {
        if(p.Path is null || p.PacerKmh<=0)
        {
            Visible=false;
            lastMetres=double.NaN;
            return;
        }
        if(Mesh==null)
        {
            Mesh=Build();
            var tube=new CylinderMesh {TopRadius=1,BottomRadius=1,Height=1,RadialSegments=8,Rings=0,
                Material=Mesh.SurfaceGetMaterial(0)};
            for(int i=0;i<limbs.Length;i++)
                AddChild(limbs[i]=new MeshInstance3D {Mesh=tube,CastShadow=ShadowCastingSetting.Off});
        }
        if(lastMetres==p.Metres && p.Gap==gap) return;
        previousGap=double.IsNaN(lastMetres) || Math.Abs(lastMetres-p.Metres)>45 ? p.Gap : gap;
        gap=p.Gap;
        lastMetres=p.Metres;
    }

    public void Follow(Navigation path,double phase,double metres)
    {
        if(double.IsNaN(lastMetres)) return;
        double ahead=previousGap+(gap-previousGap)*phase;
        Visible=ahead>0;
        if(!Visible) return;
        var pose=AtlasView.Pose(path.Travel(ahead));
        float lateral=.88f-1.08f*(1-Mathf.SmoothStep(1.7f,3.2f,(float)ahead));
        Transform=new(pose.Basis,pose.Origin+pose.Basis.X*lateral);
        double turn=(metres+ahead)*Math.Tau/6.4;
        for(int i=0;i<2;i++)
        {
            float side=i==0 ? -.1f : .1f;
            Vector3 hip=new(side,1,.21f), axle=new(0,.29f,.08f);
            var pedal=axle+new Vector3(side,.1725f*(float)Math.Cos(turn),-.1725f*(float)Math.Sin(turn));
            var leg=pedal-hip;
            var forward=Vector3.Right.Cross(leg).Normalized();
            var knee=hip+leg*.5f+forward*Mathf.Sqrt(Mathf.Max(0,.21f-leg.LengthSquared()*.25f));
            Segment(3*i,hip,knee,.05f);
            Segment(3*i+1,knee,pedal,.03f);
            Segment(3*i+2,pedal,axle,.015f);
            turn+=Math.PI;
        }
    }

    private void Segment(int index,Vector3 start,Vector3 end,float radius)
    {
        var basis=new Basis(new Quaternion(Vector3.Up,(end-start).Normalized()));
        limbs[index].Transform=new(basis.ScaledLocal(new(radius,start.DistanceTo(end),radius)),(start+end)*.5f);
    }

    private static ArrayMesh Build()
    {
        using var shape=new SurfaceTool();
        shape.Begin(Mesh.PrimitiveType.Triangles);
        using var tube=new CylinderMesh {RadialSegments=8,Rings=0};
        void Bar(Vector3 a,Vector3 b,float radius)
        {
            tube.TopRadius=tube.BottomRadius=radius;
            tube.Height=a.DistanceTo(b);
            var rotation=new Basis(new Quaternion(Vector3.Up,(b-a).Normalized()));
            shape.AppendFrom(tube,0,new Transform3D(rotation,(a+b)*.5f));
        }
        var wheel=new TorusMesh {InnerRadius=.31f,OuterRadius=.34f,Rings=40,RingSegments=6};
        Vector3 rear=new(0,.35f,.48f), front=new(0,.35f,-.53f), crank=new(0,.29f,.08f),
            saddle=new(0,1,.21f), bars=new(0,.92f,-.43f), neck=new(0,1.39f,-.32f);
        foreach(var axle in new[]{rear,front})
            shape.AppendFrom(wheel,0,new Transform3D(new Basis(Vector3.Back,Mathf.Pi/2),axle));
        Bar(rear,crank,.018f); Bar(rear,saddle,.016f); Bar(saddle,crank,.021f);
        Bar(saddle,bars,.025f); Bar(bars,front,.018f); Bar(bars,crank,.024f);
        foreach(int side in new[]{-1,1})
        {
            var shoulder=neck+new Vector3(side*.16f,-.06f,.06f);
            Bar(saddle,saddle+Vector3.Right*side*.1f,.045f);
            var hand=bars+Vector3.Right*(side*.19f);
            Bar(saddle,shoulder,.048f); Bar(shoulder,hand,.031f);
            Bar(hand,bars,.019f);
        }
        shape.AppendFrom(new SphereMesh {Radius=.117f,Height=.27f,RadialSegments=14,Rings=8},0,
            new Transform3D(Basis.Identity,neck+new Vector3(0,.103f,-.077f)));
        shape.SetMaterial(new StandardMaterial3D {ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded,
            AlbedoColor=new(1.14f,.38f,.06f)});
        return shape.Commit();
    }
}
