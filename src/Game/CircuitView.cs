using CyclingSimulator.Core;
using Godot;

public partial class CircuitView : SubViewportContainer
{
    private readonly Node3D rider = new();
    private readonly Camera3D camera = new();
    private readonly Node3D bike = new();
    private double displayed, goal, from, phase;
    private double rpm;
    private MeshInstance3D[] feet = [];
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
        CustomMinimumSize = new Vector2(0,320);
        MouseFilter = MouseFilterEnum.Ignore;
        var viewport = new SubViewport { OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.WhenParentVisible };
        AddChild(viewport);
        var world = new Node3D();
        viewport.AddChild(world);
        world.AddChild(new WorldEnvironment { Environment = new Godot.Environment {
            BackgroundMode = Godot.Environment.BGMode.Sky, Sky=new Sky { SkyMaterial=new ProceduralSkyMaterial {
                SkyTopColor=new Color("#101d39"), SkyHorizonColor=new Color("#77829e"),
                GroundHorizonColor=new Color("#77829e"), GroundBottomColor=new Color("#182339"), SunAngleMax=0 } },
            AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Colors.White,
            AmbientLightEnergy = 0.75f, FogEnabled = true, FogLightColor = new Color("#37556c"), FogDensity = .003f } });
        world.AddChild(new DirectionalLight3D { RotationDegrees = new Vector3(-55,-35,0),LightEnergy = 1.15f });
        var route=GD.Load<ArrayMesh>("res://anneau.obj");
        roadMesh.Mesh=route;
        for (int i=0;i<route.GetSurfaceCount();i++)
            if (route.SurfaceGetName(i) is "montee" or "montee_forte" or "descente" or "descente_forte" or "plat") shoulders.Add(i);
        world.AddChild(roadMesh);
        world.AddChild(rider);
        rider.AddChild(bike);
        MeshInstance3D Part(Mesh mesh, Vector3 pos, string color, Vector3 angle = default)
        {
            var node = new MeshInstance3D { Mesh = mesh, Position = pos, RotationDegrees = angle,
                MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(color) } };
            bike.AddChild(node);
            return node;
        }
        foreach (float z in new[]{-.53f,.53f})
            Part(new TorusMesh { InnerRadius=.26f, OuterRadius=.34f,Rings=20,RingSegments=8 },new(0,.35f,z),"#79e5ce",new(0,0,90));
        Part(new BoxMesh { Size=new(.10f,.10f,.70f) },new(0,.55f,.26f),"#69ddbc",new(35,0,0));
        Part(new BoxMesh { Size=new(.10f,.10f,.72f) },new(0,.53f,-.21f),"#69ddbc",new(38,0,0));
        Part(new BoxMesh { Size=new(.09f,.09f,.73f) },new(0,.76f,-.04f),"#a7f3d9",new(-8,0,0));
        Part(new BoxMesh { Size=new(.08f,.08f,.58f) },new(0,.62f,-.48f),"#88afa9",new(82,0,0));
        Part(new BoxMesh { Size=new(.44f,.06f,.10f) },new(0,.91f,-.44f),"#e6f4f3");
        Part(new CapsuleMesh { Radius=.17f, Height=.67f },new(0,1.05f,0),"#e56342",new(-40,0,0));
        Part(new SphereMesh { Radius=.15f, Height=.30f },new(0,1.38f,-.21f),"#fbdfa3");
        feet = new[]{-1,1}.Select(i => Part(new CapsuleMesh { Radius=.08f, Height=.45f },new(i*.14f,.62f,0),"#263144")).ToArray();
        rider.AddChild(camera);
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
        for (int i=0;i<feet.Length;i++)
        {
            double a=crank+i*Math.PI;
            feet[i].Position = new Vector3(i==0 ? -.14f : .14f,.62f + .10f*(float)Math.Cos(a),.13f*(float)Math.Sin(a));
        }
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
        camera.Position = FirstPerson ? new(0,1.48f,-.12f) : new(1.05f,1.9f,3.3f);
        camera.RotationDegrees = FirstPerson ? new(-4,0,0) : new(-12,10,0);
    }
}
