using CyclingSimulator.Core;
using Godot;

// Only upload the baked strips once. Frustum culling works per tile, even on a long climb.
internal partial class AtlasView : Node3D
{
    private readonly ShaderMaterial[] surfaces=new ShaderMaterial[RoadBook.Roads.Count];
    private readonly Dictionary<int,ShaderMaterial> nodes=[];
    private readonly NightStructures monuments = new();
    private readonly Dictionary<int,ShaderMaterial> peaks=[];
    private ShaderMaterial? activePeak;
    private float pulse;
    internal void Summit(int link)
    {
        if(!peaks.TryGetValue(link,out var material)) return;
        activePeak?.SetShaderParameter("burst",-1f);
        activePeak=material;
        pulse=0;
    }
    internal void Pulse(double seconds)
    {
        if(activePeak==null) return;
        pulse+=(float)seconds;
        activePeak.SetShaderParameter("burst",pulse<3 ? pulse : -1f);
        if(pulse>=3) activePeak=null;
    }
    private int litRoad=-1;
    private ShaderMaterial? litDeck;
    private readonly List<MeshInstance3D> tiles=[],portals=[];
    private readonly Roadside roadside=new();
    private readonly Landscapes regions=new();
    private readonly Neopolis city=new();
    internal Landscapes Scenery=>regions;
    internal readonly CityWeather Weather=new();
    private SceneryRange? activeRange;
    internal void Detail(SceneryRange range,bool advanced)
    {
        roadside.Configure(range.Tier,advanced);
        city.Visible=range.Structures;
        city.Detail(advanced);
        Weather.Configure(advanced,range.Tier);
        if(litRoad>=0) regions.Follow(lastCentre,range.Tier,litRoad);
        if(activeRange==range) return;
        activeRange=range;
        foreach(var tile in tiles) tile.VisibilityRangeEnd=range.Road;
        foreach(var gate in portals) gate.VisibilityRangeEnd=range.Portal;
        monuments.Detail(range);
        monuments.Visible=range.Structures;
        foreach(var material in surfaces)
        {
            material.SetShaderParameter("structures",range.Structures);
            material.SetShaderParameter("circuitry",range.Tier>0);
        }
    }
    private readonly Glacier glacier=new(){Name="Cristal"};
    internal Vector3 DistrictLight(Camera3D camera)=>Neopolis.Grade(city.ToLocal(camera.GlobalPosition).X);
    internal void AnimateCity(double delta,Vector3 centre)
    {
        // Leave the skyline in the distance, skip transit and ferries far outside the city.
        monuments.AnimateTransit(delta,centre);
        if(centre.DistanceSquaredTo(city.GlobalPosition)<2400f*2400f) city.Animate(delta);
    }
    internal void Climate(float day,float storm)
    {
        if(litRoad<0) return;
        var climate=new Vector2(day,storm);
        surfaces[litRoad].SetShaderParameter("climate",climate);
        litDeck?.SetShaderParameter("climate",climate);
        glacier.Climate(day);
        regions.Climate(climate);
        if(regions.Salt || litRoad is 0 or 3 or 4 or 7 or >=UrbanRoads.Access) city.Climate(climate);
    }
    internal void Wheels(Color colour)
    {
        var glow=colour.SrgbToLinear();
        foreach(var material in surfaces) material.SetShaderParameter("wheel_glow",new Vector3(glow.R,glow.G,glow.B));
    }

    private Vector3 lastCentre;
    internal void Illuminate(Navigation path,Vector3 centre,Vector3 heading,float watts)
    {
        lastCentre=centre;
        regions.Follow(centre,activeRange?.Tier ?? 1,path.Link);
        roadside.Follow(path);
        glacier.Follow(path,activeRange?.Tier ?? 1);
        double s=path.Offset;
        float cover=0;
        if(path.Link==0)
        {
            double at=s<500 ? 168 : 828;
            cover=Mathf.SmoothStep(0,1,(float)Math.Min(s-at+3,at+68-s)/3);
        }
        if(path.Link is 0 or 3)
        {
            double at=path.Link==3 ? s-path.Way().Road.Length : s;
            double gap=at<0 ? Math.Abs(at-Neopolis.Arrival) :
                Math.Min(Math.Abs(at-104),Math.Min(Math.Abs(at-471),Math.Abs(at-715)));
            cover=Math.Max(cover,.86f*(1-Mathf.SmoothStep(0,1,(float)(gap-1.6)/2)));
        }
        if(path.Link==UrbanRoads.East)
            cover=Mathf.SmoothStep(0,1,(float)(76-Math.Abs(s-436))/5);
        if(path.Link is 11 or 26 or UrbanRoads.East or UrbanRoads.West)
        {
            double at=s-path.Way().Road.Base;
            double gap=Math.Min(Math.Abs(at-202),Math.Abs(at-862-2250*Math.Max(0,Math.Round((at-862)/2250))));
            cover=Math.Max(cover,Mathf.SmoothStep(0,1,(float)(34-gap)/4));
        }
        Weather.Shelter(cover);
        int link=path.Link;
        var way=path.Way();
        int node=path.Remaining()<40 ? way.End : way.Road.Length-path.Remaining()<40 ? way.Reverse.End : -1;
        var deck=node is >=4 and <=7 ? peaks.GetValueOrDefault(link) : nodes.GetValueOrDefault(node);
        if(litDeck!=deck)
        {
            litDeck?.SetShaderParameter("bike",new Vector3(0,-5000,0));
            litDeck=deck;
        }
        litDeck?.SetShaderParameter("bike",centre);
        litDeck?.SetShaderParameter("forward_dir",heading);
        if(litRoad!=link)
        {
            if(litRoad>=0) surfaces[litRoad].SetShaderParameter("bike",new Vector3(0,-5000,0));
            litRoad=link;
            regions.Palette(NightRegion.For(link).Tint);
        }
        var m=surfaces[link];
        m.SetShaderParameter("bike",centre);
        m.SetShaderParameter("forward_dir",heading);
        m.SetShaderParameter("energy",watts);
    }
    private SectionTiming? pacing;
    private float fromMark,toMark;
    private ShaderMaterial? paceRoad;
    internal void Pace(SectionTiming? timing)
    {
        if(pacing==timing) return;
        if(timing is {Phase:TimingPhase.Running, ReferenceMetres:double cursor})
        {
            var road=surfaces[timing.Section.Link];
            toMark=(float)(timing.Section.Start+cursor);
            fromMark=paceRoad==road && pacing?.ReferenceMetres is double old
                ? (float)(timing.Section.Start+old) : (float)timing.Section.Start;
            paceRoad=road;
        }
        else if(paceRoad!=null)
        {
            paceRoad.SetShaderParameter("pace",-100f);
            paceRoad=null;
        }
        pacing=timing;
    }
    internal void MovePace(double phase)=>paceRoad?.SetShaderParameter("pace",Mathf.Lerp(fromMark,toMark,(float)phase));
    private Way? marked;
    private Way? current;
    private static Vector3 V(System.Numerics.Vector3 p) => new(p.X,p.Y,p.Z);
    public override void _Ready()
    {
        var shader=GD.Load<Shader>("res://atlas.gdshader");
        var portal=GD.Load<ArrayMesh>("res://portal.obj");
        var relief=GD.Load<Texture2D>("res://road_relief.png");
        var traces=GD.Load<Texture2D>("res://road_traces.png");
        AddChild(monuments);
        AddChild(roadside);
        AddChild(city);
        AddChild(regions);
        regions.Sea(city.Water);
        AddChild(Weather);
        AddChild(glacier);
        for(int i=0;i<surfaces.Length;i++)
        {
            var road=RoadBook.Roads[i];
            var surface=surfaces[i]=new ShaderMaterial {Shader=shader};
            surface.SetShaderParameter("district",i==3 ? -1f : i==0 ? 1f : 0f);
            surface.SetShaderParameter("accent",NightRegion.For(i).Tint);
            surface.SetShaderParameter("halo",NightRegion.For(i).Halo);
            surface.SetShaderParameter("road_relief",relief);
            surface.SetShaderParameter("road_traces",traces);
            surface.SetShaderParameter("gate_origin",GateStart(road));
            surface.SetShaderParameter("road_length",road.Length);
            surface.SetShaderParameter("climb",road.IsClimb);
            if(TimedSection.For(i) is {} segment)
            {
                surface.SetShaderParameter("timing",new Vector2((float)segment.Start,(float)segment.Finish));
                if(!road.IsClimb)
                {
                    Sign(road.At(segment.Start),$"CHRONO    /    {segment.Length:0} M",gate:true);
                    Sign(road.At(segment.Finish),"ARRIVÉE",gate:true);
                }
            }
            surface.SetShaderParameter("rooftop",i==UrbanRoads.Skyline);
            surface.SetShaderParameter("entry_tunnel",NightRegion.For(i).Id is not (1 or 2 or 6) && road.Length-road.Base>600);
            monuments.Build(i,road);
            int trim=(int)Math.Ceiling(16/road.Spacing);
            int plazaTrim=(int)Math.Ceiling(34/road.Spacing);
            int end=road.IsClimb ? road.Steps : road.Steps-(i>=UrbanRoads.Access ? plazaTrim : trim);
            for(int a=i>=UrbanRoads.East ? plazaTrim : trim;a<end;a+=150)
                Tile(i,road,a,Math.Min(a+150,end),surface);
            for(double s=GateStart(road);s<road.Length-28;s+=250)
            {
                var station=road.At(s);
                var gate=new MeshInstance3D {Mesh=portal,Position=V(station.Centre),VisibilityRangeEnd=730,
                    CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
                gate.Basis=Basis.LookingAt(Vector3.Up.Cross(V(station.Right)),Vector3.Up);
                portals.Add(gate);
                AddChild(gate);
            }
            if(i==UrbanRoads.Skyline)
            {
                Sign(road.At(687),"+50 M",true);
                Sign(road.At(1223),"+100 M",true);
                Sign(road.At(1880),"CANOPÉE    /    +150 M",true);
                Sign(road.At(2640),"DESCENTE    /    NÉOPOLIS",true);
            }
            if(i==UrbanRoads.Access) Platform(road.At(road.Length),37,0,UrbanRoads.Plaza);
            if(i>=UrbanRoads.Access) Sign(road.At(48),road.Name.ToUpperInvariant(),true);
            if(i<4) Platform(road.At(0),19,0,i);
            if(i is >=12 and <24 && i%3==2) Platform(road.At(0),19,0,8+(i-12)/3);
            if(road.IsClimb)
            {
                Sign(road.At(road.Base),"DÉPART    /    "+road.Name.ToUpperInvariant(),true);
                Platform(road.At(road.Length),5,road.GradeAt(road.Length),summit:i);
                for(int km=1;km*1000<road.Length-road.Base-40;km++)
                    Sign(road.At(road.Base+km*1000),$"{km} KM");
                Sign(road.At(road.Length-2),$"{road.Name.ToUpperInvariant()}   /   {road.Datum+road.At(road.Length).Centre.Y:F0} M",true);
            }
        }
        Weather.Setup([..surfaces,..nodes.Values,..peaks.Values],city,regions);
    }

    private void Sign(Station p,string text,bool summit=false,bool gate=false)
    {
        // A billboard turns through the rear camera at close range. Align the
        // lettering with the road and put long signs above the line of sight.
        var label=new Label3D { Text=text, Font=RideStyle.Digits,FontSize=64,OutlineSize=12,
            PixelSize=gate ? .009f : summit ? .011f : .008f, Modulate=RideStyle.Lime,OutlineModulate=RideStyle.Ink,
            Basis=Basis.LookingAt(Vector3.Up.Cross(V(p.Right)),Vector3.Up),DoubleSided=false,
            VisibilityRangeBegin=6,VisibilityRangeEnd=95,
            Position=V(p.Centre)+Vector3.Up*(gate ? 4.65f : summit ? 3.5f : 1.6f)+V(p.Right)*(summit || gate ? 0 : 4.35f) };
        AddChild(label);
    }

    private void Platform(Station p,float radius,double grade,int? node=null,int? summit=null)
    {
        var material=new ShaderMaterial {Shader=GD.Load<Shader>("res://junction.gdshader")};
        if(node is int id) nodes.Add(id,material);
        if(summit is int link)
        {
            peaks.Add(link,material);
            material.SetShaderParameter("mountain",true);
            material.SetShaderParameter("hue",NightRegion.For(link).Tint);
        }
        var pad=new CylinderMesh {TopRadius=radius,BottomRadius=radius-.6f,Height=.72f,RadialSegments=48};
        var basis=Basis.LookingAt(Vector3.Up.Cross(V(p.Right))+Vector3.Up*(float)(grade/100));
        AddChild(new MeshInstance3D { Mesh=pad,MaterialOverride=material,Basis=basis,Position=V(p.Centre)-basis.Y*.365f });
        var ring=new TorusMesh {InnerRadius=radius-.28f,OuterRadius=radius-.10f,RingSegments=8,Rings=64};
        var light=new StandardMaterial3D { AlbedoColor=RideStyle.Lime,EmissionEnabled=true,Emission=new("#90d9cf") };
        AddChild(new MeshInstance3D {Mesh=ring,MaterialOverride=light,Basis=basis,Position=V(p.Centre)-basis.Y*.065f});
    }

    private void Tile(int link,Road road,int a,int b,Material surface)
    {
        int n=(b-a+1)*2;
        var vertices=new Vector3[n];
        var normals=new Vector3[n];
        var uv=new Vector2[n];
        var aux=new Vector2[n];
        var finishes=new Color[n];
        var index=new int[6*(b-a)];
        for(int j=a;j<=b;j++)
        {
            var p=road[j];
            double s=j*road.Spacing;
            int k=(j-a)*2;
            float grade=(float)road.GradeAt(s);
            // The shader interpolates weights, never a categorical surface index.
            finishes[k]=finishes[k+1]=RoadDynamics.Surface(link,s) switch {
                RoadSurface.Rough=>new Color(0,1,0,0),
                RoadSurface.Cobbles=>new Color(0,0,1,0),
                RoadSurface.Gravel=>new Color(0,0,0,1),
                _=>new Color(1,0,0,0)
            };
            var right=V(p.Right);
            var normal=(Vector3.Up-Vector3.Up.Cross(right)*(grade/100)).Normalized();
            for(int v=0;v<=1;v++)
            {
                float offset=v==0 ? -3.84f : 3.84f;
                vertices[k+v]=V(p.Centre)+right*offset;
                normals[k+v]=normal;
                uv[k+v]=new(offset,(float)(s-12*Math.Floor(a*road.Spacing/12)));
                aux[k+v]=new(grade,(float)s);
            }
            if(j==b) continue;
            int h=(j-a)*6;
            index[h]=k; index[h+1]=k+2; index[h+2]=k+1;
            index[h+3]=k+1; index[h+4]=k+2; index[h+5]=k+3;
        }
        using var arrays=new Godot.Collections.Array();
        arrays.Resize((int)Mesh.ArrayType.Max);
        arrays[(int)Mesh.ArrayType.Vertex]=vertices;
        arrays[(int)Mesh.ArrayType.Normal]=normals;
        arrays[(int)Mesh.ArrayType.Color]=finishes;
        arrays[(int)Mesh.ArrayType.TexUV]=uv;
        arrays[(int)Mesh.ArrayType.TexUV2]=aux;
        arrays[(int)Mesh.ArrayType.Index]=index;
        var mesh=new ArrayMesh();
        mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,arrays);
        var tile=new MeshInstance3D {Mesh=mesh,MaterialOverride=surface,VisibilityRangeEnd=1450,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        tiles.Add(tile);
        AddChild(tile);
    }
    private static double GateStart(Road road) => road.IsClimb ? road.Base+35 : 60;
    internal double GateDistance(Navigation path)
    {
        var road=path.Way().Road;
        double start=GateStart(road);
        double location=start+250*Math.Round((path.Offset-start)/250);
        double nearest=location>=start && location<road.Length-28 ? location-path.Offset : 100;
        if(!monuments.Visible || path.Link==UrbanRoads.Skyline) return path.Sign*nearest;
        double s=path.Offset-road.Base;
        double distance=s-78;
        int n=(int)Math.Floor((distance+150)/750);
        if(n>=0 && road.Base+78+n*750<road.Length-150)
        {
            double at=distance-n*750;
            int count=NightStructures.GalleryCount(path.Link);
            if(n%3==0 && count>1)
            {
                double spacing=NightStructures.GalleryLength/(count-1);
                at-=Math.Clamp(Math.Round(at/spacing),0,count-1)*spacing;
            }
            if(n%3==1) at-=Math.Clamp(at,0,65);
            if(n%3!=2 && Math.Abs(at)<Math.Abs(nearest)) nearest=-at;
        }
        bool firstTunnel=NightRegion.For(path.Link).Id is not (1 or 2 or 6);
        if(firstTunnel && road.Length-road.Base>600 && s is >162 and <239)
            nearest=Math.Clamp(s,168,233)-s;
        if(road.IsClimb)
        {
            if(Math.Abs(s)<Math.Abs(nearest)) nearest=-s;
            double end=road.Length-2-path.Offset;
            if(Math.Abs(end)<Math.Abs(nearest)) nearest=end;
        }
        return path.Sign*nearest;
    }
    public void Zone(Color? colour)
    {
        foreach(var material in surfaces) material.SetShaderParameter("zone",colour ?? Colors.Transparent);
    }
    public void Guide(Navigation path)
    {
        var way=path.Way();
        Way? next=path.Remaining()<=250 && !path.Summit() ? path.Next() : null;
        if(next==null && marked==way && way.Road.Length-path.Remaining()<24) return;
        if(current==way && marked==next) return;
        if(current is {} previous && nodes.TryGetValue(previous.End,out var pad)) pad.SetShaderParameter("towards",Vector2.Zero);
        if(marked is {} old) surfaces[old.Link].SetShaderParameter("exit_sign",0f);
        if(next is {} exit)
        {
            var target=exit.Road.At(exit.Entry+exit.Sign*18).Centre-exit.Road.At(exit.Entry).Centre;
            nodes[way.End].SetShaderParameter("towards",new Vector2(target.X,target.Z).Normalized());
            surfaces[exit.Link].SetShaderParameter("exit_sign",(float)exit.Sign);
            surfaces[exit.Link].SetShaderParameter("direction",(float)exit.Sign);
        }
        surfaces[way.Link].SetShaderParameter("direction",(float)way.Sign);
        marked=next;
        current=way;
    }

    public static Transform3D Pose(Navigation path)
    {
        var road=path.Way().Road;
        var p=road.At(path.Offset);
        var right=V(p.Right)*path.Sign;
        var heading=Vector3.Up.Cross(right)+Vector3.Up*(float)(path.Grade()/100);
        return new(Basis.LookingAt(heading,Vector3.Up),V(p.Centre));
    }
}
