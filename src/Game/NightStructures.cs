using CyclingSimulator.Core;
using Godot;

// One instanced draw per group. The route and its distances are immutable.
internal partial class NightStructures : Node3D
{
    private readonly BoxMesh beam=new();
    private readonly List<(Transform3D Pose, Color Tint)> pieces=new(540);
    private static readonly Color Carbon=new(.023f,.057f,.102f,0);
    private Color neon, secondary;
    public override void _Ready()
    {
        Name="NightStructures";
        beam.Material=new ShaderMaterial {Shader=GD.Load<Shader>("res://structure.gdshader")};
    }

    private void Bar(Vector3 a,Vector3 b,float width,Color tint,float depth=0)
    {
        var axis=b-a;
        var up=Math.Abs(axis.Normalized().Y)>.99f ? Vector3.Right : Vector3.Up;
        var basis=Basis.LookingAt(axis,up)*Basis.FromScale(new Vector3(width,depth>0 ? depth : width,axis.Length()+.01f));
        pieces.Add((new(basis,(a+b)*.5f),tint));
    }

    private void Ring(Transform3D pose,float radius,float height,int sides,Color colour,float width,float rotation=0)
    {
        Vector3 Point(int i)
        {
            float a=i*Mathf.Tau/sides+rotation;
            return pose*new Vector3(Mathf.Cos(a)*radius,height+Mathf.Sin(a)*radius,0);
        }
        for(int i=0;i<sides;i++)
        {
            var a=Point(i);
            var b=Point(i+1);
            Bar(a,b,width,i%6==0 && colour!=Carbon ? secondary : colour);
        }
    }

    private void Bridge(Road road,double at)
    {
        foreach(int side in new[]{-1,1})
        {
            var last=Frame(road,at);
            for(int j=1;j<=20;j++)
            {
                var pose=Frame(road,at+5*j);
                Vector3 Edge(Transform3D t,float h)=>t*new Vector3(side*3.93f,h,0);
                Bar(Edge(last,.19f),Edge(pose,.19f),.25f,Carbon);
                Bar(Edge(last,.34f),Edge(pose,.34f),.038f,neon);
                Bar(Edge(last,.70f),Edge(pose,.70f),.027f,secondary);
                Bar(Edge(last,-.1f),Edge(last,.72f),.082f,Carbon);
                if(j%5==1)
                {
                    var top=last*new Vector3(side*4.85f,4.2f,0);
                    Bar(Edge(last,-.4f),top,.23f,Carbon);
                    Bar(Edge(last,.50f),top+last.Basis.X*(-.13f*side),.053f,neon);
                }
                last=pose;
            }
        }
    }

    private void Tunnel(Road road,double at)
    {
        for(int j=0;j<14;j++)
        {
            var pose=Frame(road,at+5*j);
            Ring(pose,5.75f,.2f,12,Carbon,.5f);
            Ring(pose,5.43f,.2f,12,j%4==0 ? secondary : neon,.105f);
            if(j>0)
            {
                var previous=Frame(road,at+5*(j-1));
                for(int k=0;k<=6;k++)
                {
                    float a=k*Mathf.Pi/6;
                    var point=new Vector3(5.48f*Mathf.Cos(a),.2f+5.48f*Mathf.Sin(a),0);
                    Bar(previous*point,pose*point,.078f,k%2==0 ? neon : secondary);
                    var panel=point*1.065f;
                    Bar(previous*panel,pose*panel,.97f,Carbon,.47f);
                }
            }
            if(j==0 || j==13) Ring(pose,6.35f,.2f,12,neon,.12f);
        }
    }

    private void Sculpture(Transform3D pose,int style)
    {
        // Keep the floating sculpture clear of riders and adjacent hairpins.
        var centre=pose.TranslatedLocal(new(0,22,-24));
        if(style is 3 or 7)
        {
            for(int i=-3;i<=3;i++)
            {
                var at=centre.TranslatedLocal(new(i*6,Mathf.Sin(i*2)*4,0));
                var peak=at*new Vector3(1,style==7 ? 17 : 10,0);
                for(int j=0;j<4;j++)
                {
                    var v=at*new Vector3(3*Mathf.Cos(j*Mathf.Pi/2),0,3*Mathf.Sin(j*Mathf.Pi/2));
                    Bar(v,peak,.12f,j%2==0 ? neon : secondary);
                    Bar(v,at.Origin-Vector3.Up*6,.08f,neon);
                }
            }
        }
        else
        {
            int sides=style switch { 2=>6,4=>4,6=>3,8=>8,_=>48 };
            Ring(centre,12,0,sides,neon,.29f,.31f);
            Ring(centre.RotatedLocal(Vector3.Up,.7f),9.5f,0,sides,secondary,.21f,.61f);
            Ring(centre.RotatedLocal(Vector3.Right,1.15f),11,0,48,neon,.09f);
        }
    }

    private static Transform3D Frame(Road road,double s)
    {
        var st=road.At(s);
        var side=new Vector3(st.Right.X,0,st.Right.Z);
        return new(Basis.LookingAt(Vector3.Up.Cross(side),Vector3.Up),new(st.Centre.X,st.Centre.Y,st.Centre.Z));
    }

    internal void Build(int link,Road road)
    {
        var style=NightRegion.For(link);
        neon=style.Tint.SrgbToLinear();
        secondary=style.Halo.SrgbToLinear();
        int n=0;
        if(road.Length-road.Base>600)
        {
            double approach=road.Base+168;
            if(style.Id is 1 or 2 or 6) Bridge(road,approach);
            else Tunnel(road,approach);
            Flush(Frame(road,approach).Origin);
        }
        for(double at=road.Base+78;at<road.Length-150;at+=750,n++)
        {
            var pose=Frame(road,at);
            if(n%3==0)
            {
                Ring(pose,9.3f,1,36,neon,.14f);
                Ring(pose.TranslatedLocal(new(0,0,-1.7f)),9.9f,1,36,secondary,.082f);
                Sculpture(pose,style.Id);
            }
            else if(n%3==1) Tunnel(road,at);
            else Bridge(road,at);
            Flush(pose.Origin);
        }
        if(!road.IsClimb) return;
        var summit=Frame(road,road.Length-2);
        for(int i=0;i<5;i++)
            Ring(Frame(road,road.Length-2-3*i),6+i*1.65f,0,32,i%2==0 ? neon : secondary,.17f);
        Sculpture(summit,style.Id);
        Flush(summit.Origin);
    }
    private void Flush(Vector3 centre)
    {
        var batch=new MultiMesh {TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,Mesh=beam,InstanceCount=pieces.Count};
        for(int i=0;i<pieces.Count;i++)
        {
            var (pose,tint)=pieces[i];
            pose.Origin-=centre;
            batch.SetInstanceTransform(i,pose);
            batch.SetInstanceColor(i,tint);
        }
        AddChild(new MultiMeshInstance3D { Multimesh=batch,Position=centre,VisibilityRangeEnd=950,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
        pieces.Clear();
    }
}
