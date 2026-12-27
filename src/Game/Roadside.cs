using CyclingSimulator.Core;
using Godot;

// Rebuild only when crossing a 12 m cell. Two draw batches cover either direction.
internal partial class Roadside : Node3D
{
    private readonly MultiMesh solid=new(), mist=new();
    private readonly OmniLight3D[] lights=new OmniLight3D[5];
    private int link=-1, cell, count, volumes, tier=-1;
    private bool advanced;

    public override void _Ready()
    {
        Name="Roadside";
        Batch(solid,1800,"verge");
        Batch(mist,80,"shaft");
        for(int i=0;i<lights.Length;i++)
        {
            lights[i]=new OmniLight3D { OmniRange=10, ShadowEnabled=false, Visible=false,
                LightVolumetricFogEnergy=4, LightCullMask=3 };
            AddChild(lights[i]);
        }
    }

    private void Batch(MultiMesh mesh,int capacity,string shader)
    {
        mesh.TransformFormat=MultiMesh.TransformFormatEnum.Transform3D;
        mesh.UseColors=true;
        mesh.Mesh=new BoxMesh { Size=Vector3.One };
        mesh.InstanceCount=capacity;
        mesh.VisibleInstanceCount=0;
        AddChild(new MultiMeshInstance3D { Multimesh=mesh,
            MaterialOverride=new ShaderMaterial { Shader=GD.Load<Shader>($"res://{shader}.gdshader") },
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
    }

    internal void Configure(int quality,bool fog)
    {
        if(tier==quality && advanced==fog) return;
        tier=quality;
        advanced=fog;
        Visible=tier>0;
        link=-1;
    }

    private static Vector3 V(System.Numerics.Vector3 v)=>new(v.X,v.Y,v.Z);

    private void Bar(Vector3 a,Vector3 b,float width,float height,Color color)
    {
        Vector3 axis=b-a;
        var basis=Basis.LookingAt(axis.Normalized(),Vector3.Up);
        solid.SetInstanceTransform(count,new(basis.ScaledLocal(new(width,height,axis.Length())),(a+b)*.5f));
        solid.SetInstanceColor(count++,color);
    }

    internal void Follow(Navigation path)
    {
        int next=(int)(path.Offset/12);
        if(tier==0 || (link==path.Link && cell==next)) return;
        link=path.Link;
        cell=next;
        var road=path.Way().Road;
        var region=NightRegion.For(link);
        var tint=region.Tint.SrgbToLinear();
        var halo=region.Halo.SrgbToLinear();
        var carbon=new Color(.009f,.016f,.038f);
        count=volumes=0;
        foreach(var light in lights) light.Visible=false;
        for(int i=cell-13;i<=cell+13;i++)
        {
            int s=i*12;
            if(s<(link>=UrbanRoads.East ? 36 : 18) ||
                s+12>road.Length-(link>=UrbanRoads.Access ? 36 : 18)) continue;
            var p=road.At(s);
            var side=V(p.Right).Normalized();
            var up=Vector3.Up;
            var origin=V(p.Centre);
            bool waterfront=link==3 && road.Length-s<155 || link==0 && s<900;
            for(int sign=-1;sign<=1;sign+=2)
            {
                var a=origin+side*(sign*3.79f);
                for(int j=1;j<=4;j++)
                {
                    var q=road.At(s+j*3);
                    var b=V(q.Centre)+V(q.Right)*(sign*3.79f);
                    Bar(a+up*.055f,b+up*.055f,.16f,.12f,carbon);
                    var mid=a.Lerp(b,.5f)+up*.12f;
                    Bar(mid,mid+(b-a)*.09f,.085f,.024f,halo);
                    if(i%4!=0)
                    {
                        Bar(a+up*.43f,b+up*.43f,.09f,.105f,carbon);
                        Bar(a+up*.49f,a.Lerp(b,.93f)+up*.49f,.062f,.016f,waterfront ? new Color(.027f,.065f,.106f) : tint);
                        Bar(a+up*.25f,a+up*.25f+(b-a)*.035f,.09f,.38f,carbon);
                    }
                    a=b;
                }
                if(i%2!=0 || (link==3 && road.Length-s<155 && sign>0)) continue;
                var foot=origin+side*(sign*3.79f);
                var top=foot+up*4.55f;
                var tip=top-side*(sign*1.1f);
                var dz=up.Cross(side)*.07f;
                Bar(foot+up*2.26f-dz,foot+up*2.26f+dz,.12f,4.6f,carbon);
                Bar(top,tip,.16f,.11f,carbon);
                Bar(top-up*.07f,tip-up*.07f,.13f,.04f,tint);
                var basis=new Basis(side*3.8f,up*4.5f+side*(sign*1.3f),side.Cross(up)*4);
                mist.SetInstanceTransform(volumes,new(basis,origin+side*(sign*2.54f)+up*2.25f));
                mist.SetInstanceColor(volumes++,tint.Lerp(halo,.24f));
            }
            if(i%2==0 && Math.Abs(i-cell)<=4 && (advanced || Math.Abs(i-cell)<=2))
            {
                var light=lights[i/2%lights.Length];
                light.Position=origin+up*3.3f;
                light.LightColor=region.Tint;
                light.LightEnergy=.43f;
                light.Visible=true;
            }
        }
        // Tunnel ribs stand five metres apart, starting at the entrance.
        var first=road.Base+168;
        var repeat=road.Base+828+2250*Math.Max(0,Math.Round((path.Offset-road.Base-828)/2250));
        if(link!=UrbanRoads.Skyline && region.Id is not (1 or 2 or 6) && road.Length-road.Base>600)
            TunnelRays(road,first,tint,halo);
        if(link!=UrbanRoads.Skyline && repeat<road.Length-150) TunnelRays(road,repeat,tint,halo);
        solid.VisibleInstanceCount=count;
        mist.VisibleInstanceCount=volumes;
    }

    private void TunnelRays(Road road,double start,Color tint,Color halo)
    {
        if(Math.Abs(start+32.5-cell*12)>175) return;
        for(int j=0;j<14;j++)
        {
            var p=road.At(start+j*5);
            var side=V(p.Right).Normalized();
            var up=Vector3.Up;
            int sign=j%2==0 ? 1 : -1;
            var basis=new Basis(side*3.1f,up*4.9f+side*(sign*2.85f),side.Cross(up)*1.45f);
            mist.SetInstanceTransform(volumes,new(basis,V(p.Centre)+side*(sign*1.29f)+up*2.45f));
            mist.SetInstanceColor(volumes++,j%4==0 ? halo : tint);
        }
    }
}
