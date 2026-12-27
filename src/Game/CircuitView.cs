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
    private bool pedallingEnabled,virtualRide;
    private readonly CrankMotion pedals=new();
    internal double DisplayCadence=>pedals.Rpm;
    private readonly PelotonRider avatar = new();
    private const float RearAzimuth = .63f;
    private float azimuth = RearAzimuth;
    private float zoom;
    private bool? cameraMode;
    private bool cameraMoved,portraitView;
    private float cityView;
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
    private readonly PaceBeacon beacon=new();
    public void ResetEffort(){avatar.ResetEffort();expression=new();}
    public void CycleAnatomy()=>avatar.CycleAnatomy();
    public void Drink()=>avatar.RequestDrink();
    public void EditFace()=>avatar.EditFace();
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
        environment.Sky=new Sky { SkyMaterial=sky, ProcessMode=Sky.ProcessModeEnum.Realtime };
        environment.AmbientLightSource=Godot.Environment.AmbientSource.Color;
        environment.AmbientLightColor=new("#aecbea");
        environment.AmbientLightEnergy=.23f;
        environment.ReflectedLightSource=Godot.Environment.ReflectionSource.Sky;
        environment.GlowEnabled=true;
        environment.GlowBlendMode=Godot.Environment.GlowBlendModeEnum.Additive;
        environment.GlowIntensity=.74f;
        environment.GlowHdrThreshold=1.05f;
        environment.GlowHdrScale=1.32f;
        float[] levels=[.22f,.53f,.91f,.64f,.38f];
        for(int i=0;i<levels.Length;i++) environment.SetGlowLevel(i,levels[i]);
        world.AddChild(new WorldEnvironment { Environment=environment });
        world.AddChild(sunLight);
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
        world.AddChild(beacon);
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
        atlas.Weather.RearAxle=rearZ;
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
    internal Landscapes Scenery=>atlas.Scenery;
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
        lighting.Shadows(level);
        var range=SceneryRange.For(level,automatic,budget.Step);
        camera.Far=range.Far;
        sky.SetShaderParameter("curtains",level>0);
        neon.Detailed=level>0;
        environment.GlowIntensity=level==0 ? .50f : .74f;
        bool advanced=level==2 && RenderingServer.GetCurrentRenderingMethod()=="forward_plus";
        atlas.Detail(range,advanced);
        environment.SsrEnabled=advanced;
        environment.SsaoEnabled=advanced;
        environment.VolumetricFogEnabled=advanced;
        environment.VolumetricFogDensity=.003f;
        environment.VolumetricFogLength=92;
        environment.VolumetricFogAlbedo=new("#6c9bc8");
        environment.VolumetricFogSkyAffect=.06f;
        environment.FogEnabled=level>0;
        environment.FogDensity=range.FogDensity;
        environment.FogSkyAffect=0;
        environment.FogLightColor=new("#34698c");
    }
    private RidingPose poseGoal;
    private RideExpression expression=new();
    private double effortPerKg,worldTime;
    private readonly DirectionalLight3D sunLight=new() {LightCullMask=1};
    public int SolarMode {get;set;}
    public int WeatherMode {get;set;}
#if DEBUG
    private Navigation? preview;
    // Render a road sample in an isolated visual test. No session state is changed.
    public void PreviewSegment(int link,float fraction)
    {
        if(!OS.GetCmdlineUserArgs().Contains("--ride-smoke")) return;
        var road=RoadBook.Roads[link];
        preview=new Navigation(0,link,road.Base+(road.Length-road.Base)*Math.Clamp(Math.Abs(fraction),0,1),fraction<0 ? -1 : 1);
        Follow(new CircuitPosition(Path:preview),0,false);
        rider.Basis=AtlasView.Pose(preview.Value).Basis;
    }
#endif
    internal void Follow(CircuitPosition position, double cadence, bool riding,double watts=0,double kg=75,bool simulated=false)
    {
#if DEBUG
        if(preview is {} sample) position=new CircuitPosition(Path:sample);
#endif
        virtualRide=simulated;
        pedallingEnabled=riding;
        velocity=riding ? position.Speed : 0;
        pitch=position.Slope();
        beacon.Observe(position);
        avatar.Drive(riding ? watts : 0,kg);
        effortPerKg=riding ? watts/Math.Max(kg,1) : 0;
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
            virtualRide=simulated;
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
        virtualRide=false;
        pedallingEnabled=riding;
        rpm = riding ? cadence : 0;
        if (goal == metres) return;
        if (Math.Abs(metres - displayed) > 40 || metres < goal) displayed = metres;
        from = displayed;
        goal = metres;
        phase = 0;
    }
    internal void Summit(int link)=>atlas.Summit(link);
    internal void Pace(SectionTiming? timing)=>atlas.Pace(timing);
    private bool suspended;
    private double crank;
    public override void _Process(double delta)
    {
        // SubViewport children do not inherit CanvasItem visibility. Keep ride time
        // and interpolated distance current but suspend the two independent mirrors.
        bool visible=IsVisibleInTree();
        if(automatic && visible && budget.Sample(delta))
            ApplyQuality(budget.Step==2 ? 0 : 1);
        chase=chase.Follow(velocity,pitch,poseGoal.Lean,delta);
        phase = Math.Min(1,phase + delta);
        displayed = from + (origin.HasValue && goal>=from
            ? WheelMotion.Distance(goal-from,entrySpeed,exitSpeed,phase) : (goal-from)*phase);
        if(!visible)
        {
            if(!suspended) atlas.Weather.Suspend();
            suspended=true;
            return;
        }
        suspended=false;
        atlas.MovePace(phase);
        neon.Animate(delta,displayed,FirstPerson);
        atlas.Pulse(delta);
        double rolling=origin.HasValue && goal>from && phase<1
            ? WheelMotion.Speed(goal-from,entrySpeed,exitSpeed,phase) : velocity;
        bool clear=!avatar.Drinking && !avatar.DrinkQueued && Math.Abs(poseGoal.Lean)<.12 && poseGoal.Aero<.15;
        double cadence=expression.Cadence(rpm,delta,virtualRide,pedallingEnabled,clear,rolling,pitch,effortPerKg);
        pedals.Advance(cadence,rolling,virtualRide,pedallingEnabled,delta);
        crank=pedals.Phase;
        var surface=destination is {} path ? RoadDynamics.Surface(path.Link,path.Offset) : RoadSurface.Asphalt;
        double climb=RideExpression.Climbing(pitch,effortPerKg) ? 1 : 0;
        expression.Advance(delta,displayed,rolling,virtualRide ? pedals.Rpm : rpm,effortPerKg,climb,surface,pedallingEnabled,clear);
        avatar.Express(expression);
        avatar.Bend=avatar.Bank((float)poseGoal.Lean);
        avatar.Pedalling=pedallingEnabled && rpm>0 && pedals.Rpm>.1;
        avatar.FollowBars(pitch,velocity,velocity>0,expression.Standing>0,delta);
        avatar.Animate(crank,expression.Standing,poseGoal.Aero,delta);
        assembly.Rotation=new(0,0,avatar.Roll);
        if (lastCrank != crank || lastAnimatedDistance != displayed)
            bike.Call(SetMotion, displayed, crank);
        lastCrank = crank;
        lastAnimatedDistance = displayed;
        SetPose(delta);
        neon.RiderFinish(avatar,atlas.Weather.RainExposure,(float)delta);
        atlas.AnimateCity(delta,rider.GlobalPosition);
        if(pedallingEnabled) worldTime+=delta;
        var climate=RideClimate.At(worldTime,SolarMode,WeatherMode);
        bool alpine=destination?.Link is 11 or 26;
        float day=(float)climate.Day,dusk=(float)climate.Dusk,storm=(float)climate.Storm;
        sky.SetShaderParameter("climate",new Vector4(day,dusk,storm,(float)climate.SunHeight));
        sky.SetShaderParameter("alpine",alpine);
        sunLight.RotationDegrees=new(-Mathf.Lerp(32,Mathf.Max(6,45*(float)climate.SunHeight),day),-58,0);
        sunLight.LightEnergy=.45f+day*(1.55f-storm*.83f);
        sunLight.LightColor=new Color("#588ecd").Lerp(new Color("#fff4d8"),day).Lerp(new Color("#ff9664"),dusk);
        environment.AmbientLightEnergy=.23f+day*.56f;
        environment.FogLightColor=new Color("#34698c").Lerp(new Color("#b2d8fa"),day).Lerp(new Color("#ef9082"),dusk*.56f);
        if(cityView>0 && atlas.Visible)
        {
            var grade=atlas.DistrictLight(camera);
            var tint=new Color(grade.X,grade.Y,grade.Z);
            var fog=environment.FogLightColor;
            environment.FogLightColor=fog.Lerp(fog*tint,cityView*.84f);
            sunLight.LightColor=sunLight.LightColor.Lerp(sunLight.LightColor*tint,cityView*.38f);
        }
        lighting.Daylight(day,storm);
        atlas.Climate(day,storm);
        atlas.Weather.Follow(camera,rider.GlobalTransform,!avatar.EditingFace ? storm : 0,(float)velocity,cityView,alpine);
    }
    private void SetPose(double delta=0)
    {
        if (origin is {} start && destination is {} end)
        {
            Navigation path=phase>=1 ? end : start.Travel(Math.Max(0,displayed-from));
            avatar.LookAhead(path,velocity);
            beacon.Follow(path,phase,displayed);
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
        float framing=destination is {} nav ? nav.Link switch
        {
            UrbanRoads.Skyline=>.84f,
            UrbanRoads.Access=>Mathf.SmoothStep(0,1,(float)(280-nav.Offset)/140),
            3=>Mathf.SmoothStep(0,1,(float)(320-(nav.Way().Road.Length-nav.Offset))/150),
            0=>Mathf.SmoothStep(0,1,(float)(1020-nav.Offset)/150),
            4 or 7=>Mathf.SmoothStep(0,1,(float)(180-(nav.Link==4 ? nav.Offset : nav.Way().Road.Length-nav.Offset))/180),
            _=>0
        } : 0;
        if(framing!=cityView){cityView=framing;cameraMoved=true;}
        bool portrait=avatar.EditingFace;
        bool cockpit=FirstPerson && !portrait;
        if (!portrait && !portraitView && cameraMode == cockpit && !cameraMoved && chase.Rush==0 && chase.Bank==0) return;
        if (cameraMode != cockpit)
        {
            avatar.SetFirstPerson(cockpit);
            neon.HandlebarView(cockpit);
            bike.Call(SetFirstPerson, cockpit);
            cameraMode = cockpit;
        }
        portraitView=portrait;
        if(portrait)
        {
            var head=assembly.Transform*avatar.Transform*avatar.HeadPose;
            var focus=head*new Vector3(0,1.486f,-.328f);
            camera.Near=.035f;
            camera.Fov=34;
            camera.Position=focus+head.Basis*new Vector3(.255f,.018f,-.568f);
            camera.Basis=Basis.LookingAt(focus-camera.Position,head.Basis.Y);
            return;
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
        float wide=cityView*(1-zoom)*(1-Mathf.SmoothStep(0,1,Mathf.Abs(azimuth-RearAzimuth)/.55f));
        if(!FirstPerson)
        {
            eye=eye.Lerp(new Vector3(.69f,1.13f-.085f*rush,3.96f),wide);
            target=target.Lerp(new Vector3(.48f,1.43f,-.45f),wide);
        }
        else target.Y+=.21f*cityView;
        if(!FirstPerson && destination?.Link is 11 or 26)
        {
            float panorama=(1-zoom)*(1-side);
            eye=eye.Lerp(new Vector3(1.05f,1.29f,4.52f),panorama);
            target=target.Lerp(new Vector3(.21f,1.46f,-.37f),panorama);
        }
        if(!FirstPerson && destination?.Link==UrbanRoads.Skyline)
        {
            float terrace=(1-zoom)*(1-side);
            eye=eye.Lerp(new Vector3(1.02f,2.1f,4.52f),terrace);
            target=target.Lerp(new Vector3(.21f,1.3f,-.5f),terrace);
        }
        camera.Position = eye + avatar.Position;
        camera.Fov = FirstPerson ? 70 : Mathf.Lerp(Mathf.Lerp(46, 40, side), 36, zoom);
        camera.Fov+=rush*(FirstPerson ? 5 : 6)+(FirstPerson ? 0 : wide*8);
        camera.Basis = Basis.LookingAt(target - eye, Vector3.Up)*new Basis(Vector3.Back,(float)chase.Bank*(1-zoom));
    }
}
