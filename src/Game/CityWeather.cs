using Godot;

// Reflect the district only. Neither the road nor the rain can sample their own pass.
internal partial class CityWeather : Node3D
{
    internal const uint Skyline=1u<<6;
    internal const uint Substructure=1u<<7;
    private readonly SubViewport mirror=new()
    {
        Name="WetReflection",Size=new(640,360),RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled
    };
    private readonly Camera3D reflected=new()
    {
        CullMask=Skyline,Far=530,Near=.12f,Current=true,
        Environment=new Godot.Environment { BackgroundMode=Godot.Environment.BGMode.Color,
            BackgroundColor=new("#162942") }
    };
    // Independent horizontal mirror. Water and wake geometry never enter the skyline mask.
    private readonly SubViewport canal=new()
    {
        Name="CanalReflection",Size=new(640,360),RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled
    };
    private readonly Camera3D waterfront=new()
    {
        CullMask=Skyline|Substructure,Far=530,Near=.09f,Current=true,
        Environment=new Godot.Environment { BackgroundMode=Godot.Environment.BGMode.Color,
            BackgroundColor=new("#29445a") }
    };
    private Neopolis city=null!;
    private Landscapes regions=null!;
    private readonly ShaderMaterial rain=new(),spray=new();
    private readonly MultiMeshInstance3D plume=new() {Name="TyreSpray"};
    internal float RearAxle {get;set;}
    private readonly MultiMeshInstance3D streaks=new() {Name="DistrictRain"};
    private ShaderMaterial[] roads=[];
    private bool enabled;
    private float coverage;
    private float roadReflection=-1;

    internal void Suspend()
    {
        mirror.RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled;
        canal.RenderTargetUpdateMode=SubViewport.UpdateMode.Disabled;
    }
    internal float RainExposure { get; private set; }

    internal void Setup(ShaderMaterial[] materials,Neopolis district,Landscapes landscapes)
    {
        city=district;
        regions=landscapes;
        AddChild(canal);
        canal.AddChild(waterfront);
        city.Water.SetShaderParameter("harbour",canal.GetTexture());
        roads=materials;
        AddChild(mirror);
        mirror.AddChild(reflected);
        foreach(var road in roads) road.SetShaderParameter("skyline",mirror.GetTexture());
        rain.Shader=GD.Load<Shader>("res://neopolis/rain.gdshader");
        spray.Shader=GD.Load<Shader>("res://neopolis/spray.gdshader");
        Droplets(plume,spray,290);
        Droplets(streaks,rain,3600);
    }

    private void Droplets(MultiMeshInstance3D node,ShaderMaterial surface,int count)
    {
        var drops=new MultiMesh { TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
            Mesh=new QuadMesh(),InstanceCount=count };
        for(int i=0;i<drops.InstanceCount;i++) drops.SetInstanceTransform(i,Transform3D.Identity);
        node.Multimesh=drops;
        node.CustomAabb=new(new(-18,-10,-18),new(36,20,36));
        node.CastShadow=GeometryInstance3D.ShadowCastingSetting.Off;
        node.MaterialOverride=surface;
        node.Visible=false;
        AddChild(node);
    }

    internal void Configure(bool ultra,int tier)
    {
        enabled=ultra;
        streaks.Multimesh.VisibleInstanceCount=tier==0 ? 0 : ultra ? 3600 : 1600;
    }

    internal void Shelter(float value)=>coverage=value;

    internal void Follow(Camera3D camera,Transform3D rider,float weight,float speed,float district,bool alpine)
    {
        float amount=IsVisibleInTree() ? weight*(1-coverage) : 0;
        streaks.Visible=amount>.001f && streaks.Multimesh.VisibleInstanceCount>0;
        RainExposure=streaks.Visible ? amount : 0;
        plume.Visible=streaks.Visible && speed>1;
        if(plume.Visible)
        {
            plume.GlobalTransform=rider.TranslatedLocal(new Vector3(0,.026f,RearAxle));
            spray.SetShaderParameter("speed",Math.Min(speed,20));
            spray.SetShaderParameter("wetness",amount);
        }
        if(streaks.Visible)
        {
            streaks.GlobalPosition=camera.GlobalPosition;
            rain.SetShaderParameter("intensity",amount);
            rain.SetShaderParameter("snow",alpine);
        }
        if(regions.Salt) district=1;
        bool active=enabled && amount>.001f;
        mirror.RenderTargetUpdateMode=active ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        float weightNow=active ? amount : 0;
        if(roadReflection!=weightNow)
        {
            roadReflection=weightNow;
            foreach(var road in roads) road.SetShaderParameter("mirror_weight",weightNow);
        }
        bool afloat=enabled && district>.001f && city.IsVisibleInTree();
        canal.RenderTargetUpdateMode=afloat ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled;
        city.Water.SetShaderParameter("reflection",afloat ? district : 0f);
        if(afloat) Reflect(camera,waterfront,canal,city.ToGlobal(Vector3.Up*(regions.Salt ? regions.WaterHeight : Neopolis.Waterline)),city.GlobalBasis.Y.Normalized());
        if(active) Reflect(camera,reflected,mirror,rider.Origin,rider.Basis.Y.Normalized());
    }

    private static void Reflect(Camera3D camera,Camera3D target,SubViewport buffer,Vector3 point,Vector3 up)
    {
        var view=camera.GlobalTransform;
        var offset=view.Origin-point;
        target.GlobalTransform=new(new Basis(view.Basis.X.Bounce(up),-view.Basis.Y.Bounce(up),
            view.Basis.Z.Bounce(up)),point+offset.Bounce(up));
        target.Fov=camera.Fov;
        var rect=camera.GetViewport().GetVisibleRect().Size;
        if(rect.Y>0)
        {
            var size=new Vector2I(Math.Clamp(Mathf.RoundToInt(360*rect.X/rect.Y),160,1280),360);
            if(buffer.Size!=size) buffer.Size=size;
        }
    }
}
