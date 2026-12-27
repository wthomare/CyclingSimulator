using CyclingSimulator.Core;
using Godot;

// District chainage 0 is the junction between Estuaire and Lagune.
internal partial class Neopolis : Node3D
{
    private readonly record struct Piece(Transform3D Pose,Color Ink);
    private readonly List<Piece> blocks=[];
    private readonly List<Piece> cars=[];
    private readonly List<Piece> crowns=[],plants=[],vapour=[];
    private readonly ShaderMaterial mist=new(),glass=new(),water=new();
    private readonly List<Piece> lanterns=[];
    private readonly Node3D pools=new(){Name="SpillwayLight"};
    internal void Detail(bool advanced)=>pools.Visible=advanced;
    internal void Climate(Vector2 climate)
    {
        water.SetShaderParameter("climate",climate);
        mist.SetShaderParameter("climate",climate);
        glass.SetShaderParameter("climate",climate);
        transit.SetShaderParameter("climate",climate);
    }
    private readonly List<Piece> falls=[],spray=[];
    private readonly List<Vector2> rails=[];
    internal const int Arrival=-57;
    private static readonly int[] Crossings=[Arrival,104,471,715];
    private readonly ShaderMaterial transit=new();
    private readonly List<Vector2> lanes=[];
    private readonly Random rng=new(1956);
    private readonly Node3D express=new() { Name="Metro" };
    private readonly List<Node3D> lines=[];
    private double clock;
    private readonly Node3D[] shuttles=new Node3D[12];
    private static readonly Color Steel=new(.016f,.033f,.066f), Cyan=new(.05f,.62f,1),
        Amber=new(1,.32f,.068f), Ruby=new(1,.035f,.008f);

    private static Transform3D Frame(double distance)
    {
        var road=RoadBook.Roads[distance<0 ? 3 : 0];
        var station=road.At(distance<0 ? road.Length+distance : distance);
        Vector3 r=new(station.Right.X,0,station.Right.Z);
        return new(new Basis(r,Vector3.Up,r.Cross(Vector3.Up)),
            new(station.Centre.X,station.Centre.Y,station.Centre.Z));
    }

    private bool Clear(Vector3 point,float radius)
    {
        Vector2 centre=new(point.X,point.Z);
        foreach(var lane in lanes)
            if(centre.DistanceSquaredTo(lane)<radius*radius) return false;
        return true;
    }

    private static MultiMeshInstance3D Batch(Mesh mesh,ShaderMaterial surface,List<Piece> pieces)
    {
        var batch=new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
            UseColors=true, Mesh=mesh, InstanceCount=pieces.Count };
        for(int i=0;i<pieces.Count;i++)
        {
            batch.SetInstanceTransform(i,pieces[i].Pose);
            batch.SetInstanceColor(i,pieces[i].Ink);
        }
        return new() { Multimesh=batch,MaterialOverride=surface,Layers=CityWeather.Skyline,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off };
    }

    private static void Box(List<Piece> list,Transform3D pose,Vector3 centre,Vector3 size,Color ink)
        =>list.Add(new(pose*new Transform3D(Basis.FromScale(size),centre),ink));

    private void Towers()
    {
        glass.Shader=GD.Load<Shader>("res://neopolis/glass.gdshader");
        glass.SetShaderParameter("offices",GD.Load<Texture2D>("res://neopolis/offices.png"));
        var occupied=new List<(Vector2 point,float size)>();
        var spans=new List<(Vector3 p,float height)>();
        var facades=new List<Piece>();
        // Reserve a skyline silhouette above the junction. The two
        // setbacks carry a lit observation ring and its mechanical floor.
        var avenue=Frame(-130);
        // Keep the crown near the vanishing point but away from the roads
        // and the railway on the far side of the interchange.
        var landmark=(from depth in new[]{183,210,239,265,299}
                      from x in new[]{9,-8,24,-22,35,-39}
                      let site=avenue.TranslatedLocal(new Vector3(x,0,-depth))
                      where Clear(site.Origin,25) && !rails.Any(p=>p.DistanceTo(new(site.Origin.X,site.Origin.Z))<25)
                      select site).FirstOrDefault();
        if(landmark!=default)
        {
            occupied.Add((new(landmark.Origin.X,landmark.Origin.Z),1.22f));
            var tower=Batch(GD.Load<ArrayMesh>("res://neopolis/spire3.obj"),glass,
                [new(new(landmark.Basis.ScaledLocal(new(.81f,1.81f,.81f)),landmark.Origin),new(.88f,.77f,.24f))]);
            tower.Name="Phare";
            AddChild(tower);
            for(int j=0;j<72;j++)
            {
                var radial=landmark.RotatedLocal(Vector3.Up,j*Mathf.Tau/72);
                Box(blocks,radial,new(0,64,17),new(1.61f,1.44f,5.9f),Steel);
                Box(blocks,radial,new(0,64.44f,20),new(1.78f,.36f,.25f),new(.21f,.92f,1f));
                Box(blocks,radial,new(0,63.3f,19.9f),new(1.76f,.095f,.3f),Cyan);
                if(j%6==0)
                    Box(blocks,radial,new(0,72,12),new(.25f,22,.24f),new(.09f,.46f,.95f));
                if(j%3==0)
                    Box(blocks,radial.TranslatedLocal(new(0,59,15)).RotatedLocal(Vector3.Right,.55f),Vector3.Zero,new(.34f,10,.34f),Steel);
            }
        }
        // Lower waterfront observatories interrupt the skyline at the canal bends.
        List<Piece> hotels=[];
        foreach(int s in new[]{-46,147,320,545,783})
        {
            var frame=Frame(s);
            int sign=s==320 || s==783 ? -1 : 1;
            var p=frame*new Vector3(sign*20,0,0);
            Vector2 centre=new(p.X,p.Z);
            if(!Clear(p,18) || rails.Any(b=>b.DistanceTo(centre)<17)) continue;
            occupied.Add((centre,.75f));
            hotels.Add(new(new(frame.Basis.ScaledLocal(new(.78f,.36f,.78f)),p),new(.84f,.75f,.41f)));
            // Radial louvres and a light rail around the cantilevered restaurant.
            for(int j=0;j<36;j++)
            {
                var radial=new Transform3D(frame.Basis.Rotated(Vector3.Up,j*Mathf.Tau/36),p);
                Box(blocks,radial,new(0,6.9f,11.86f),new(.109f,3.8f,.45f),Steel);
                Box(blocks,radial,new(0,5.63f,12.24f),new(2.21f,.36f,.91f),Steel);
                Box(blocks,radial,new(0,5.41f,12.65f),new(2.24f,.08f,.1f),Amber);
            }
        }
        if(hotels.Count>0)
        {
            var hotel=Batch(GD.Load<ArrayMesh>("res://neopolis/spire3.obj"),glass,hotels);
            hotel.Name="Observatories";
            AddChild(hotel);
        }
        for(int zone=-1;zone<4;zone++)
        {
            List<Piece>[] lots=[[],[],[],[],[],[]];
            for(int row=0;row<6;row++)
            for(int side=-1;side<=1;side+=2)
            for(int k=0;k<8;k++)
            {
                double s=zone*300+k*38+rng.Next(-7,8);
                var frame=Frame(s);
                float setback=side*(row*52+rng.Next(36,57));
                Vector3 p=frame*new Vector3(setback,rng.Next(-24,14),0);
                float size=rng.Next(66,114)*.01f;
                if(!Clear(p,24*size+10)) continue;
                var sight=avenue.AffineInverse()*p;
                if(sight.Z<0 && sight.Z>-235 && Math.Abs(sight.X)<20*size+4) continue;
                Vector2 centre=new(p.X,p.Z);
                if(rails.Any(b=>b.DistanceTo(centre)<23*size+5)) continue;
                if(occupied.Any(b=>b.point.DistanceTo(centre)<18*(size+b.size))) continue;
                occupied.Add((centre,size));
                float h=.68f+row*.18f+rng.NextSingle()*.94f;
                if(row<3 && (row+k)%3==0) h*=1.68f;
                var basis=frame.Basis.Rotated(Vector3.Up,rng.NextSingle()*.44f-.22f);
                int family=rng.Next(3);
                if((k+row+zone+side+6)%3!=0 && row<4) family=3+(family+zone+1)%3;
                if(row<3)
                {
                    var shell=new Transform3D(basis.ScaledLocal(new(size,h,size)),p);
                    if(family==3)
                    {
                        // Suspended service decks, finned lift shaft and roof lights.
                        for(int j=0;j<20;j++)
                        {
                            var bay=shell.RotatedLocal(Vector3.Up,j*Mathf.Tau/20);
                            Box(facades,bay,new(0,20,14.4f),new(.42f,66,.72f),Steel);
                            Box(facades,bay,new(0,52,12.4f),new(.42f,.6f,4.7f),Steel);
                            if(j%4==0) Box(facades,bay,new(0,28,14.79f),new(.14f,42,.06f),Cyan);
                        }
                    }
                    if(family is 0 or 2)
                    {
                        for(int sign=-1;sign<=1;sign+=2)
                        for(int j=-4;j<=4;j++)
                        {
                            var bay=shell.TranslatedLocal(new Vector3(j*2.52f,29,sign*12.06f));
                            Box(facades,bay,Vector3.Zero,new(.21f,116,.59f),Steel);
                            if(j%3==0)
                                Box(facades,bay,new(0,16,.31f*sign),new(.095f,45,.09f),Cyan);
                        }
                    }
                    if(row==1 && family!=2) spans.Add((p,p.Y+55*h));
                }
                lots[family].Add(new(new(basis.ScaledLocal(new(size,h,size)),p),
                    new(rng.NextSingle(),rng.NextSingle(),rng.NextSingle())));
            }
            for(int i=0;i<lots.Length;i++)
                if(lots[i].Count>0)
                {
                    var towers=Batch(GD.Load<ArrayMesh>($"res://neopolis/spire{i}.obj"),glass,lots[i]);
                    towers.VisibilityRangeEnd=950;
                    AddChild(towers);
                }
        }
        // Span adjoining tower cores, using world elevations so that every
        // bridge lands inside both buildings even on the sloping bank.
        var linked=new HashSet<Vector3>();
        for(int i=0;i<spans.Count;i++)
        {
            var a=spans[i];
            if(linked.Contains(a.p)) continue;
            foreach(var b in spans.Skip(i+1).OrderBy(b=>a.p.DistanceSquaredTo(b.p)))
            {
                if(linked.Contains(b.p)) continue;
                float y=Mathf.Min(a.height,b.height)-9;
                if(y<Mathf.Max(a.p.Y,b.p.Y)+21) continue;
                var start=new Vector3(a.p.X,y,a.p.Z);
                var end=new Vector3(b.p.X,y,b.p.Z);
                var dir=end-start;
                float span=dir.Length();
                if(span<38 || span>105) continue;
                linked.Add(a.p);linked.Add(b.p);
                var deck=new Transform3D(Basis.LookingAt(dir.Normalized(),Vector3.Up),start.Lerp(end,.5f));
                Box(facades,deck,Vector3.Zero,new(4.2f,3.8f,span),new(.36f,.15f,.045f));
                for(int sign=-1;sign<=1;sign+=2)
                {
                    Box(facades,deck,new(0,sign*1.93f,0),new(4.9f,.51f,span),Steel);
                    Box(facades,deck,new(0,sign*1.52f,0),new(4.73f,.086f,span),i%3==0 ? Amber : Cyan);
                }
                for(float z=5;z<span-5;z+=3.8f)
                    Box(facades,deck,new(0,0,z-span*.5f),new(4.45f,3.82f,.29f),Steel);
                break;
            }
        }
        foreach(var group in facades.GroupBy(p=>(int)Math.Floor(p.Pose.Origin.X/140)))
        {
            var detail=Batch(new BoxMesh{Size=Vector3.One},transit,group.ToList());
            detail.Name="SkyDeck"+group.Key;
            detail.VisibilityRangeEnd=425;
            AddChild(detail);
        }
    }

    // Group local details so the camera can cull whole blocks of the canal.
    private void LocalBatches(Mesh mesh,string shader,List<Piece> pieces,string name,float range)
    {
        var material=new ShaderMaterial {Shader=GD.Load<Shader>($"res://neopolis/{shader}.gdshader")};
        int index=0;
        foreach(var group in pieces.GroupBy(p=>(int)Math.Floor(p.Pose.Origin.X/106)))
        {
            var batch=Batch(mesh,material,group.ToList());
            batch.Name=name+index++;
            batch.VisibilityRangeEnd=range;
            batch.ExtraCullMargin=10;
            AddChild(batch);
        }
    }

    private void Terrace(int s,int side)
    {
        var frame=Frame(s);
        void Slab(float x,float y,float z,float w,float h,float length,Color color)
            =>Box(blocks,frame,new(x*side,y,z),new(w,h,length),color);
        if(!Clear(frame*new Vector3(19*side,0,0),17)) return;
        Slab(20,-19,0,11,55,26,Steel);
        // Keep planter strips on actual terraces, including the inside of bends.
        PlantStrip(frame,side*11.19f,3.42f,s);
        if(s==-96 || s==-128)
        {
            for(int j=-2;j<=2;j++)
            {
                float at=j*5.7f;
                var joint=frame.TranslatedLocal(new(side*11.63f,.41f,at))
                    .RotatedLocal(Vector3.Back,-side*.29f);
                Box(blocks,joint,Vector3.Zero,new(.59f,5.4f,1.08f),Steel);
                Box(blocks,joint,new(-side*.31f,0,0),new(.045f,4.92f,.73f),new(.041f,.062f,.068f));
                Slab(11.25f,2.77f,at,1.92f,.23f,4.9f,Steel);
                var light=frame.TranslatedLocal(new Vector3(side*11.14f,.66f,at));
                Box(lanterns,light,Vector3.Zero,new(3.2f,3.98f,6.6f),new(.78f,.36f,.102f));
                Slab(11.14f,2.61f,at,.21f,.085f,4.33f,new(1,.63f,.24f));
            }
        }
        Slab(14.36f,3,0,.24f,10,26,new(.01f,.8f,.17f));
        // Cantilevered gallery ends. The short horizontal vanes catch strip light.
        for(int end=-1;end<=1;end+=2)
        {
            // The plaza exposes the end walls of the first waterfront blocks.
            if(Math.Abs(s)<=96)
            {
                for(int level=0;level<2;level++)
                {
                    float y=level*5;
                    Slab(20,y-1.6f,13.16f*end,11,.12f,.25f,level==0 ? Cyan : Amber);
                    for(int bay=0;bay<5;bay++)
                    {
                        float x=15.6f+bay*2.15f;
                        Slab(x,y+.34f,13.12f*end,1.78f,2.95f,.16f,
                            (bay+level)%3==0 ? new(.044f,.19f,.32f) : new(.39f,.154f,.054f));
                        Slab(x,y+.34f,13.26f*end,.105f,3.04f,.18f,Steel);
                        Slab(x,y+1.86f,13.33f*end,2.08f,.18f,.61f,Steel);
                    }
                }
            }
            Slab(13.45f,1.3f,12.76f*end,2.4f,14,.48f,Steel);
            Slab(12.19f,1.3f,12.76f*end,.08f,12,.14f,Cyan);
            for(int j=0;j<8;j++)
                Slab(13.18f,-1.7f+j*.52f,13.07f*end,2.08f,.18f,.18f,Steel);
            var brace=frame.TranslatedLocal(new Vector3(12.3f*side,-4.1f,9.3f*end));
            Box(blocks,brace.RotatedLocal(Vector3.Back,-side*.44f),Vector3.Zero,new(.72f,6,.83f),Steel);
        }
        for(int i=0;i<2;i++)
        {
            float y=i*5-2;
            Slab(17,y,0,9,.85f,27,Steel);
            Slab(12.45f,y,0,.12f,.065f,26,i==1 ? new(.67f,.31f,.13f) : Cyan);
            Slab(12.45f,y+.94f,0,.1f,.075f,26,Steel);
            Slab(12.45f,y+1.35f,0,.085f,.08f,26,Steel);
            for(int j=-5;j<=5;j++)
            {
                Slab(14,y+1.6f,j*2.35f,.2f,2.4f,2.05f,j%4==0 ? Steel : new(.36f,.15f,.045f));
                Slab(12.46f,y+.89f,j*2.35f,.078f,.96f,.078f,Steel);
                Slab(13.5f,y+4.41f,j*2.35f,.24f,.085f,1.24f,new(.98f,.7f,.36f));
                Slab(13,y+1.8f,j*2.35f-.98f,.7f,3.8f,.17f,Steel);
            }
        }
        Slab(17,8,0,9,.85f,27,Steel);
        Slab(12.45f,8,0,.12f,.1f,26,Cyan);
        // Planters on the shopping gallery. Keep the train deck clear above.
        Slab(11.9f,3,0,1.96f,.72f,26,Steel);
        Slab(10.9f,3.2f,0,.07f,.06f,26,Amber);
        for(int j=-2;j<=2;j++)
        {
            if(j==0 || j==1) continue;
            float z=j*4.85f;
            float scale=.82f+rng.NextSingle()*.45f;
            Slab(11.86f,4.35f,z,.18f,2.4f,.19f,Steel);
            var trunk=frame.TranslatedLocal(new Vector3(11.86f*side,3.25f,z));
            for(int branch=-1;branch<=1;branch+=2)
            {
                var joint=trunk.TranslatedLocal(new Vector3(0,1.44f,0));
                Box(blocks,joint.RotatedLocal(Vector3.Right,branch*.83f),new(0,.52f,0),new(.12f,1.14f,.12f),Steel);
            }
            var basis=trunk.Basis.Rotated(Vector3.Up,rng.NextSingle()*6).ScaledLocal(Vector3.One*scale);
            crowns.Add(new(new(basis,trunk.Origin),j==-1 ? new(.79f,.098f,.13f) : new(.32f,.039f,.086f)));
        }
        if(s%128==0 && s!=-128)
        {
            // Double-sided vertical station blade above the pedestrian deck.
            var blade=frame.TranslatedLocal(new Vector3(10.55f*side,4.52f,-8));
            Box(blocks,blade,Vector3.Zero,new(1.37f,6.6f,.28f),Steel);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Box(blocks,blade,new(.66f*sign,0,0),new(.042f,6.6f,.32f),sign<0 ? Cyan : Ruby);
                AddChild(new Label3D {
                    Text="N\nE\nO\n/\n"+(Math.Abs(s/32)%10),Font=RideStyle.Digits,
                    FontSize=82,PixelSize=.011f,OutlineSize=0,DoubleSided=false,
                    Layers=CityWeather.Skyline,Modulate=new(1.55f,.39f,.21f),
                    VisibilityRangeEnd=140,
                    Transform=blade.TranslatedLocal(new Vector3(0,0,.17f*sign))
                        .RotatedLocal(Vector3.Up,sign==1 ? 0 : Mathf.Pi)
                });
            }
        }
        // Leave some terraces dry. The other galleries feed either a broad
        // curtain or three stepped chutes, with a common catch basin.
        if(s%160==0) return;
        int streams=s==-96 ? 2 : s%96==0 ? 1 : 3;
        float width=s==-96 ? 5.18f : streams==1 ? 8.45f : 2.27f;
        for(int i=0;i<streams;i++)
        {
            float z=s==-96 ? -.27f+6.03f*i : streams==1 ? 2.8f : .1f+i*2.9f;
            float top=s==-96 ? 14.6f : i==1 ? 6.4f : 8.15f;
            if(s==-96 && i==0)
            {
                const float start=2.8f;
                Slab(17,11.3f,start,9,6.6f,19,Steel);
                for(int fin=-14;fin<=14;fin++)
                    Slab(12.38f,11.29f,start+fin*.64f,.35f,6.57f,.105f,Steel);
                Slab(13,15.1f,start,5,1.1f,19,Steel);
                Slab(10.49f,14.61f,start,.09f,.11f,19,new(.58f,.78f,.98f));
                for(int slot=-6;slot<=6;slot++)
                    Slab(11.9f,16.3f,start+slot*1.35f,.48f,1.27f,1.17f,new(.36f,.15f,.045f));
            }
            float reach=1.6f+.42f*i;
            Slab(11.9f,top,z,2.95f,.38f,width+.23f,Steel);
            Slab(10.39f,top,z,.1f,.12f,width+.18f,Cyan);
            var axis=frame.Basis.Rotated(Vector3.Up,-side*Mathf.Pi*.5f);
            var lip=frame*new Vector3(side*10.36f,top+.19f,z);
            var ink=new Color(.13f+.1f*i,.71f,.96f);
            falls.Add(new(new(axis.ScaledLocal(new(width,top+1.6f,reach)),lip),ink));
            spray.Add(new(new(axis.ScaledLocal(new(width+1.8f,2.8f,1)),
                lip+axis.Z*(reach+.45f)-Vector3.Up*(top+.94f)),ink));
        }
        Slab(9.8f,-1.62f,3,6,.56f,s==-96 ? 13 : 9.7f,Steel);
        Slab(9.8f,-1.32f,3,5.6f,.06f,s==-96 ? 12.7f : 9.35f,new(.035f,.25f,.53f));
        Slab(6.76f,-1.52f,3,.11f,.08f,s==-96 ? 13 : 9.72f,Cyan);
        for(int end=-1;end<=1;end+=2)
            Slab(9.9f,-2.62f,3+end*(s==-96 ? 6.1f : 4.32f),5.9f,1.52f,.42f,Steel);
    }

    // The local X axis crosses the road. Use the same curve for track and cars.
    private static Transform3D Track(float t,int station)
    {
        if(station==Arrival)
        {
            // Arc length parameterisation keeps the carriage spacing constant.
            float a=.91f-t/392;
            var axis=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a));
            return new(new Basis(axis,Vector3.Up,axis.Cross(Vector3.Up)),
                new(392*(Mathf.Sin(.91f)-Mathf.Sin(a)),12.8f,392*(Mathf.Cos(a)-Mathf.Cos(.91f))));
        }
        var forward=new Vector3(1,0,-.58f+.003f*t).Normalized();
        return new(new Basis(forward,Vector3.Up,forward.Cross(Vector3.Up)),
            new(t,10,-.58f*t+.0015f*t*t));
    }

    private void Viaduct(int s)
    {
        var panel=Frame(s)*Track(0,s);
        Box(blocks,panel,new(0,-1.47f,2.1f),new(12.6f,1.66f,.42f),Steel);
        Box(blocks,panel,new(0,-2.31f,2.1f),new(12.6f,.078f,.46f),Cyan);
        for(int i=-1;i<=1;i+=2)
            Box(blocks,panel,new(6.08f*i,-1.47f,2.32f),new(.12f,1.53f,.08f),Amber);
        AddChild(new Label3D {
            Layers=CityWeather.Skyline, Text=$"N É O P O L I S     /     {Array.IndexOf(Crossings,s)+1:00}",
            Font=RideStyle.Digits,FontSize=100,PixelSize=.013f,OutlineSize=0,
            Modulate=new(.73f,1.5f,1.9f),DoubleSided=false,VisibilityRangeEnd=215,
            Transform=panel.TranslatedLocal(new Vector3(0,-1.47f,2.36f))
        });
        for(int j=-30;j<=30;j++)
        {
            var f=Frame(s)*Track(j*4,s);
            Box(blocks,f,Vector3.Zero,new(5.8f,1.35f,5),Steel);
            for(int sign=-1;sign<=1;sign+=2)
            {
                Box(blocks,f,new(0,.22f,sign*2.51f),new(5.8f,.047f,.08f),new(.16f,.32f,.48f));
                Box(blocks,f,new(0,-.71f,sign*1.7f),new(5.8f,.082f,.12f),new(.78f,.13f,.032f));
            }
            if(j%7==0 && Clear(f.Origin,10))
            {
                Box(blocks,f,new(0,-30,0),new(2.4f,59,3.5f),Steel);
                Box(blocks,f,new(0,-1.23f,0),new(6,.94f,4.7f),Steel);
                for(int flank=-1;flank<=1;flank+=2)
                {
                    Box(blocks,f.RotatedLocal(Vector3.Back,flank*.46f),new(0,-3.22f,0),new(.56f,4.9f,3.9f),Steel);
                    Box(blocks,f,new(flank*.99f,-10,1.78f),new(.075f,14,.06f),new(.04f,.27f,.58f));
                }
            }
        }
    }

    // Waterside hall. A fan of curved ribs folds down to a colonnade.
    private void Pavilion(int s,int side)
    {
        var frame=Frame(s);
        if(!Clear(frame*new Vector3(side*14,0,0),12)) return;
        Vector3 Point(float x,float y,float z)=>frame*new Vector3(side*x,y,z);
        void Beam(Vector3 a,Vector3 b,float w,float h,Color c)
        {
            var axis=b-a;
            var basis=Basis.LookingAt(axis.Normalized(),Vector3.Up);
            blocks.Add(new(new(basis.ScaledLocal(new(w,h,axis.Length()+.035f)),(a+b)*.5f),c));
        }
        var ceramic=new Color(.18f,.31f,.42f);
        for(int i=0;i<19;i++)
        {
            float t=i/18f;
            float z=-12.6f+25.2f*t;
            float height=4.5f+6.9f*Mathf.Pow(Mathf.Sin(Mathf.Pi*t),2);
            float reach=9.4f+1.6f*Mathf.Cos(Mathf.Tau*t);
            Vector3 Arch(float a)=>Point(reach+9*a,height-5.8f*a*a,z+1.15f*a);
            for(int j=0;j<6;j++)
            {
                var a=Arch(j/6f);
                var b=Arch((j+1)/6f);
                Beam(a,b,.24f,.37f,ceramic);
                if(i%3==0) Beam(a-Vector3.Up*.204f,b-Vector3.Up*.204f,.085f,.06f,Amber);
            }
            if(i<18)
            {
                float next=t+1/18f;
                var tip=Point(9.4f+1.6f*Mathf.Cos(Mathf.Tau*next),
                    4.5f+6.9f*Mathf.Pow(Mathf.Sin(Mathf.Pi*next),2),z+1.4f);
                Beam(Arch(0),tip,.39f,.39f,Steel);
                Beam(Arch(0)+Vector3.Up*.21f,tip+Vector3.Up*.21f,.19f,.065f,Cyan);
            }
            Box(blocks,frame,new(side*(reach+1),height*.5f-1.08f,z),new(.22f,height+1.84f,.28f),ceramic);
            Box(blocks,frame,new(side*(reach+1.24f),height*.5f-.8f,z),new(.11f,height+1.6f,1.35f),new(.34f,.13f,.06f));
            if(i%3==0)
            {
                Box(blocks,frame,new(side*11,-13,z),new(1.05f,23,1.25f),Steel);
                Box(blocks,frame,new(side*10.4f,-9,z),new(.08f,13,.13f),Cyan);
            }
        }
        for(int j=0;j<3;j++)
        {
            float altitude=j*1.14f-2.85f;
            Box(blocks,frame,new(14*side,altitude,0),new(13-j,.65f,27-j),Steel);
            Box(blocks,frame,new((7.46f+j*.5f)*side,altitude,0),new(.08f,.067f,27-j),j==2 ? Amber : Cyan);
        }
        for(int j=-2;j<=2;j++)
        {
            float z=j*4.9f;
            float size=.78f+.16f*Mathf.Cos(j*2.7f+s);
            Box(blocks,frame,new(9f*side,.62f,z),new(.23f,2.4f,.23f),Steel);
            Box(blocks,frame,new(9f*side,-.17f,z),new(1.7f,.45f,3.8f),Steel);
            for(int fork=-1;fork<=1;fork+=2)
                Beam(Point(9,.64f,z),Point(9,1.81f*size,z+fork*.86f),.11f,.11f,Steel);
            crowns.Add(new(new(frame.Basis.Rotated(Vector3.Up,j).ScaledLocal(Vector3.One*size),Point(9,-.18f,z)),
                j%2==0 ? new(.41f,.054f,.117f) : new(.69f,.10f,.128f)));
        }
    }

    // A low colonnade leaves the railway and the view across the canal open.
    private void QuayArcade()
    {
        for(int s=-132;s<=-48;s+=6)
        {
            var frame=Frame(s);
            if(!Clear(frame*new Vector3(9,0,0),7)) continue;
            Box(blocks,frame,new(9,-5,0),new(6,10,6.35f),Steel);
            Box(blocks,frame,new(6.1f,.04f,0),new(.12f,.09f,6.3f),Amber);
            Box(blocks,frame,new(10.5f,3,0),new(.62f,6,.86f),new(.25f,.31f,.35f));
            Box(blocks,frame,new(10.14f,3,0),new(.08f,5.75f,.21f),Amber);
            Box(blocks,frame,new(10.7f,6,0),new(3.2f,.4f,6.35f),Steel);
            Box(blocks,frame,new(9.1f,5.75f,0),new(.12f,.075f,6.3f),Cyan);
            if(s%12!=0) continue;
            Box(blocks,frame,new(7.7f,.27f,0),new(2,.54f,4.8f),Steel);
            PlantStrip(frame,7.8f,.55f,s);
            Box(blocks,frame,new(7.7f,1.5f,0),new(.22f,2.5f,.22f),Steel);
            var b=frame.Basis.Rotated(Vector3.Up,s*.43f).ScaledLocal(Vector3.One*1.25f);
            crowns.Add(new(new(b,frame*new Vector3(7.7f,2.5f,0)),new(.79f,.058f,.037f)));
        }
    }

    private void PlantStrip(Transform3D frame,float x,float y,int s)
    {
        for(int i=0;i<17;i++)
        {
            var plant=frame.TranslatedLocal(new Vector3(x,y,i*.72f-5.8f));
            float size=1.04f+.28f*Mathf.Cos(i*2.713f+s);
            plants.Add(new(new(plant.Basis.Rotated(Vector3.Up,i*1.44f).ScaledLocal(Vector3.One*size),plant.Origin),
                new(.055f,.19f,.069f)));
        }
    }
    private void CanalBanks()
    {
        var start=Frame(-190).Origin;
        var end=Frame(910).Origin;
        var run=(end-start).Slide(Vector3.Up);
        var centre=(start+end)*.5f;
        centre.Y=Waterline;
        water.Shader=GD.Load<Shader>("res://neopolis/canal.gdshader");
        AddChild(new MeshInstance3D
        {
            Name="CanalWater",Mesh=new PlaneMesh{Size=new Vector2(380,run.Length()+190)},
            Transform=new Transform3D(Basis.LookingAt(run.Normalized(),Vector3.Up),centre),
            MaterialOverride=water,CastShadow=GeometryInstance3D.ShadowCastingSetting.Off
        });
        var seed=new Random(478);
        for(int s=-154;s<910;s+=4)
        {
            if(s is >-28 and <36 or >155 and <250 or >811 and <911) continue;
            var frame=Frame(s);
            int side=s<0 || s%128<64 ? 1 : -1;
            var wall=frame.TranslatedLocal(new Vector3(side*4.29f,0,0));
            if(!Clear(wall.Origin,3.98f)) continue;
            Box(blocks,wall,new(0,-.32f,0),new(.71f,1.3f,4.04f),Steel);
            Box(blocks,wall,new(0,.35f,0),new(.76f,.07f,4.04f),new(.072f,.096f,.14f));
            Box(blocks,wall,new(-side*.355f,.13f,0),new(.06f,.038f,3.91f),new(.12f,.29f,.42f));
            if((s+154)/4%5 is 1 or 2) continue;
            for(int j=0;j<6;j++)
            {
                float scale=.49f+.51f*seed.NextSingle();
                var plant=wall.TranslatedLocal(new Vector3(0,.33f,j*.67f-1.64f));
                plants.Add(new(new(frame.Basis.Rotated(Vector3.Up,j*1.77f).ScaledLocal(Vector3.One*scale),
                    plant.Origin),j==3 ? new(.26f,.046f,.024f) : new(.036f,.133f,.067f)));
            }
        }
        PlantStrip(Frame(-118),-9.91f,4.65f,-118);
        var garden=Frame(-118);
        for(int i=-4;i<=4;i++)
        {
            var accent=garden.TranslatedLocal(new Vector3(-9.43f,4.17f,i*1.41f));
            Box(blocks,accent,Vector3.Zero,new(.21f,1.08f,.96f),Steel);
            Box(blocks,accent,new(.11f,-.21f,0),new(.069f,.041f,.79f),new(1,.54f,.195f));
            var bush=accent.RotatedLocal(Vector3.Right,i*.8f)
                .RotatedLocal(Vector3.Back,-1.7f);
            plants.Add(new(new(bush.Basis.ScaledLocal(new(.84f,.99f,1.6f)),accent.Origin),new(.045f,.142f,.076f)));
        }
        foreach(int s in Crossings)
        for(int k=-3;k<=3;k++)
        {
            var deck=Frame(s)*Track(k*13,s);
            Box(blocks,deck,new(0,-.7f,0),new(2.5f,.069f,1.52f),new(.38f,.76f,1));
            Box(lanterns,deck,new(0,-5.51f,0),new(7.5f,9.6f,7.5f),new(.15f,.36f,.64f));
        }
        var cones=Batch(new BoxMesh{Size=Vector3.One},
            new ShaderMaterial{Shader=GD.Load<Shader>("res://shaft.gdshader")},lanterns);
        cones.Name="CanalLights";
        pools.AddChild(cones);
        // Low backlit banks below the deck, and smaller plumes in front of
        // each spillway. Cards face the viewer in both reflection and main pass.
        for(int s=-156;s<930;s+=28)
        {
            var frame=Frame(s);
            for(int sign=-1;sign<=1;sign+=2)
            {
                var p=frame*new Vector3(sign*(22+seed.NextSingle()*21),-5-seed.NextSingle()*4,0);
                vapour.Add(new(new(Basis.FromScale(new Vector3(65,23,1)),p),new(.26f,.53f,.91f)));
            }
        }
        foreach(var waterfall in spray)
        {
            var p=waterfall.Pose.Origin+Vector3.Up*1.12f;
            vapour.Add(new(new(Basis.FromScale(new Vector3(13,6,1)),p),new(.27f,.76f,.98f)));
        }
        mist.Shader=GD.Load<Shader>("res://neopolis/vapour.gdshader");
        var bank=Batch(new QuadMesh(),mist,vapour);
        bank.Name="CanalMist";
        bank.ExtraCullMargin=36;
        AddChild(bank);
        foreach(int s in new[]{-96,64,256,416,544,704,736})
        {
            int side=s<0 || s%160<90 ? -1 : 1;
            if(!Clear(Frame(s)*new Vector3(side*19,0,0),17)) continue;
            var pose=Frame(s).TranslatedLocal(new Vector3(side*8.6f,1.37f,2));
            pools.AddChild(new FogVolume { Transform=pose,Size=new(7,8,17),
                Material=new FogMaterial { Density=.086f,Albedo=new(.38f,.62f,.85f),
                    Emission=new(.021f,.076f,.16f),EdgeFade=2.2f } });
        }
    }

    private void SkyTraffic(BoxMesh box)
    {
        // Small two-way air corridor above the cycling deck.
        List<Piece> hull=[];
        var unit=Transform3D.Identity;
        Box(hull,unit,Vector3.Zero,new(1.84f,.72f,4.35f),Steel);
        Box(hull,unit,new(0,.48f,.05f),new(1.42f,.34f,2.77f),new(.042f,.17f,.27f));
        for(int sign=-1;sign<=1;sign+=2)
        {
            Box(hull,unit,new(sign*.93f,0,0),new(.085f,.1f,3.8f),Cyan);
            Box(hull,unit,new(sign*.58f,0,-2.19f),new(.62f,.22f,.13f),new(1,.93f,.81f));
            Box(hull,unit,new(sign*.63f,0,2.22f),new(.51f,.21f,.14f),Ruby);
            Box(hull,unit,new(sign*.63f,0,3.2f),new(.072f,.053f,1.94f),Ruby);
        }
        for(int i=0;i<shuttles.Length;i++)
        {
            var shuttle=Batch(box,transit,hull);
            shuttle.Name=$"Shuttle{i}";
            shuttle.VisibilityRangeEnd=385;
            shuttles[i]=shuttle;
            AddChild(shuttle);
        }
    }

    public override void _Ready()
    {
        Name="Neopolis";
        foreach(var road in RoadBook.Roads)
            for(int i=0;i<=road.Steps;i+=3)
            {
                var p=road[i].Centre;
                if(p.Z>600 && Math.Abs(p.X)<1600) lanes.Add(new(p.X,p.Z));
            }
        transit.Shader=GD.Load<Shader>("res://neopolis/transit.gdshader");
        transit.SetShaderParameter("baked_light",GD.Load<Texture2D>("res://neopolis/arcade.png"));
        foreach(int s in Crossings)
            for(int j=-30;j<=30;j++)
            {
                var p=(Frame(s)*Track(j*4,s)).Origin;
                rails.Add(new(p.X,p.Z));
            }
        Towers();
        NorthernSkyline();
        var box=new BoxMesh { Size=Vector3.One };
        SkyTraffic(box);
        for(int s=-192;s<920;s+=32)
        {
            if(s is >-35 and <42) continue;
            if(s%96!=0 || s==-96) Terrace(s,s<0 || s%160<90 ? -1 : 1);
        }
        AddChild(pools);
        // A planted mezzanine on the near side of the spillway.
        var garden=Frame(-118);
        Box(blocks,garden,new(-12.2f,4.1f,0),new(6,.94f,13),Steel);
        for(int j=-1;j<=1;j++)
        {
            var root=garden.TranslatedLocal(new Vector3(-10.59f,4.57f,j*4.1f));
            Box(blocks,root,new(0,.15f,0),new(1.34f,.3f,3.98f),Steel);
            Box(blocks,root,new(1.84f,.07f,0),new(.1f,.055f,2.4f),Amber);
            var b=root.Basis.Rotated(Vector3.Up,2.31f*j).ScaledLocal(Vector3.One*(1.16f+.28f*Mathf.Cos(j*2f)));
            crowns.Add(new(new(b,root.Origin),j==1 ? new(.032f,.13f,.092f) : new(.65f,.077f,.044f)));
        }
        QuayArcade();
        Pavilion(-177,1);
        Pavilion(260,-1);
        Pavilion(660,1);
        foreach(int s in Crossings) Viaduct(s);
        LocalBatches(new QuadMesh { SubdivideWidth=22,SubdivideDepth=15 },"cascade",falls,"Waterfalls",245);
        LocalBatches(new QuadMesh(),"foam",spray,"BasinMist",245);
        LocalBatches(CanalGarden.Grow(false),"canopy",crowns,"Garden",155);
        CanalBanks();
        Harbour();
        Pier();
        Lagoon();
        Observatory();
        AnimateDistricts();
        LocalBatches(CanalGarden.Grow(true),"canopy",plants,"Fern",95);
        AddChild(Batch(box,transit,blocks));
        blocks.Clear();
        var unit=Transform3D.Identity;
        Box(cars,unit,new(0,3.77f,0),new(9.43f,.18f,2.9f),Steel);
        Box(cars,unit,new(0,3.93f,0),new(5.2f,.25f,2.15f),Steel);
        Box(cars,unit,new(0,2.23f,0),new(9.43f,2.95f,3.5f),new(.065f,.022f,.032f));
        for(int sign=-1;sign<=1;sign+=2)
        {
            Box(cars,unit,new(0,1.31f,1.76f*sign),new(9.37f,.081f,.06f),Ruby);
            Box(cars,unit,new(0,3.48f,1.76f*sign),new(9.37f,.064f,.06f),Ruby);
            for(int i=-3;i<=3;i++)
                Box(cars,unit,new(i*1.30f,2.49f,1.76f*sign),new(1.03f,.91f,.1f),i%3==0 ? new(.88f,.075f,.023f) : new(.67f,.037f,.014f));
        }
        express.Transform=Frame(Arrival);
        AddChild(express);
        var car=Batch(box,transit,cars);
        express.AddChild(car);
        for(int j=1;j<6;j++) express.AddChild(car.Duplicate());
        List<Piece> cab=[];
        Box(cab,unit,new(5.58f,1.8f,0),new(2.08f,1.96f,3.29f),Steel);
        Box(cab,unit,new(5.25f,3.47f,0),new(1.14f,.22f,3.18f),Ruby);
        for(int side=-1;side<=1;side+=2)
            Box(cab,unit,new(5.53f,1.31f,side*1.66f),new(2.1f,.08f,.06f),Ruby);
        var nose=unit.TranslatedLocal(new(6.17f,2.95f,0)).RotatedLocal(Vector3.Back,-.68f);
        Box(cab,nose,Vector3.Zero,new(1.7f,.28f,3.27f),new(.033f,.11f,.19f));
        Box(cab,nose,new(0,.15f,0),new(1.52f,.055f,2.95f),new(.026f,.049f,.077f));
        Box(cab,nose,new(.79f,.13f,0),new(.09f,.08f,3.21f),Ruby);
        for(int i=-1;i<=1;i+=2)
            Box(cab,unit,new(6.64f,1.52f,i*1.13f),new(.12f,.18f,.76f),new(1,.87f,.56f));
        car.AddChild(Batch(box,transit,cab));
        lines.Add(express);
        for(int i=1;i<Crossings.Length;i++)
        {
            var next=(Node3D)express.Duplicate();
            next.Name=$"Metro{i+1}";
            next.Transform=Frame(Crossings[i]);
            AddChild(next);
            lines.Add(next);
        }
        UpdateTrain();
        Fly();
    }

    private void Fly()
    {
        for(int i=0;i<shuttles.Length;i++)
        {
            int sign=i%2==0 ? 1 : -1;
            double at=(clock*(i%2==0 ? 26 : 31)+i*115+415)%1380;
            var frame=Frame(sign==1 ? at-255 : 1125-at);
            var position=frame.TranslatedLocal(new Vector3(sign*6.6f,22+3*(i%2),0));
            shuttles[i].Transform=sign==1 ? position : position.RotatedLocal(Vector3.Up,Mathf.Pi);
        }
    }

    private void UpdateTrain()
    {
        for(int i=0;i<lines.Count;i++)
        {
            float head=(float)((clock*(12+i)+(i==0 ? 124 : 124+i*79))%300)-120;
            for(int j=0;j<6;j++)
            {
                var car=lines[i].GetChild<Node3D>(j);
                float x=(head-j*9.55f)/(i%2==0 ? 1 : -1);
                car.Visible=Math.Abs(x)<115;
                var pose=Track(x,Crossings[i]);
                car.Transform=i%2==0 ? pose : pose.RotatedLocal(Vector3.Up,Mathf.Pi);
            }
        }
    }

    internal void Animate(double delta)
    {
        if(!IsVisibleInTree()) return;
        clock+=delta;
        Sail();
        AnimateDistricts();
        Fly();
        UpdateTrain();
    }
}
