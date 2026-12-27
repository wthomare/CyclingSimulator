using CyclingSimulator.Core;
using Godot;

// One instanced draw per group. The route and its distances are immutable.
internal partial class NightStructures : Node3D
{
    private readonly BoxMesh beam=new();
    private readonly BoxMesh streams=new();
    private readonly List<Transform3D> falls=[];
    private readonly List<MultiMeshInstance3D> spans=[];
    private readonly List<MultiMeshInstance3D> landmarks=[];
    private readonly List<MeshInstance3D> helices=[];
    private ShaderMaterial ribbon=null!;
    internal void Detail(SceneryRange range)
    {
        foreach(var group in spans) group.VisibilityRangeEnd=range.Cascade;
        foreach(var group in landmarks) group.VisibilityRangeEnd=range.Landmark;
        foreach(var group in helices) group.VisibilityRangeEnd=range.Helix;
        ((ShaderMaterial)beam.Material).SetShaderParameter("reach",range.Landmark);
        ((ShaderMaterial)streams.Material).SetShaderParameter("reach",range.Cascade);
        ribbon.SetShaderParameter("reach",range.Helix);
    }
    private readonly List<(Transform3D Pose, Color Tint)> pieces=new(540);
    private static readonly Color Carbon=new(.023f,.057f,.102f,0);
    private Color neon, secondary;
    public override void _Ready()
    {
        Name="NightStructures";
        streams.Material=new ShaderMaterial {Shader=GD.Load<Shader>("res://cascade.gdshader")};
        beam.Material=new ShaderMaterial {Shader=GD.Load<Shader>("res://structure.gdshader")};
        ribbon=new ShaderMaterial {Shader=GD.Load<Shader>("res://helix.gdshader")};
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
            // Short fans follow the edge of the road even on the alpine bends.
            foreach(int mast in new[]{25,75})
            {
                var station=Frame(road,at+mast);
                Vector3 Point(float x,float y)=>station*new Vector3(side*x,y,0);
                Bar(Point(4,-1.2f),Point(5.8f,10),.5f,Carbon);
                Bar(Point(3.76f,0),Point(5.48f,10),.085f,neon);
                Bar(Point(5.8f,10),Point(5.8f,11.5f),.21f,secondary);
                for(int i=-4;i<=4;i++)
                {
                    if(i==0) continue;
                    var socket=Frame(road,at+mast+i*4)*new Vector3(side*4.06f,.55f,0);
                    Bar(socket,Point(5.7f,6+Math.Abs(i)),.052f,i%2==0 ? neon : secondary);
                }
            }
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

    // A transverse transit ring, with suspension cables and curtains hanging below the deck.
    // The travel lane stays open in both directions. All pieces are laid out once on load.
    private void Aqueduct(Transform3D pose,int style,int section,bool cascade=true)
    {
        float rise=style switch {6=>24,7=>35,8=>30,_=>20};
        float bend=(section%2==0 ? 1 : -1)*.0016f;
        Vector3 Point(float x,float y,float z=0)=>pose*new Vector3(x,rise+y+x*x*.00073f,bend*x*x+z);
        for(int i=-12;i<12;i++)
        {
            float x=i*10;
            Bar(Point(x,0),Point(x+10,0),4,Carbon,1.56f);
            foreach(float side in new[]{-1.98f,1.98f})
            {
                Bar(Point(x,.5f,side),Point(x+10,.5f,side),.12f,neon);
                Bar(Point(x,-.78f,side),Point(x+10,-.78f,side),.074f,secondary);
            }
            if(i%3==0) Bar(Point(x,1),Point(x,2.1f),.16f,secondary);
        }
        foreach(int s in new[]{-1,1})
        {
            float x=48*s;
            float peak=style is 5 or 7 ? 35 : 22;
            var top=Point(x,peak);
            Bar(Point(x-6,-1),top,1.46f,Carbon);
            Bar(Point(x+6,-1),top,1.46f,Carbon);
            Bar(Point(x-5,-1,1),Point(x,peak,1),.18f,neon);
            Bar(Point(x+5,-1,1),Point(x,peak,1),.18f,neon);
            Bar(top,top+Vector3.Up*4,.31f,secondary);
            for(int j=-7;j<=7;j++)
                if(Math.Abs(j)>1) Bar(top,Point(x+j*5.7f,1),.065f,j%4==0 ? secondary : neon);
            if(!cascade) continue;
            for(int k=0;k<3;k++)
            {
                float anchor=(31+14*k)*s;
                float length=rise+28+17*k;
                var roof=Point(anchor,-1);
                var shape=new Vector3(12,length,1.7f);
                falls.Add(new(pose.Basis*Basis.FromScale(shape),roof-Vector3.Up*length*.5f));
            }
        }
        Flush(pose.Origin);
        if(!cascade) return;
        var stream=new MultiMesh {TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,Mesh=streams,
            UseColors=true,InstanceCount=falls.Count};
        for(int i=0;i<falls.Count;i++)
        {
            var t=falls[i];
            t.Origin-=pose.Origin;
            stream.SetInstanceTransform(i,t);
            stream.SetInstanceColor(i,i%3==1 ? secondary : neon);
        }
        var batch=new MultiMeshInstance3D {Multimesh=stream,Position=pose.Origin,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        spans.Add(batch);
        AddChild(batch);
        falls.Clear();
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
                    Bar(previous*panel,pose*panel,1.05f,Carbon,.52f);
                    if(k==6) continue;
                    // Recessed ribs are tangent to the arch, with narrow skylights.
                    float mid=a+Mathf.Pi/12;
                    var wall=new Vector3(5.84f*Mathf.Cos(mid),.2f+5.84f*Mathf.Sin(mid),0);
                    var centre=(previous*wall+pose*wall)*.5f;
                    var along=pose*wall-previous*wall;
                    var axis=along.Normalized();
                    var normal=(pose.Basis*wall).Normalized();
                    var tangent=axis.Cross(normal).Normalized();
                    var panelBasis=new Basis(tangent*2.7f,tangent.Cross(axis)*.22f,-along*1.03f);
                    pieces.Add((new(panelBasis,centre),Carbon));
                }
            }
            if(j==0 || j==13) Ring(pose,6.35f,.2f,12,neon,.12f);
        }
    }

    private void Sculpture(Transform3D pose,int style)
    {
        // Keep the floating sculpture clear of riders and adjacent hairpins.
        var centre=pose.TranslatedLocal(new(0,22,-24));
        if(style==5)
        {
            // Stacked ridgelines recall the Alpe's switchbacks.
            for(int i=0;i<6;i++)
            {
                var t=centre.TranslatedLocal(new(0,i*1.5f-8,-i*2));
                foreach(int side in new[]{-1,1})
                {
                    Bar(t*new Vector3(side*14,0,0),t*new Vector3(0,11,0),.24f,i%2==0 ? neon : secondary);
                    Bar(t*new Vector3(side*14,0,0),t*new Vector3(side*5,-3,0),.1f,neon);
                }
            }
        }
        else if(style==6)
        {
            // Ventoux beacon, with a lit observation platform and antenna.
            var basePoint=centre.Origin;
            Bar(basePoint-Vector3.Up*10,basePoint+Vector3.Up*11,3.8f,Carbon);
            Bar(basePoint+Vector3.Up*9,basePoint+Vector3.Up*22,.32f,secondary);
            for(int i=0;i<6;i++)
            {
                var level=centre.TranslatedLocal(new(0,i*1.25f,0)).RotatedLocal(Vector3.Right,Mathf.Pi/2);
                Ring(level,8-i*.8f,0,32,i%2==0 ? secondary : neon,.23f);
            }
            for(int i=0;i<8;i++)
            {
                var v=Vector3.Right.Rotated(Vector3.Up,i*Mathf.Tau/8);
                Bar(basePoint+v*3-Vector3.Up*10,basePoint+v*8,.14f,neon);
            }
        }
        else if(style==8)
        {
            for(int i=0;i<5;i++)
                Ring(centre.RotatedLocal(Vector3.Up,i*.63f).RotatedLocal(Vector3.Right,.55f),
                    12,0,36,i%2==0 ? neon : secondary,.16f);
            Ring(centre,4,0,6,secondary,.36f);
            Ring(centre.RotatedLocal(Vector3.Right,1.32f),16,0,60,neon,.12f);
        }
        else if(style is 3 or 7)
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
            int sides=style switch { 2=>6,4=>4,_=>48 };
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

    // Each outer district has a silhouette that can be recognised from either
    // side. Sample the road again at each arch so the gallery follows the bend.
    internal static int GalleryCount(int link)=>link switch { 24=>6,25=>12,26=>2,27=>8,_=>0 };
    internal const double GalleryLength=54;
    private void Gallery(int link,Road road,double at)
    {
        int count=GalleryCount(link);
        for(int i=0;i<count;i++)
        {
            float t=(float)i/(count-1);
            var pose=Frame(road,at+t*GalleryLength);
            var accent=i%3==0 ? secondary : neon;
            if(link==24)
            {
                var axis=pose.RotatedLocal(Vector3.Right,.43f*Mathf.Sin(t*Mathf.Tau));
                Ring(axis,8+1.6f*Mathf.Cos(t*Mathf.Tau),.2f,48,accent,.11f);
                continue;
            }
            foreach(int s in new[]{-1,1})
            {
                Vector3 P(float x,float y)=>pose*new Vector3(s*x,y,0);
                float crest=Mathf.Sin(t*Mathf.Tau+s*1.35f);
                if(link==26)
                {
                    // Twin summits, split along the peak.
                    Bar(P(11,-2),P(.55f,18),.8f,Carbon);
                    Bar(P(10.3f,-2),P(.22f,17.4f),.25f,accent);
                    Bar(P(12,-2),P(4,17),.12f,secondary);
                }
                else if(link==25)
                {
                    Bar(P(4.4f,-.5f),P(6,7+crest*3),.52f,Carbon);
                    Bar(P(4.1f,0),P(5.7f,7+crest*3),.13f,accent);
                    Bar(P(5.7f,7+crest*3),P(7.5f,7+crest*3),.16f,secondary);
                }
                else
                {
                    float h=8+crest*2;
                    Bar(P(7,-3),P(5,h),.89f,Carbon,1.8f);
                    Bar(P(6.5f,-3),P(4.5f,h),.11f,accent);
                    Bar(P(4.5f,h),P(1.5f,h+1.6f),.11f,secondary);
                }
            }
        }
    }

    // Three strands on a common indexed surface. Local frames follow the actual
    // road, including its bends. Only the light travels, entirely on the GPU.
    private void Helix(Road road,double at)
    {
        const int steps=80, strands=3;
        var points=new Vector3[(steps+1)*strands*2];
        var uv=new Vector2[points.Length];
        var colours=new Color[points.Length];
        var indices=new int[steps*strands*6];
        var centre=Frame(road,at+60).Origin;
        for(int i=0;i<=steps;i++)
        {
            float t=(float)i/steps;
            var pose=Frame(road,at+t*120);
            float bend=Mathf.Tau*(2*t-.11f*Mathf.Sin(t*Mathf.Tau));
            for(int j=0;j<strands;j++)
            {
                int k=2*(i*strands+j);
                for(int side=0;side<2;side++)
                {
                    float a=bend+j*Mathf.Tau/strands+(side-.5f)*.34f;
                    float r=6.3f+2.9f*Mathf.Pow(2*t-1,4)+.48f*Mathf.Sin(3*a);
                    points[k+side]=pose*new Vector3(Mathf.Cos(a)*r,1.3f+Mathf.Sin(a)*r,0)-centre;
                    colours[k+side]=j==1 ? secondary : neon;
                    uv[k+side]=new(t,side);
                }
                if(i==steps) continue;
                int p=3*k;
                indices[p]=k; indices[p+1]=k+1; indices[p+2]=k+2*strands;
                indices[p+3]=k+1; indices[p+4]=k+2*strands+1; indices[p+5]=k+2*strands;
            }
        }
        using var arrays=new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=points;
        arrays[(int)Mesh.ArrayType.TexUV]=uv;
        arrays[(int)Mesh.ArrayType.Color]=colours;
        arrays[(int)Mesh.ArrayType.Index]=indices;
        var geometry=new ArrayMesh();
        geometry.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        var node=new MeshInstance3D {Mesh=geometry,MaterialOverride=ribbon,Position=centre,
            VisibilityRangeEnd=340,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        helices.Add(node);
        AddChild(node);
    }

    internal void Build(int link,Road road)
    {
        var style=NightRegion.For(link);
        neon=style.Tint.SrgbToLinear();
        secondary=style.Halo.SrgbToLinear();
        if(TimedSection.For(link) is {Mountain:false} section)
        {
            foreach(double marker in new[]{section.Start,section.Finish})
            {
                var gate=Frame(road,marker);
                Color hue=marker==section.Start ? new(.12f,.84f,1) : new(.72f,1,.095f);
                foreach(int side in new[]{-1,1})
                {
                    Vector3 P(float x,float y)=>gate*new Vector3(side*x,y,0);
                    Bar(P(4.1f,0),P(4.1f,4.7f),.37f,Carbon);
                    Bar(P(3.88f,0),P(3.88f,4.4f),.075f,hue);
                    Bar(P(3.88f,4.4f),P(2.4f,5.2f),.09f,hue);
                    for(int i=0;i<5;i++)
                        Bar(P(3.18f+i*.21f,4.3f-i*.11f),P(3.08f+i*.21f,4.13f-i*.11f),.072f,hue);
                }
                Flush(gate.Origin);
            }
        }
        int n=0;
        if(link>=UrbanRoads.Access) { Urban(link,road); return; }
        // Keep the crossing above the trains. Water curtains here would fall
        // across the Corniche and the new city approach.
        if(link==0)
        {
            Aqueduct(Frame(road,124),style.Id,0,cascade:false);
            var arrival=Frame(road,78);
            Ring(arrival,9.3f,1,48,neon,.14f);
            Ring(arrival.TranslatedLocal(new(0,0,-1.7f)),9.9f,1,48,secondary,.09f);
            foreach(int x in new[]{-32,0,32})
            {
                var halo=arrival.TranslatedLocal(new(x,18,-5));
                Ring(halo,8.4f,0,64,neon,.135f);
                Ring(halo.TranslatedLocal(new(0,0,-.8f)),6.9f,0,64,secondary,.115f);
            }
            Flush(arrival.Origin);
        }
        int spanIndex=0;
        for(double at=road.Base+330;at<road.Length-155;at+=2250)
            Helix(road,at);
        for(double at=road.Base+124;at<road.Length-80;at+=1100)
            if(link is not (0 or 4) || at>600) Aqueduct(Frame(road,at),style.Id,spanIndex++);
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
            if(link is 0 or 4 && n==0) continue;
            if(n%3==0)
            {
                if(link>=24) Gallery(link,road,at);
                else
                {
                    Ring(pose,9.3f,1,36,neon,.14f);
                    Ring(pose.TranslatedLocal(new(0,0,-1.7f)),9.9f,1,36,secondary,.082f);
                    Sculpture(pose,style.Id);
                }
            }
            else if(n%3==1) Tunnel(road,at);
            else Bridge(road,at);
            Flush(pose.Origin);
        }
        if(!road.IsClimb) return;
        Arch(Frame(road,road.Base),false,0);
        for(double at=road.Base+1000;at<road.Length-40;at+=1000)
        {
            var post=Frame(road,at);
            Vector3 P(float x,float y)=>post*new Vector3(x,y,0);
            Bar(P(3.8f,0),P(3.8f,2),.12f,neon);
            Bar(P(3.8f,2),P(3.1f,2),.08f,secondary);
            Flush(post.Origin);
        }
        var summit=Frame(road,road.Length-2);
        Arch(summit,true,link switch {8=>6,9=>24,10=>3,_=>4});
        for(int i=0;i<5;i++)
            Ring(Frame(road,road.Length-2-3*i),6+i*1.65f,0,32,i%2==0 ? neon : secondary,.17f);
        Sculpture(summit,style.Id);
        // High above the turning platform, a different silhouette for each summit.
        var crown=summit.TranslatedLocal(new(0,32,-125));
        int sides=style.Id switch {5=>6,6=>96,7=>3,_=>64};
        for(int i=0;i<4;i++)
        {
            var plane=crown.RotatedLocal(Vector3.Up,style.Id==8 ? i*.56f : 0);
            Ring(plane,46+4*i,0,sides,i==1 ? secondary : neon,i==1 ? .63f : .22f,
                style.Id==6 ? 0 : Mathf.Pi*.5f+i*.064f);
        }
        for(int j=0;j<36;j++)
        {
            float a=j*Mathf.Tau/36;
            var axis=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0);
            Bar(crown*(axis*62),crown*(axis*(j%3==0 ? 70 : 64)),.36f,secondary);
        }
        Flush(summit.Origin);
    }
    private void Arch(Transform3D pose,bool finish,int sides)
    {
        foreach(int s in new[]{-1,1})
        {
            Vector3 P(float x,float y,float z=0)=>pose*new Vector3(s*x,y,z);
            var from=P(4,0);
            var elbow=P(4.5f,3.8f);
            var cap=P(3.35f,5.1f);
            Bar(from,elbow,.37f,Carbon);
            Bar(elbow,cap,.37f,Carbon);
            Bar(cap,P(0,5.1f),.37f,Carbon);
            for(int i=0;i<3;i++)
            {
                float d=i*.38f;
                var c=i==1 ? secondary : neon;
                Bar(P(3.8f+d,0,.24f),P(4.3f+d,3.8f,.24f),.062f,c);
                Bar(P(4.3f+d,3.8f,.24f),P(3.1f+d,4.96f+i*.17f,.24f),.062f,c);
                Bar(P(3.1f+d,4.96f+i*.17f,.24f),P(0,4.96f+i*.17f,.24f),.062f,c);
            }
            if(finish) Ring(pose.TranslatedLocal(new(s*5,5,0)),1.28f,0,sides,secondary,.08f);
        }
        Flush(pose.Origin);
    }
    private MultiMeshInstance3D Flush(Vector3 centre,Mesh? mesh=null,int range=0)
    {
        var batch=new MultiMesh {TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true,Mesh=mesh ?? beam,InstanceCount=pieces.Count};
        for(int i=0;i<pieces.Count;i++)
        {
            var (pose,tint)=pieces[i];
            pose.Origin-=centre;
            batch.SetInstanceTransform(i,pose);
            batch.SetInstanceColor(i,tint);
        }
        var group=new MultiMeshInstance3D { Multimesh=batch,Position=centre,Layers=CityWeather.Skyline,VisibilityRangeEnd=range>0 ? range : 850,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off };
        if(range==0) landmarks.Add(group);
        else
        {
            group.Name="Arcade"+GetChildCount();
            group.VisibilityRangeEndMargin=15;
        }
        AddChild(group);
        pieces.Clear();
        return group;
    }
}
