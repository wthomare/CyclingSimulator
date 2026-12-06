using Godot;

// Static parts share one surface per finish. Only the six leg segments move at runtime.
public partial class RoadCyclist : Node3D
{
    private readonly Dictionary<string,SurfaceTool> surfaces=new();
    private readonly Dictionary<string,StandardMaterial3D> finishes=new();
    private readonly SphereMesh oval=new(){Radius=.5f,Height=1,RadialSegments=12,Rings=6};
    private readonly CylinderMesh tube=new(){TopRadius=.5f,BottomRadius=.5f,Height=1,RadialSegments=8};
    private readonly MeshInstance3D[,] legs=new MeshInstance3D[2,3];
    private const string Carbon="#252934", Tape="#343644", Metal="#a4b2b7", Frame="#d4e798", Jersey="#ec603e", Skin="#ab775e";
    private StandardMaterial3D Finish(string color)
    {
        if(!finishes.TryGetValue(color,out var mat))
        {
            mat=new StandardMaterial3D {AlbedoColor=new Color(color),Roughness=.76f};
            finishes.Add(color,mat);
        }
        return mat;
    }
    private void Stamp(Mesh mesh,Transform3D transform,string color)
    {
        if(!surfaces.TryGetValue(color,out var batch))
        {
            batch=new SurfaceTool();
            batch.Begin(Mesh.PrimitiveType.Triangles);
            batch.SetMaterial(Finish(color));
            surfaces.Add(color,batch);
        }
        batch.AppendFrom(mesh,0,transform);
    }
    private static Transform3D Between(Vector3 a,Vector3 b,float width,float depth)
    {
        var direction=(b-a).Normalized();
        var axis=Mathf.Abs(direction.Dot(Vector3.Right))>.95f ? Vector3.Forward : Vector3.Right;
        var z=axis.Cross(direction).Normalized();
        var x=direction.Cross(z);
        return new(new Basis(x*width,direction*a.DistanceTo(b),z*depth),(a+b)*.5f);
    }
    private void Rod(Vector3 a,Vector3 b,float diameter,string color) => Stamp(tube,Between(a,b,diameter,diameter),color);
    private void Limb(Vector3 a,Vector3 b,float width,float depth,string color) => Stamp(oval,Between(a,b,width,depth),color);
    private void Ellipsoid(Vector3 pos,Vector3 scale,string color,float tilt=0)
        => Stamp(oval,new(new Basis(Vector3.Right,tilt)*Basis.FromScale(scale),pos),color);
    private void Wheel(float z)
    {
        var centre=new Vector3(0,.35f,z);
        var rotation=new Basis(Vector3.Back,Mathf.Pi/2);
        foreach(var (inner,outer,color) in new[]{(.319f,.345f,"#22232d"),(.284f,.321f,"#626577")})
            Stamp(new TorusMesh {InnerRadius=inner,OuterRadius=outer,Rings=40,RingSegments=8},new(rotation,centre),color);
        for(int i=0;i<16;i++)
        {
            float a=i*Mathf.Tau/16;
            Rod(centre+new Vector3(i%2==0?.025f:-.025f,0,0),centre+new Vector3(0,.295f*Mathf.Cos(a),.295f*Mathf.Sin(a)),.007f,Metal);
        }
    }
    public override void _Ready()
    {
        Wheel(.51f); Wheel(-.51f);
        var rear=new Vector3(0,.35f,.51f);
        var axle=new Vector3(0,.31f,0);
        var seat=new Vector3(0,.83f,.15f);
        var stem=new Vector3(0,.78f,-.35f);
        Rod(axle,seat,.056f,Frame); Rod(seat,stem,.051f,Frame); Rod(stem,axle,.064f,Frame);
        Rod(seat,new(0,.94f,.18f),.034f,Carbon);
        Ellipsoid(new(0,.94f,.17f),new(.16f,.055f,.27f),Carbon);
        for(int side=-1;side<=1;side+=2)
        {
            var r=rear+Vector3.Right*.043f*side;
            Rod(axle,r,.027f,Frame); Rod(r,seat,.024f,Frame);
            Rod(new(side*.045f,.35f,-.51f),stem,.042f,Frame);
        }
        Rod(stem,new(0,.91f,-.42f),.036f,Carbon);
        Rod(new(-.2f,.92f,-.44f),new(.2f,.92f,-.44f),.031f,Tape);
        for(int side=-1;side<=1;side+=2)
        {
            float x=.20f*side;
            Rod(new(x,.92f,-.44f),new(x,.90f,-.55f),.034f,Tape);
            Rod(new(x,.90f,-.55f),new(x,.79f,-.56f),.033f,Tape);
            Rod(new(x,.79f,-.56f),new(x,.775f,-.48f),.032f,Tape);
            var shoulder=new Vector3(side*.163f,1.31f,-.27f);
            var elbow=new Vector3(side*.21f,1.08f,-.29f);
            Limb(shoulder,elbow,.115f,.12f,Jersey);
            Limb(elbow,new(x,.94f,-.47f),.079f,.08f,Skin);
            Ellipsoid(new(x,.932f,-.47f),new(.072f,.069f,.13f),Carbon);
        }
        Ellipsoid(new(0,1.03f,.105f),new(.31f,.29f,.30f),Carbon,-.42f);
        Limb(new(0,.97f,.15f),new(0,1.43f,-.31f),.36f,.245f,Jersey);
        Ellipsoid(new(0,1.12f,.10f),new(.28f,.12f,.10f),"#a43d39",-.65f);
        Limb(new(0,1.31f,-.29f),new(0,1.47f,-.35f),.098f,.11f,Skin);
        Ellipsoid(new(0,1.48f,-.36f),new(.17f,.21f,.19f),Skin);
        Ellipsoid(new(0,1.56f,-.355f),new(.215f,.147f,.292f),"#eee8cd",-.12f);
        for(int i=-1;i<=1;i++)
            Ellipsoid(new(i*.053f,1.62f-Mathf.Abs(i)*.012f,-.35f),new(.017f,.012f,.154f),Carbon,-.11f);
        var mesh=new ArrayMesh();
        foreach(var batch in surfaces.Values) { batch.Commit(mesh);batch.Dispose(); }
        surfaces.Clear();
        AddChild(new MeshInstance3D{Mesh=mesh});
        for(int i=0;i<2;i++)
            for(int j=0;j<3;j++)
            {
                var joint=legs[i,j]=new MeshInstance3D{Mesh=oval,MaterialOverride=Finish(j==0 ? Carbon : j==1 ? Skin : "#ece8da")};
                AddChild(joint);
            }
        Pedal(0);
    }
    public void Pedal(double angle)
    {
        for(int i=0;i<2;i++)
        {
            float side=i==0 ? -1 : 1;
            float a=(float)angle+i*Mathf.Pi;
            var ankle=new Vector3(.11f*side,.41f+.16f*Mathf.Cos(a),.01f+.16f*Mathf.Sin(a));
            var hip=new Vector3(side*.09f,1.01f,.12f);
            var axis=(ankle-hip).Normalized();
            float half=hip.DistanceTo(ankle)/2;
            var knee=(hip+ankle)*.5f + new Vector3(0,-axis.Z,axis.Y).Normalized()*Mathf.Sqrt(Mathf.Max(0,.409f*.409f-half*half));
            legs[i,0].Transform=Between(hip,knee,.15f,.161f);
            legs[i,1].Transform=Between(knee,ankle,.089f,.10f);
            legs[i,2].Transform=new(Basis.FromScale(new(.091f,.081f,.214f)),ankle+new Vector3(0,-.02f,-.044f));
        }
    }
}
