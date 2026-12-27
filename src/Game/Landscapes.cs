using CyclingSimulator.Core;
using Godot;

// World-space streaming keeps the scenery on both sides of a junction, including
// the previous route while turning back. Generate each roadside site once per visit.
internal partial class Landscapes : Node3D
{
    private enum Kind { Rock, Ridge, Bluff, Fir, Steel, Drum, Blade, Glass, Tree, Shrub, Spray, Falls, Wind }
    private readonly record struct Piece(Kind Kind,Transform3D Pose,Color Ink);
    private sealed record Site(int Link,int Index,Transform3D Pose);
    private readonly Dictionary<Vector2I,List<Vector2>> lanes=[];
    private readonly Dictionary<Vector2I,List<Site>> sites=[];
    private readonly Dictionary<Site,List<Piece>> cache=[];
    private readonly Dictionary<Kind,InstanceBatch> instances=[];
#if DEBUG
    private readonly bool profileScenery=OS.GetCmdlineUserArgs().Contains("--profile-scenery");
#endif
    private readonly HashSet<Site> active=[];
    private readonly List<Site> expired=[];
    internal double LastUpdateMs {get;private set;}
    internal double PeakUpdateMs {get;private set;}
    internal int InstanceCount {get;private set;}

    // MultiMesh 3D with colors uses three rows of four floats followed by RGBA.
    // Keep the staging area across visits, send one packed array per mesh.
    private sealed class InstanceBatch(MultiMesh mesh,float reach)
    {
        private float[] data=[];
        private float rangeSquared;
        public int Count {get;private set;}
        public void Begin(int tier)
        {
            Count=0;
            float radius=reach*(tier==2 ? 1 : .6f);
            rangeSquared=radius*radius;
        }
        public void Add(in Piece piece,Vector3 centre)
        {
            var pose=piece.Pose;
            var p=pose.Origin;
            if(centre.DistanceSquaredTo(p)>rangeSquared) return;
            int i=Count++*16;
            if(i==data.Length) Array.Resize(ref data,Math.Max(512,data.Length*2));
            var b=pose.Basis;
            data[i]=b.X.X;data[i+1]=b.Y.X;data[i+2]=b.Z.X;data[i+3]=p.X;
            data[i+4]=b.X.Y;data[i+5]=b.Y.Y;data[i+6]=b.Z.Y;data[i+7]=p.Y;
            data[i+8]=b.X.Z;data[i+9]=b.Y.Z;data[i+10]=b.Z.Z;data[i+11]=p.Z;
            var c=piece.Ink;
            data[i+12]=c.R;data[i+13]=c.G;data[i+14]=c.B;data[i+15]=c.A;
        }
        public void Commit()
        {
            if(mesh.InstanceCount!=data.Length/16) mesh.InstanceCount=data.Length/16;
            if(Count>0) mesh.Buffer=data;
            mesh.VisibleInstanceCount=Count;
        }
    }
    private readonly ShaderMaterial stone=new(),cladding=new(),glass=new(),haze=new();
    private readonly MeshInstance3D lagoon=new(){Name="SaltWater",Visible=false};
    private Vector3 previous;
    private int currentLink=-1;
    internal float WaterHeight=>lagoon.Position.Y;
    private int tier=-1;
    internal bool Salt=>Visible && lagoon.Visible;
    private static Vector2I Key(Vector3 p,int size)=>new(Mathf.FloorToInt(p.X/size),Mathf.FloorToInt(p.Z/size));
    private static Vector3 V(System.Numerics.Vector3 v)=>new(v.X,v.Y,v.Z);
    public override void _Ready()
    {
        Name="Landscapes";
        for(int link=0;link<RoadBook.Roads.Count;link++)
        {
            var road=RoadBook.Roads[link];
            for(int j=0;j<=road.Steps;j+=2)
            {
                var point=V(road[j].Centre);
                var key=Key(point,32);
                if(!lanes.TryGetValue(key,out var strip)) lanes[key]=strip=[];
                strip.Add(new(point.X,point.Z));
            }
            for(int j=0;32+j*56<road.Length;j++)
            {
                var station=road.At(32+j*56);
                var point=V(station.Centre);
                if(link==UrbanRoads.Skyline && point.Z<180) continue;
                if(link==UrbanRoads.Skyline) point.Y=0;
                var right=V(station.Right).Normalized();
                var key=Key(point,256);
                if(!sites.TryGetValue(key,out var strip)) sites[key]=strip=[];
                strip.Add(new(link,j,new(new Basis(right,Vector3.Up,right.Cross(Vector3.Up)),point)));
            }
        }
        Shader Load(string name)=>GD.Load<Shader>("res://"+name+".gdshader");
        stone.Shader=Load("strata");
        stone.SetShaderParameter("grit",new NoiseTexture2D {
            Width=512,Height=512,Seamless=true,GenerateMipmaps=true,
            Noise=new FastNoiseLite { Seed=1637,Frequency=.021f,FractalOctaves=6,
                FractalGain=.59f,NoiseType=FastNoiseLite.NoiseTypeEnum.SimplexSmooth }
        });
        cladding.Shader=Load("neopolis/transit");
        glass.Shader=Load("neopolis/glass");
        glass.SetShaderParameter("offices",GD.Load<Texture2D>("res://neopolis/offices.png"));
        cladding.SetShaderParameter("baked_light",GD.Load<Texture2D>("res://neopolis/arcade.png"));
        haze.Shader=Load("neopolis/vapour");
        foreach(var material in new[]{glass,cladding,haze}) material.SetShaderParameter("regional",true);
        void Register(Kind kind,Mesh mesh,ShaderMaterial surface,float reach)
        {
            var batch=new MultiMeshInstance3D{Name=kind.ToString(),Layers=CityWeather.Skyline,
                Multimesh=new MultiMesh{Mesh=mesh,TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,UseColors=true},
                MaterialOverride=surface,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,ExtraCullMargin=32};
            AddChild(batch);
            instances[kind]=new(batch.Multimesh,reach);
        }
        Register(Kind.Rock,Outcrop(0),stone,620);
        Register(Kind.Ridge,Outcrop(1),stone,620);
        Register(Kind.Bluff,Outcrop(2),stone,620);
        Register(Kind.Steel,new BoxMesh(),cladding,385);
        Register(Kind.Drum,GD.Load<ArrayMesh>("res://neopolis/spire3.obj"),glass,565);
        Register(Kind.Blade,GD.Load<ArrayMesh>("res://neopolis/spire5.obj"),glass,565);
        Register(Kind.Glass,GD.Load<ArrayMesh>("res://neopolis/spire4.obj"),glass,565);
        var leaves=new ShaderMaterial{Shader=Load("neopolis/canopy")};
        Register(Kind.Fir,Fir(),leaves,246);
        Register(Kind.Tree,CanalGarden.Grow(false),leaves,178);
        Register(Kind.Shrub,CanalGarden.Grow(true),leaves,106);
        Register(Kind.Spray,new QuadMesh(),haze,210);
        Register(Kind.Falls,new QuadMesh{SubdivideWidth=14,SubdivideDepth=13},new(){Shader=Load("neopolis/cascade")},212);
        Register(Kind.Wind,new BoxMesh(),new(){Shader=Load("turbine_blade")},458);
        lagoon.Mesh=new PlaneMesh{Size=new(1700,1700)};
        lagoon.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        AddChild(lagoon);
    }

    internal void Sea(ShaderMaterial surface)=>lagoon.MaterialOverride=surface;
    internal void Palette(Color tint)
    {
        glass.SetShaderParameter("palette",tint);
        cladding.SetShaderParameter("palette",tint);
        haze.SetShaderParameter("palette",tint);
    }
    internal void Climate(Vector2 climate)
    {
        if(!Visible) return;
        stone.SetShaderParameter("climate",climate);
        cladding.SetShaderParameter("climate",climate);
        glass.SetShaderParameter("climate",climate);
        haze.SetShaderParameter("climate",climate);
    }

    private bool Clear(Vector3 point,float radius)
    {
        var centre=new Vector2(point.X,point.Z);
        var cell=Key(point,32);
        int n=Mathf.CeilToInt(radius/32);
        for(int i=-n;i<=n;i++)
        for(int j=-n;j<=n;j++)
            if(lanes.TryGetValue(cell+new Vector2I(i,j),out var strip))
                foreach(var test in strip)
                    if(test.DistanceSquaredTo(centre)<radius*radius) return false;
        return true;
    }

    internal void Follow(Vector3 centre,int quality,int link)
    {
        if(quality==tier && link==currentLink && previous.DistanceSquaredTo(centre)<24*24) return;
        tier=quality;
        previous=centre;
        currentLink=link;
        Visible=quality>0;
        if(!Visible) { InstanceCount=0; LastUpdateMs=0; return; }
        var grid=Key(centre,256);
        long start=System.Diagnostics.Stopwatch.GetTimestamp();
        active.Clear();
        bool sea=false;
        // The second basin lies on the 110 m Lagon plateau. Don't extend it
        // over the approach, or across a neighbouring road below the spillway.
        bool upper=link==24 && centre.Y>109.9f;
        foreach(var batch in instances.Values) batch.Begin(tier);
        for(int i=-3;i<=3;i++)
        for(int j=-3;j<=3;j++)
        {
            if(!sites.TryGetValue(grid+new Vector2I(i,j),out var strip)) continue;
            foreach(var site in strip)
            {
                float distance=centre.DistanceTo(site.Pose.Origin);
                if(upper && distance<625 && site.Pose.Origin.Y<109) upper=false;
                if(distance>(tier==2 ? 675 : 405)) continue;
                if(NightRegion.For(site.Link).Id==1 && distance<355 && centre.Y<65) sea=true;
                if(!cache.TryGetValue(site,out var parts)) cache[site]=parts=Build(site);
                active.Add(site);
                foreach(var part in parts)
                    instances[part.Kind].Add(part,centre);
            }
        }
        lagoon.Visible=sea || upper;
        float level=Neopolis.Waterline+(upper ? 110 : 0);
        lagoon.Position=new(centre.X,level,centre.Z);
        glass.SetShaderParameter("waterline",level);
        cladding.SetShaderParameter("waterline",level);
        stone.SetShaderParameter("waterline",level);
        expired.Clear();
        foreach(var site in cache.Keys) if(!active.Contains(site)) expired.Add(site);
        foreach(var site in expired) cache.Remove(site);
        InstanceCount=0;
        foreach(var batch in instances.Values)
        {
            batch.Commit();
            InstanceCount+=batch.Count;
        }
        LastUpdateMs=System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        PeakUpdateMs=Math.Max(PeakUpdateMs,LastUpdateMs);
#if DEBUG
        if(profileScenery) GD.Print("LOAD_US "+LastUpdateMs*1000);
#endif
    }

    // Each profile shares its seam vertices. Radial ridges continue down the slope
    // while the fine fracture noise changes from one rock bed to the next.
    private static ArrayMesh Outcrop(int type)
    {
        using var tool=new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        const int sides=43, levels=14;
        var rng=new Random(615+type);
        Vector3[,] ring=new Vector3[levels,sides];
        for(int i=0;i<sides;i++)
        {
            float a=i*Mathf.Tau/sides;
            float fold=.077f*Mathf.Sin(6*a)+.06f*Mathf.Sin(13*a)+.054f*Mathf.Sin(17*a);
            for(int j=0;j<levels;j++)
            {
                float t=Math.Max(0,j-1)/(levels-2f);
                float y=j==0 ? -2.5f : t-.05f;
                float r=type switch {
                    1=>1-.94f*Mathf.Pow(t,.78f),
                    2=>1-.29f*t-.24f*Mathf.Pow(t,10),
                    _=>1-.87f*t*t};
                float ledge=type==2 ? .047f*Mathf.Sin(2*j+2.7f*Mathf.Sin(a*4)) : 0;
                r*=.89f+fold+.067f*Mathf.Cos(3*a+4*t)+.088f*(rng.NextSingle()-.5f)+ledge;
                float tilt=type==1 ? .38f : .11f;
                var point=new Vector2(r*Mathf.Cos(a)+tilt*t,r*Mathf.Sin(a)+.11f*t*Mathf.Sin(6*t)).LimitLength(1.18f);
                float erosion=.053f*Mathf.Sin(3*a+3*t)+.04f*Mathf.Sin(7*a)+.05f*rng.NextSingle();
                ring[j,i]=new(point.X,y+erosion*(type==2 ? .42f : 1),point.Y);
            }
        }
        for(int i=0;i<sides;i++)
        {
            int k=(i+1)%sides;
            for(int j=1;j<levels;j++)
            {
                tool.AddVertex(ring[j-1,i]);tool.AddVertex(ring[j-1,k]);tool.AddVertex(ring[j,i]);
                tool.AddVertex(ring[j-1,k]);tool.AddVertex(ring[j,k]);tool.AddVertex(ring[j,i]);
            }
            tool.AddVertex(ring[levels-1,i]);tool.AddVertex(ring[levels-1,k]);
            tool.AddVertex(new(type==1 ? .38f : .11f,1.03f,0));
        }
        tool.GenerateNormals();
        tool.Index();
        return tool.Commit();
    }

    private static ArrayMesh Fir()
    {
        using var tool=new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        var random=new Random(74);
        for(int j=0;j<8;j++)
        {
            float h=.06f+j*.106f;
            float radius=.21f-.02f*j;
            for(int i=0;i<11;i++)
            {
                float angle=i*Mathf.Tau/11+j*1.93f;
                var axis=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
                var tip=axis*radius*(.75f+.33f*random.NextSingle())+Vector3.Up*(h+.04f*random.NextSingle());
                var fan=axis.Cross(Vector3.Up)*radius*(.18f+.23f*random.NextSingle());
                var crown=Vector3.Up*(h+.26f-.012f*j);
                tool.SetUV(new(1,.32f+h*.35f));tool.AddVertex(tip-fan);
                tool.SetUV(new(1,.95f));tool.AddVertex(crown);
                tool.SetUV(new(1,.5f+h*.36f));tool.AddVertex(tip+fan);
            }
        }
        tool.GenerateNormals();
        return tool.Commit();
    }

    private List<Piece> Build(Site site)
    {
        List<Piece> parts=[];
        var frame=site.Pose;
        var origin=frame.Origin;
        if(origin.X is >-235 and <820 && origin.Z is >1120 and <1640) return parts;
        var style=NightRegion.For(site.Link);
        int id=style.Id;
        var rand=new Random(7039*site.Link+199*site.Index+353);
        float R()=>rand.NextSingle();
        var neon=style.Tint.SrgbToLinear();
        var amber=style.Halo.SrgbToLinear();
        var dark=new Color(.018f,.035f,.055f);
        void Put(Kind kind,Transform3D pose,Vector3 scale,Color color)=>
            parts.Add(new(kind,new(pose.Basis.ScaledLocal(scale),pose.Origin),color));
        void Box(Transform3D pose,Vector3 p,Vector3 size,Color color)=>Put(Kind.Steel,pose.TranslatedLocal(p),size,color);
        bool trees=id==2 || id==0 || id==4;
        bool sea=id==1;
        bool snow=id is 5 or 7 or 8;
        int n=site.Index;
        for(int side=-1;side<=1;side+=2)
        {
            var axis=frame.RotatedLocal(Vector3.Up,side>0 ? 0 : Mathf.Pi);
            // Keep the urban skyline free of rock formations.
            for(int j=0;site.Link<UrbanRoads.Access && j<3;j++)
            {
                float radius=12+R()*18+j*10;
                float height=(12+R()*37+22*j)*(sea ? .21f : snow ? 1.51f : id==3 ? 1.53f : trees ? .75f : 1);
                if(j==0 && (side>0 ? n%5 : (n+2)%5)<2) continue;
                var peak=axis.TranslatedLocal(new(36+46*j+R()*35,-5-j*6,R()*44-22));
                if(!Clear(peak.Origin,7+radius*1.21f)) continue;
                var shade=id switch {
                    1=>new Color(.12f,.25f,.31f),2=>new(.045f,.17f,.098f),3=>new(.27f,.071f,.043f),
                    4=>new(.164f,.088f,.235f),6=>new(.42f,.31f,.19f),
                    _=>new(.075f,.155f,.23f)};
                var rock=shade*(.73f+.39f*R());
                rock.A=snow ? 1 : id==3 ? .65f : id==6 ? .36f : .07f;
                var form=(j+n+(side>0 ? 1 : 0))%3;
                var profile=form==0 ? Kind.Rock : form==1 || (snow && j>0) ? Kind.Ridge : Kind.Bluff;
                Put(profile,peak.RotatedLocal(Vector3.Up,6*R()),new(radius,height,radius*.92f),rock);
            }
            if((n+(side>0 ? 1 : 0))%(snow ? 4 : 3)==0 || id is 0 or 4)
            {
                var tower=axis.TranslatedLocal(new(42+R()*65,-3+R()*12,R()*26-13));
                float scale=.49f+.51f*R();
                if(Clear(tower.Origin,7+scale*21))
                {
                    float high=(.26f+.9f*R())*(trees ? .74f : sea ? .45f : snow ? .52f : 1);
                    var family=id switch {1 or 5 or 6=>Kind.Drum,3 or 7 or 8=>Kind.Blade,4=>Kind.Glass,
                        _=>n%2==0 ? Kind.Drum : Kind.Glass};
                    Put(family,tower,new(scale,high,scale),new(R(),R(),R()));
                }
            }
            if(site.Link==UrbanRoads.Skyline) continue;
            // Every roadside gallery is supported down to the valley floor.
            var p=axis.TranslatedLocal(new(15.5f,0,0));
            if(!Clear(p.Origin,15.25f)) continue;
            // Break the built frontage into stretches of wooded moraine or basalt.
            // Separate random stream keeps the opposite bank stable.
            var wild=new Random(1559*site.Link+37*n+side);
            float W()=>wild.NextSingle();
            float district=Mathf.Sin(n*.63f+site.Link*2.7f+side*1.5f);
            if(!sea && id!=0 && district>(snow ? -.39f : .06f))
            {
                bool torrent=!snow && id!=3 && district>.81f;
                float crest=torrent ? 14+W()*18 : snow ? 4+W()*7 : 3+W()*5;
                for(int b=-1;b<=1;b++)
                {
                    var ground=p.TranslatedLocal(new(1,-.8f,b*5.2f));
                    float h=crest*(b==0 ? 1 : .53f+.41f*W());
                    var tone=snow ? new Color(.115f,.19f,.26f,1) : id==3 ?
                        new Color(.28f,.079f,.037f,.65f) : new Color(.068f,.145f,.127f,.09f);
                    Put(Kind.Bluff,ground.RotatedLocal(Vector3.Up,W()*6),new(4.85f,h,4.7f),tone);
                    if(id==3) continue;
                    for(int t=0;t<9;t++)
                    {
                        float size=3+W()*6;
                        float x=(W()-.5f)*4;
                        var root=ground.TranslatedLocal(new(x,h*.8f-1,(W()-.5f)*4));
                        var tint=snow ? new Color(.2f,.41f,.49f) : W()<.16f ?
                            new Color(.72f,.24f,.043f) : new Color(.046f,.28f+.24f*W(),.16f);
                        Put(Kind.Fir,root.RotatedLocal(Vector3.Up,W()*6),new(size,size+h*.15f,size),tint);
                    }
                }
                if(id!=3)
                {
                    for(int t=0;t<14;t++)
                    {
                        float size=3+W()*8;
                        float offset=W()*13-6.5f;
                        var root=p.TranslatedLocal(new(-4.4f-W()*1.7f,-2,offset));
                        var tint=snow ? new Color(.16f,.34f,.45f) : new Color(.04f,.4f,.18f);
                        if(torrent && Mathf.Abs(offset)<3) continue;
                        Put(Kind.Fir,root.RotatedLocal(Vector3.Up,W()*6),Vector3.One*size,tint);
                    }
                }
                if(torrent)
                {
                    var source=p.TranslatedLocal(new(-.64f,crest*.87f,0)).RotatedLocal(Vector3.Up,-Mathf.Pi/2);
                    for(int part=-1;part<=1;part++)
                        Put(Kind.Falls,source.TranslatedLocal(new(part*1.6f,-W(),0)),new(1.7f,crest+3,5.6f+W()),neon);
                    Put(Kind.Spray,p.TranslatedLocal(new(-6,-.6f,0)),new(24,11,1),new(.25f,.53f,.67f));
                }
                continue;
            }
            float top=sea ? .5f : 1.3f+R()*4;
            if(sea && side==(n%2==0 ? 1 : -1))
            {
                // Three tapered sails share the same world-space hub in the vertex shader.
                float h=20+R()*10;
                Box(p,new(0,(h-12)*.5f,0),new(1.09f,h+12,1.22f),dark);
                Box(p,new(-.57f,h*.52f,0),new(.044f,h*.91f,.25f),neon);
                Box(p,new(0,h,0),new(3.21f,1.41f,1.72f),dark);
                for(int blade=0;blade<3;blade++)
                {
                    var hub=p.TranslatedLocal(new(-1.75f,h,0)).RotatedLocal(Vector3.Right,blade*Mathf.Tau/3);
                    Put(Kind.Wind,hub,new(.35f,13,1.34f),neon);
                }
                continue;
            }
            // Break up the built frontage with alternating open vistas.
            if((side>0 ? n : n+2)%5<2 && !sea) continue;
            bool green=trees || sea || id==6;
            float deck=green ? top : top+(snow ? 1.8f : 4.5f);
            if(id==2 && (n+side)%3==0)
            {
                // Compact islands of trees interrupt the formal promenade.
                Put(Kind.Rock,p,new(7.5f,3.8f,7.5f),new(.054f,.19f,.11f,.07f));
                for(int tree=0;tree<6;tree++)
                {
                    float a=tree*Mathf.Tau/6;
                    var root=p.TranslatedLocal(new(2*Mathf.Cos(a),2.52f,2*Mathf.Sin(a)));
                    Put(Kind.Tree,root.RotatedLocal(Vector3.Up,a),Vector3.One*(1.15f+R()),new(.13f,.41f,.09f));
                }
                continue;
            }
            Box(p,new(0,(deck-22)*.5f,0),new(7,22+deck,16.9f),dark);
            Box(p,new(-3.52f,deck-2.06f,0),new(.12f,3.8f,16.72f),new(.36f,.15f,.055f));
            foreach(float y in new[]{deck-4.1f,deck})
            {
                Box(p,new(-1,y,0),new(8.9f,.42f,18.3f),dark);
                Box(p,new(-5.47f,y,0),new(.08f,.067f,18.34f),y==deck ? neon : amber);
            }
            foreach(int end in new[]{-1,1})
            {
                // Recesses, illuminated columns and floor plates on the approach facade.
                Box(p,new(0,deck-2.1f,end*8.46f),new(6.88f,3.7f,.13f),new(.36f,.14f,.065f));
                for(int slat=-3;slat<=3;slat++)
                {
                    Box(p,new(slat,deck-5.22f,end*8.64f),new(.23f,10.72f,.28f),dark);
                    if(slat%3==0)
                        Box(p,new(slat,deck-3.85f,end*8.81f),new(.062f,7.02f,.06f),slat==0 ? amber : neon);
                }
                Box(p,new(-1,deck-.11f,end*9.17f),new(8.89f,.061f,.063f),neon);
            }
            if(id==4 || id==6)
            {
                for(int j=-7;j<=7;j++)
                {
                    float angle=j*.19f;
                    var shade=p.TranslatedLocal(new(0,deck+.12f,j*1.14f)).RotatedLocal(Vector3.Back,angle*.39f);
                    float h=3+3*Mathf.Cos(angle);
                    Box(shade,new(0,h,0),new(9,.32f,.92f),dark);
                    Box(shade,new(-4.52f,h,0),new(.08f,.118f,.92f),amber);
                    Box(shade,new(0,h*.5f,0),new(.21f,h,.24f),dark);
                }
            }
            for(int i=-4;i<=4;i++)
            {
                float z=i*2.08f;
                Box(p,new(-4.52f,deck-2,z),new(.274f,4,.28f),dark);
                if(green && id is not (4 or 6))
                {
                    float size=.79f+R()*.83f;
                    if(i%2==0) Put(Kind.Tree,p.TranslatedLocal(new(-2,deck+.2f,z)).RotatedLocal(Vector3.Up,6*R()),
                        Vector3.One*size,id==6 || i==-2 ? new(.65f,.14f,.034f) : new(.034f,.32f,.11f));
                    Put(Kind.Shrub,p.TranslatedLocal(new(-4.83f,deck+.2f,z)),Vector3.One*1.56f,new(.09f,.25f,.11f));
                }
                else if(!green)
                {
                    float h=2+(snow ? 4 : 9)*Mathf.Pow(Mathf.Cos(i*.38f),2);
                    var fin=p.TranslatedLocal(new(-1,deck,z)).RotatedLocal(Vector3.Back,id==3 ? -.38f : .21f);
                    Box(fin,new(0,h*.5f,0),new(.62f,h,.67f),dark);
                    Box(fin,new(-.33f,h*.55f,0),new(.064f,h*.83f,.19f),i%3==0 ? amber : neon);
                    if(id==3) Box(fin,new(0,h,0),new(.77f,.31f,.86f),amber);
                }
            }
            if(!sea && (n+side)%3==0)
            {
                var lip=p.TranslatedLocal(new(-5.46f,deck+.16f,1)).RotatedLocal(Vector3.Up,-Mathf.Pi/2);
                Put(Kind.Falls,lip,new(4.62f,deck+6,2.1f),neon);
            }
            Put(Kind.Spray,p.TranslatedLocal(new(-3,-2.5f,0)),new(46,15,1),neon.Lerp(new(.23f,.31f,.52f),.49f));
        }
        return parts;
    }
}
