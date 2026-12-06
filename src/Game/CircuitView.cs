using CyclingSimulator.Core;
using Godot;

public partial class CircuitView : SubViewportContainer
{
    private readonly Node3D rider = new();
    private readonly Camera3D camera = new();
    private readonly Node3D bike = new();
    private double displayed, goal, from, phase;
    private double rpm;
    private readonly RoadCyclist avatar=new();
    private readonly Node3D cockpitBar=new();
    private readonly MeshInstance3D roadMesh=new();
    private readonly List<int> shoulders=[];
    private readonly StandardMaterial3D zone=new();
    private Color? lastZone;
    public void ShowZone(double? fraction)
    {
        Color? next=fraction is null ? null : Color.FromHtml(fraction.Value switch {
            <0.55=>"#adb6ba", <0.75=>"#4b97f2", <0.90=>"#51d790", <1.05=>"#efd155",
            <1.20=>"#ff993e", <1.5=>"#ef554c", _=>"#a87cff" });
        if (next==lastZone) return;
        lastZone=next;
        if (next.HasValue) zone.AlbedoColor=next.Value;
        foreach (int i in shoulders) roadMesh.SetSurfaceOverrideMaterial(i,next.HasValue ? zone : null);
    }
    public bool FirstPerson { get; set; }
    public override void _Ready()
    {
        Stretch = true;
        CustomMinimumSize = new Vector2(0,120);
        MouseFilter = MouseFilterEnum.Ignore;
        var viewport = new SubViewport { OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.WhenParentVisible };
        viewport.Msaa3D=Viewport.Msaa.Msaa2X;
        AddChild(viewport);
        var world = new Node3D();
        viewport.AddChild(world);
        world.AddChild(new WorldEnvironment { Environment = new Godot.Environment {
            BackgroundMode=Godot.Environment.BGMode.Sky,
            Sky=new Sky { SkyMaterial=new ShaderMaterial {Shader=GD.Load<Shader>("res://horizon.gdshader")} },
            AmbientLightSource=Godot.Environment.AmbientSource.Color, AmbientLightColor=new Color("#e1e0f6"),
            AmbientLightEnergy=0.76f, ReflectedLightSource=Godot.Environment.ReflectionSource.Disabled } });
        world.AddChild(new DirectionalLight3D {RotationDegrees=new(-32,-58,0),LightColor=new Color("#ffe4c5"),LightEnergy=1.5f});
        var route=GD.Load<ArrayMesh>("res://anneau.obj");
        roadMesh.Mesh=route;
        for (int i=0;i<route.GetSurfaceCount();i++)
        {
            string surface=route.SurfaceGetName(i);
            if (surface is "montee" or "montee_forte" or "descente" or "descente_forte" or "plat") shoulders.Add(i);
            if (surface=="bitume") roadMesh.SetSurfaceOverrideMaterial(i,new ShaderMaterial {Shader=GD.Load<Shader>("res://asphalt.gdshader")});
        }
        world.AddChild(roadMesh);
        world.AddChild(GD.Load<PackedScene>("res://Portiques.tscn").Instantiate());
        world.AddChild(rider);
        rider.AddChild(new MeshInstance3D {
            Mesh=new PlaneMesh { Size=new(.98f,1.98f) },
            MaterialOverride=new ShaderMaterial { Shader=GD.Load<Shader>("res://contact.gdshader") },
            Position=new(.03f,.025f,.03f),CastShadow=GeometryInstance3D.ShadowCastingSetting.Off });
        rider.AddChild(bike);
        bike.AddChild(avatar);
        rider.AddChild(camera);
        camera.AddChild(cockpitBar);
        var tape=new StandardMaterial3D { AlbedoColor=new("#2c2936"),Roughness=.9f };
        void Bar(Vector3 a,Vector3 b,float radius)
        {
            var segment=new MeshInstance3D {Mesh=new CylinderMesh {TopRadius=radius,BottomRadius=radius,
                Height=a.DistanceTo(b),RadialSegments=12},MaterialOverride=tape,
                Position=(a+b)*.5f,Quaternion=new Quaternion(Vector3.Up,(b-a).Normalized())};
            cockpitBar.AddChild(segment);
        }
        Bar(new(-.31f,-.265f,-.415f),new(.31f,-.265f,-.415f),.016f);
        Bar(new(0,-.335f,-.32f),new(0,-.263f,-.418f),.022f);
        foreach (int side in new[]{-1,1})
        {
            Bar(new(side*.31f,-.265f,-.415f),new(side*.34f,-.25f,-.49f),.016f);
            Bar(new(side*.34f,-.25f,-.49f),new(side*.34f,-.226f,-.54f),.022f);
        }
        camera.Current = true;
        SetPose();
    }
    public void Observe(double metres,double? cadence, bool riding)
    {
        rpm = riding ? cadence ?? 0 : 0;
        if (goal == metres) return;
        if (Math.Abs(metres - displayed) > 40 || metres < goal) displayed = metres;
        from = displayed;
        goal = metres;
        phase = 0;
    }
    private double crank;
    public override void _Process(double delta)
    {
        phase = Math.Min(1,phase + delta);
        displayed = from + (goal - from) * phase;
        crank += rpm * Math.Tau / 60 * delta;
        if (rpm>0) avatar.Pedal(crank);
        SetPose();
    }
    private void SetPose()
    {
        double a=displayed/CircuitPosition.Radius;
        rider.Position = new((float)(CircuitPosition.Radius*Math.Sin(a)),(float)CircuitPosition.Elevation(displayed),
            (float)(CircuitPosition.Radius*Math.Cos(a)));
        var heading = new Vector3((float)Math.Cos(a),(float)CircuitPosition.Grade(displayed)/100,-(float)Math.Sin(a)).Normalized();
        rider.LookAt(rider.GlobalPosition+heading);
        bike.Visible = !FirstPerson;
        cockpitBar.Visible=FirstPerson;
        camera.Position = FirstPerson ? new(0,1.48f,-.12f) : new(.85f,1.50f,3.30f);
        camera.RotationDegrees = FirstPerson ? new(-4,0,0) : new(-6,11,0);
    }
}
