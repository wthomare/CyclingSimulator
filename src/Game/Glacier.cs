using CyclingSimulator.Core;
using Godot;

// Reuse the same faceted prisms across bends. The proximity grid keeps
// crystals clear of the return leg of each switchback.
internal partial class Glacier : Node3D
{
    private readonly MultiMesh ice=new(),ribs=new();
    private readonly ShaderMaterial surface=new();
    private readonly Dictionary<(int,int),List<Vector3>> grid=[];
    private int link=-1,cell=int.MinValue,tier=-1;
    private static Vector3 V(System.Numerics.Vector3 p)=>new(p.X,p.Y,p.Z);
    public override void _Ready()
    {
        Visible=false;
        surface.Shader=GD.Load<Shader>("res://glacier.gdshader");
        Batch(ice,new CylinderMesh{RadialSegments=6,Rings=1,TopRadius=.28f,BottomRadius=.58f,Height=1},1200);
        Batch(ribs,new BoxMesh{Size=Vector3.One},900);
    }
    private void Batch(MultiMesh mesh,Mesh shape,int capacity)
    {
        mesh.TransformFormat=MultiMesh.TransformFormatEnum.Transform3D;
        mesh.UseColors=true;
        mesh.Mesh=shape;
        mesh.InstanceCount=capacity;
        mesh.VisibleInstanceCount=0;
        AddChild(new MultiMeshInstance3D{Multimesh=mesh,MaterialOverride=surface,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }
    internal void Climate(float day)
    {
        if(Visible) surface.SetShaderParameter("day",day);
    }
    private static (int,int) Key(Vector3 v)=>(Mathf.FloorToInt(v.X/24),Mathf.FloorToInt(v.Z/24));
    private bool Clear(Vector3 p,float radius)
    {
        var (x,z)=Key(p);
        for(int i=x-1;i<=x+1;i++)
        for(int j=z-1;j<=z+1;j++)
            if(grid.TryGetValue((i,j),out var points))
                foreach(var q in points)
                    if((p-q).Slide(Vector3.Up).LengthSquared()<radius*radius) return false;
        return true;
    }
    internal void Follow(Navigation path,int quality)
    {
        Visible=path.Link is 11 or 26;
        if(!Visible) return;
        int next=(int)(path.Offset/16);
        if(next==cell && link==path.Link && quality==tier) return;
        var road=path.Way().Road;
        if(link!=path.Link)
        {
            grid.Clear();
            for(double s=0;s<road.Length;s+=3)
            {
                var point=V(road.At(s).Centre);
                var key=Key(point);
                if(!grid.TryGetValue(key,out var list)) grid[key]=list=[];
                list.Add(point);
            }
        }
        cell=next;link=path.Link;tier=quality;
        int n=0,m=0,range=quality==0 ? 9 : quality==1 ? 15 : 22;
        void Beam(Vector3 a,Vector3 b,float width,Color color)
        {
            var axis=b-a;
            var basis=Basis.LookingAt(axis.Normalized(),Math.Abs(axis.Normalized().Y)>.95 ? Vector3.Right : Vector3.Up);
            ribs.SetInstanceTransform(m,new(new Basis(basis.X*width,basis.Y*width,basis.Z*axis.Length()),(a+b)*.5f));
            ribs.SetInstanceColor(m++,color);
        }
        for(int i=cell-range;i<=cell+range;i++)
        {
            double at=i*16;
            if(at<road.Base || at>road.Length-6) continue;
            var p=road.At(at);
            var side=V(p.Right).Normalized();
            var center=V(p.Centre);
            var rand=new Random(i+link*7717);
            float R()=>rand.NextSingle();
            var steel=new Color(.025f,.055f,.14f,1);
            var light=new Color(.17f,.91f,1,.65f);
            for(int sign=-1;sign<=1;sign+=2)
            {
                var outward=side*sign;
                var foot=center+outward*3.65f;
                Beam(foot,foot+Vector3.Down*39,.56f,steel);
                Beam(foot+Vector3.Down*1.1f,center+Vector3.Down*6,.42f,steel);
                if(i%12 is 2 or 3 or 4)
                {
                    var elbow=foot+outward*1.1f+Vector3.Up*4.9f;
                    var crown=center+Vector3.Up*(8.4f+i%3*.55f);
                    Beam(foot,elbow,.27f,steel);
                    Beam(elbow,crown,.34f,steel);
                    Beam(elbow-outward*.16f,crown-Vector3.Up*.24f,.067f,light);
                    Beam(foot-outward*.14f,elbow-outward*.16f,.055f,light);
                }
                if((i+sign*3+12)%11>3) continue;
                float distance=11+25*R();
                float height=8+23*R();
                for(int j=0;j<(quality==0 ? 3 : 8);j++)
                {
                    float size=j==0 ? 1 : .22f+.61f*R();
                    float h=height*size,w=2+size*6*R();
                    var basePoint=center+outward*(distance+R()*9)+side.Cross(Vector3.Up)*(R()-.5f)*16;
                    var tilt=outward*(.04f+.21f*R())+side.Cross(Vector3.Up)*(.31f*R()-.155f);
                    var axis=(Vector3.Up+tilt).Normalized();
                    var color=new Color(.055f+.14f*R(),.26f+.38f*R(),.48f+.43f*R(),.15f);
                    if(!Clear(basePoint,6+w*.62f+h*.14f)) continue;
                    var basis=new Basis(new Quaternion(Vector3.Up,axis))*new Basis(Vector3.Up,R()*6);
                    ice.SetInstanceTransform(n,new(new Basis(basis.X*w,basis.Y*h,basis.Z*w),basePoint+axis*h*.18f));
                    ice.SetInstanceColor(n++,color);
                }
            }
        }
        ice.VisibleInstanceCount=n;
        ribs.VisibleInstanceCount=m;
    }
}
