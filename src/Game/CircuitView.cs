using CyclingSimulator.Core;
using Godot;

public partial class CircuitView : SubViewportContainer
{
    private static readonly StringName SetMotion = new("set_motion");
    private static readonly StringName SetFirstPerson = new("set_first_person");
    private readonly Node3D rider = new();
    private readonly Camera3D camera = new();
    private readonly Node3D assembly = new() { Name = "Assembly" };
    private Node3D bike = null!;
    private readonly RiderLighting lighting = new() { Name = "SubjectLighting" };
    private double displayed, goal, from, phase;
    private double lastPosition = double.NaN, lastAnimatedDistance = double.NaN, lastCrank = double.NaN;
    private double rpm;
    private readonly PelotonRider avatar = new();
    private const float RearAzimuth = .63f;
    private float azimuth = RearAzimuth;
    private float zoom;
    private bool? cameraMode;
    private bool cameraMoved;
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
    public void RotateView(float radians)
    {
        if (FirstPerson) return;
        azimuth = Mathf.Wrap(azimuth + radians, -Mathf.Pi, Mathf.Pi);
        cameraMoved = true;
    }
    public void CentreView()
    {
        azimuth = RearAzimuth;
        zoom = 0;
        cameraMoved = true;
    }
    public void ZoomView(float steps)
    {
        if (FirstPerson) return;
        zoom = Mathf.Clamp(zoom + steps / 6f, 0, 1);
        cameraMoved = true;
    }
    public override void _Ready()
    {
        Stretch = true;
        CustomMinimumSize = new Vector2(0,120);
        MouseFilter = MouseFilterEnum.Ignore;
        var viewport = new SubViewport { OwnWorld3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.WhenParentVisible };
        viewport.Msaa3D=Viewport.Msaa.Msaa2X;
        AddChild(viewport);
        var world = new Node3D { Name = "Circuit" };
        viewport.AddChild(world);
        world.AddChild(new WorldEnvironment { Environment = new Godot.Environment {
            BackgroundMode=Godot.Environment.BGMode.Sky,
            Sky=new Sky { SkyMaterial=new ShaderMaterial {Shader=GD.Load<Shader>("res://horizon.gdshader")} },
            AmbientLightSource=Godot.Environment.AmbientSource.Color, AmbientLightColor=new Color("#e1e0f6"),
            AmbientLightEnergy=.47f, ReflectedLightSource=Godot.Environment.ReflectionSource.Sky,
            GlowEnabled=true, GlowBlendMode=Godot.Environment.GlowBlendModeEnum.Additive,
            GlowIntensity=.37f, GlowHdrThreshold=1.35f } });
        world.AddChild(new DirectionalLight3D {RotationDegrees=new(-32,-58,0),LightColor=new Color("#ffe4c5"),LightEnergy=1.5f,LightCullMask=1});
        var route=GD.Load<ArrayMesh>("res://anneau.obj");
        roadMesh.Mesh=route;
        for (int i=0;i<route.GetSurfaceCount();i++)
        {
            string surface=route.SurfaceGetName(i);
            if (surface is "montee" or "montee_forte" or "descente" or "descente_forte" or "plat") shoulders.Add(i);
            if (surface=="bitume") roadMesh.SetSurfaceOverrideMaterial(i,new ShaderMaterial {Shader=GD.Load<Shader>("res://asphalt.gdshader")});
        }
        world.AddChild(roadMesh);
        var gates = GD.Load<PackedScene>("res://Portiques.tscn").Instantiate<Node3D>();
        world.AddChild(gates);
        rider.Name = "Rider";
        world.AddChild(rider);
        rider.AddChild(new MeshInstance3D {
            Mesh = new PlaneMesh { Size = new(.85f, 1.65f) },
            MaterialOverride = new ShaderMaterial { Shader = GD.Load<Shader>("res://contact.gdshader") },
            Position = new(0,.019f,0), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        rider.AddChild(assembly);
        bike = GD.Load<PackedScene>("res://bike/AeroBike.tscn").Instantiate<Node3D>();
        assembly.AddChild(bike);
        assembly.AddChild(avatar);
        foreach (var mesh in assembly.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>())
            mesh.Layers = RiderLighting.SubjectLayer;
        rider.AddChild(lighting);
        lighting.Configure(gates);
        rider.AddChild(camera);
        camera.Current = true;
        SetPose();
    }
    public void Observe(double metres, double cadence, bool riding)
    {
        rpm = riding ? cadence : 0;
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
        if (lastCrank != crank) avatar.Pedal(crank);
        if (lastCrank != crank || lastAnimatedDistance != displayed)
            bike.Call(SetMotion, displayed, crank);
        lastCrank = crank;
        lastAnimatedDistance = displayed;
        SetPose();
    }
    private void SetPose()
    {
        if (lastPosition != displayed)
        {
            double a = displayed / CircuitPosition.Radius;
            const double laneRadius = CircuitPosition.Radius + .92;
            rider.Position = new((float)(laneRadius*Math.Sin(a)), (float)CircuitPosition.Elevation(displayed),
                (float)(laneRadius*Math.Cos(a)));
            var heading = new Vector3((float)Math.Cos(a), (float)CircuitPosition.Grade(displayed)/100, -(float)Math.Sin(a));
            rider.LookAt(rider.GlobalPosition + heading.Normalized());
            lighting.Travel(displayed);
            lastPosition = displayed;
        }
        if (cameraMode == FirstPerson && !cameraMoved) return;
        if (cameraMode != FirstPerson)
        {
            avatar.SetFirstPerson(FirstPerson);
            bike.Call(SetFirstPerson, FirstPerson);
            cameraMode = FirstPerson;
        }
        cameraMoved = false;
        // Clip behind the forearms in the cockpit, where the virtual eye sits behind the shoulders.
        camera.Near = FirstPerson ? .415f : .05f;
        float side = Mathf.SmoothStep(0, 1, (Mathf.Abs(azimuth) - RearAzimuth) / 1.25f);
        var target = FirstPerson ? new Vector3(0, .68f, -2.35f) : new Vector3(0, .83f, Mathf.Lerp(-.24f, -.08f, side));
        float radiusFromRider = Mathf.Lerp(Mathf.Lerp(3.66f, 2.92f, side), .60f, zoom);
        if (!FirstPerson) target = target.Lerp(new Vector3(0, 1.455f, -.30f), zoom);
        var eye = FirstPerson ? new Vector3(0, 1.53f, .05f) : new Vector3(radiusFromRider * Mathf.Sin(azimuth),
            Mathf.Lerp(Mathf.Lerp(1.47f, 1.12f, side), 1.49f, zoom), radiusFromRider * Mathf.Cos(azimuth) - .30f * zoom);
        camera.Position = eye;
        camera.Fov = FirstPerson ? 70 : Mathf.Lerp(Mathf.Lerp(46, 40, side), 36, zoom);
        camera.Basis = Basis.LookingAt(target - eye, Vector3.Up);
    }
}
