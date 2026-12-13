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
    private readonly NightBike neon=new();
    private readonly ShaderMaterial sky=new();
    private readonly Godot.Environment environment=new();
    private readonly SubViewport viewport=new() { OwnWorld3D=true,RenderTargetUpdateMode=SubViewport.UpdateMode.WhenParentVisible };
    private NightRegion? region;
    private readonly AtlasView atlas=new() {Visible=false};
    private Node3D gates=null!;
    private Navigation? origin, destination;
    private Way? incoming;
    private double displayed, goal, from, phase;
    private double lastPosition = double.NaN, lastAnimatedDistance = double.NaN, lastCrank = double.NaN;
    private double rpm,lastSpeed,entrySpeed,exitSpeed;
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
        atlas.Zone(next);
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
        AddChild(viewport);
        var world = new Node3D { Name = "Circuit" };
        viewport.AddChild(world);
        sky.Shader=GD.Load<Shader>("res://horizon.gdshader");
        environment.BackgroundMode=Godot.Environment.BGMode.Sky;
        environment.Sky=new Sky { SkyMaterial=sky };
        environment.AmbientLightSource=Godot.Environment.AmbientSource.Color;
        environment.AmbientLightColor=new("#aecbea");
        environment.AmbientLightEnergy=.23f;
        environment.ReflectedLightSource=Godot.Environment.ReflectionSource.Sky;
        environment.GlowEnabled=true;
        environment.GlowBlendMode=Godot.Environment.GlowBlendModeEnum.Additive;
        environment.GlowIntensity=.74f;
        environment.GlowHdrThreshold=.78f;
        environment.GlowHdrScale=1.6f;
        float[] levels=[.41f,.62f,.97f,.58f,.59f];
        for(int i=0;i<levels.Length;i++) environment.SetGlowLevel(i,levels[i]);
        world.AddChild(new WorldEnvironment { Environment=environment });
        world.AddChild(new DirectionalLight3D {RotationDegrees=new(-32,-58,0),LightColor=new Color("#588ecd"),LightEnergy=.45f,LightCullMask=1});
        NightBike.Portals(GD.Load<ArrayMesh>("res://portal.obj"));
        var route=GD.Load<ArrayMesh>("res://anneau.obj");
        roadMesh.Mesh=route;
        for (int i=0;i<route.GetSurfaceCount();i++)
        {
            string surface=route.SurfaceGetName(i);
            if (surface is "montee" or "montee_forte" or "descente" or "descente_forte" or "plat") shoulders.Add(i);
            if (surface=="bitume") roadMesh.SetSurfaceOverrideMaterial(i,new ShaderMaterial {Shader=GD.Load<Shader>("res://asphalt.gdshader")});
        }
        world.AddChild(roadMesh);
        world.AddChild(atlas);
        gates = GD.Load<PackedScene>("res://Portiques.tscn").Instantiate<Node3D>();
        world.AddChild(gates);
        rider.Name = "Rider";
        world.AddChild(rider);
        rider.AddChild(assembly);
        bike = GD.Load<PackedScene>("res://bike/AeroBike.tscn").Instantiate<Node3D>();
        assembly.AddChild(bike);
        var model = bike.GetNode<Node3D>("Assembly");
        avatar.Position = model.Position;
        var frontZ = model.GetNode<Node3D>("FrontWheel").Position.Z;
        var rearZ = model.GetNode<Node3D>("RearWheel").Position.Z;
        var contact = new ShaderMaterial { Shader = GD.Load<Shader>("res://contact.gdshader") };
        contact.SetShaderParameter("wheelbase", rearZ-frontZ);
        rider.AddChild(new MeshInstance3D {
            Mesh = new PlaneMesh { Size = new(.85f, 1.65f) },
            MaterialOverride = contact,
            Position = new(0,.019f,(frontZ+rearZ)*.5f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        assembly.AddChild(avatar);
        neon.Fit(assembly);
        avatar.Fabric=neon.Kit;
        rider.AddChild(lighting);
        lighting.Configure(gates);
        rider.AddChild(camera);
        camera.Far=1700;
        camera.Current = true;
        Quality(1);
        SetPose();
    }
    internal void Paint(int jersey,int frame)
    {
        neon.Paint(jersey,frame);
        atlas.Wheels(NightBike.Palettes[frame].Glow);
    }
    private CameraMotion chase;
    private double velocity,pitch;
    private bool automatic;
    private FrameBudget budget=new();
    internal float RenderScale=>viewport.Scaling3DScale;
    internal void Glow(bool enabled)=>environment.GlowEnabled=enabled;

    public void Quality(int level)
    {
        automatic=level==3;
        budget=new();
        ApplyQuality(automatic ? 1 : level);
    }
    private void ApplyQuality(int level)
    {
        viewport.Msaa3D=level switch {0=>Viewport.Msaa.Disabled,2=>Viewport.Msaa.Msaa4X,_=>Viewport.Msaa.Msaa2X};
        viewport.Scaling3DScale=automatic ? budget.Scale : level==0 ? .82f : 1;
        lighting.Shadows(level>0);
        sky.SetShaderParameter("curtains",level>0);
        neon.Detailed=level>0;
        atlas.Detail(automatic && level==0 ? -1 : level);
        environment.GlowIntensity=level==0 ? .50f : .74f;
        bool advanced=level==2 && RenderingServer.GetCurrentRenderingMethod()=="forward_plus";
        environment.SsrEnabled=advanced;
        environment.SsaoEnabled=advanced;
        environment.VolumetricFogEnabled=advanced;
        environment.VolumetricFogDensity=.003f;
        environment.VolumetricFogLength=92;
        environment.VolumetricFogAlbedo=new("#6c9bc8");
        environment.VolumetricFogSkyAffect=.06f;
        environment.FogEnabled=level>0;
        environment.FogDensity=.00043f;
        environment.FogSkyAffect=0;
        environment.FogLightColor=new("#34698c");
    }
    private RidingPose poseGoal;
    internal void Follow(CircuitPosition position, double cadence, bool riding,double watts=0,double kg=75)
    {
        velocity=riding ? position.Speed : 0;
        pitch=position.Slope();
        poseGoal=RidingPose.From(position,cadence,watts,kg,riding);
        neon.Observe(riding,position.Speed,watts,position.Slope());
        var next=NightRegion.For(position.Path?.Link ?? 0);
        if(region!=next)
        {
            region=next;
            region.Apply(sky);
            lighting.Tint(region.Tint);
        }
        if(position.Path is not {} path)
        {
            atlas.Visible=false;
            roadMesh.Visible=gates.Visible=true;
            origin=destination=null;
            Observe(position.Metres,cadence,riding);
            return;
        }
        roadMesh.Visible=gates.Visible=false;
        atlas.Visible=true;
        atlas.Guide(path);
        rpm=riding ? cadence : 0;
        if(!riding)
        {
            lastSpeed=0;
            phase=1;
        }
        if(destination==path && goal==position.Metres) return;
        double step=position.Metres-goal;
        if(destination is {} same && step==0 && path.Route==same.Route && path.Link==same.Link && path.Offset==same.Offset)
        {
            if(origin is {} first && first.Way()==path.Way()) origin=first with {Choice=path.Choice,Goal=path.Goal,Stops=path.Stops};
            destination=path;
            return;
        }
        if(destination is {} old && step>0 && step<45 && old.Travel(step).Way()==path.Way())
        {
            entrySpeed=lastSpeed;
            exitSpeed=velocity;
            if(old.Way()!=path.Way() || old.Remaining()<=step) incoming=old.Way();
            origin=old;
            from=goal;
            phase=0;
        }
        else
        {
            if(destination?.Way()!=path.Way()) incoming=null;
            origin=path;
            from=position.Metres;
            phase=1;
        }
        lastSpeed=velocity;
        destination=path;
        goal=position.Metres;
        lastPosition=double.NaN;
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
    internal void Summit(int link)=>atlas.Summit(link);
    internal void Pace(SectionTiming? timing)=>atlas.Pace(timing);
    private double crank;
    public override void _Process(double delta)
    {
        if(automatic && IsVisibleInTree() && budget.Sample(delta))
            ApplyQuality(budget.Step==2 ? 0 : 1);
        chase=chase.Follow(velocity,pitch,poseGoal.Lean,delta);
        phase = Math.Min(1,phase + delta);
        atlas.MovePace(phase);
        displayed = from + (origin.HasValue && goal>=from
            ? WheelMotion.Distance(goal-from,entrySpeed,exitSpeed,phase) : (goal-from)*phase);
        neon.Animate(delta,displayed,FirstPerson);
        atlas.Pulse(delta);
        crank = WheelMotion.Pedal(crank,rpm,velocity,delta);
        assembly.Rotation=new(0,0,Mathf.Lerp(assembly.Rotation.Z,(float)(poseGoal.Lean+.046*poseGoal.Stand*Math.Sin(crank)),1-Mathf.Exp(-5*(float)delta)));
        avatar.Effort=neon.Power;
        avatar.Bend=assembly.Rotation.Z;
        avatar.Pedalling=rpm>0;
        avatar.FollowBars(pitch,velocity,velocity>0,poseGoal.Stand>0,delta);
        avatar.Animate(crank,poseGoal.Stand,poseGoal.Aero,delta);
        if (lastCrank != crank || lastAnimatedDistance != displayed)
            bike.Call(SetMotion, displayed, crank);
        lastCrank = crank;
        lastAnimatedDistance = displayed;
        SetPose(delta);
    }
    private void SetPose(double delta=0)
    {
        if (origin is {} start && destination is {} end)
        {
            Navigation path=phase>=1 ? end : start.Travel(Math.Max(0,displayed-from));
            avatar.LookAhead(path,velocity);
            var pose=AtlasView.Pose(path);
            const double arc=12;
            // Blend headings over the flat junction deck. The simulation owns the actual branch.
            if(!path.Summit() && path.Remaining()<arc)
            {
                var next=path.Next();
                var exit=AtlasView.Pose(new(path.Route,next.Link,next.Entry,next.Sign));
                pose.Basis=pose.Basis.Slerp(exit.Basis,(float)((arc-path.Remaining())/(2*arc)));
            }
            else if(incoming is {} ahead && (ahead.Link!=path.Link || ahead.Loop) && path.Way().Road.Length-path.Remaining()<arc)
            {
                var entry=AtlasView.Pose(new(path.Route,ahead.Link,ahead.Reverse.Entry,ahead.Sign));
                pose.Basis=entry.Basis.Slerp(pose.Basis,(float)(.5+(path.Way().Road.Length-path.Remaining())/(2*arc)));
            }
            rider.Basis=rider.Basis.Slerp(pose.Basis,(float)(1-Math.Exp(-delta*12))).Orthonormalized();
            rider.Position=pose.Origin+rider.Basis.X*.88f;
            atlas.Illuminate(path,rider.Position,-rider.Basis.Z,neon.Power);
            lighting.Travel(0,atlas.GateDistance(path));
            lastPosition=displayed;
        }
        else if (lastPosition != displayed)
        {
            avatar.LookAhead(null,0);
            double a = displayed / CircuitPosition.Radius;
            const double laneRadius = CircuitPosition.Radius + .92;
            rider.Position = new((float)(laneRadius*Math.Sin(a)), (float)CircuitPosition.Elevation(displayed),
                (float)(laneRadius*Math.Cos(a)));
            var heading = new Vector3((float)Math.Cos(a), (float)CircuitPosition.Grade(displayed)/100, -(float)Math.Sin(a));
            rider.LookAt(rider.GlobalPosition + heading.Normalized());
            lighting.Travel(displayed);
            lastPosition = displayed;
        }
        if (cameraMode == FirstPerson && !cameraMoved && chase.Rush==0 && chase.Bank==0) return;
        if (cameraMode != FirstPerson)
        {
            avatar.SetFirstPerson(FirstPerson);
            neon.HandlebarView(FirstPerson);
            bike.Call(SetFirstPerson, FirstPerson);
            cameraMode = FirstPerson;
        }
        cameraMoved = false;
        // Clip behind the forearms in the cockpit, where the virtual eye sits behind the shoulders.
        camera.Near = FirstPerson ? .415f : .05f;
        float side = Mathf.SmoothStep(0, 1, (Mathf.Abs(azimuth) - RearAzimuth) / 1.25f);
        var target = FirstPerson ? new Vector3(0, .59f, -2.35f) : new Vector3(0, .83f, Mathf.Lerp(-.24f, -.08f, side));
        float radiusFromRider = Mathf.Lerp(Mathf.Lerp(3.66f, 2.92f, side), .60f, zoom);
        if (!FirstPerson) target = target.Lerp(new Vector3(0, 1.455f, -.30f), zoom);
        var eye = FirstPerson ? new Vector3(0, 1.53f, .05f) : new Vector3(radiusFromRider * Mathf.Sin(azimuth),
            Mathf.Lerp(Mathf.Lerp(1.47f, 1.12f, side), 1.49f, zoom), radiusFromRider * Mathf.Cos(azimuth) - .30f * zoom);
        float rush=(float)chase.Rush*(1-zoom);
        if(!FirstPerson)
        {
            eye+=new Vector3(0,-.22f,.33f)*rush;
            target.Z-=.42f*rush;
        }
        camera.Position = eye + avatar.Position;
        camera.Fov = FirstPerson ? 70 : Mathf.Lerp(Mathf.Lerp(46, 40, side), 36, zoom);
        camera.Fov+=rush*(FirstPerson ? 5 : 6);
        camera.Basis = Basis.LookingAt(target - eye, Vector3.Up)*new Basis(Vector3.Back,(float)chase.Bank*(1-zoom));
    }
}
