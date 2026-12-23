using Godot;

// Only consumes the displayed motion and telemetry. No connection to a trainer or the session timer.
internal sealed class NightBike
{
    private readonly ShaderMaterial trail=new(), sparks=new();
    private readonly ShaderMaterial rim=new(),coat=new();
    private readonly bool fullHdr=RenderingServer.GetCurrentRenderingMethod()=="forward_plus";
    private readonly List<StandardMaterial3D> strips=[];
    private readonly List<OmniLight3D> bounce=[];
    private MultiMeshInstance3D ribbons=null!, particles=null!;
    private readonly ShaderMaterial kit=new();
    internal ShaderMaterial Kit=>kit;
    private readonly ShaderMaterial faceFinish=new();
    private float perspiration,wetKit,mouthFree=1;

    internal void RiderFinish(PelotonRider avatar,float rain,float seconds)
    {
        float hot=Mathf.SmoothStep(0,1,avatar.Effort*.77f+avatar.Fatigue*.46f);
        perspiration=Mathf.MoveToward(perspiration,hot,seconds*(hot>perspiration ? .058f : .012f));
        wetKit=Mathf.MoveToward(wetKit,rain,seconds*(rain>wetKit ? .38f : .038f));
        var finish=new Vector2(perspiration,wetKit);
        kit.SetShaderParameter("moisture",finish);
        faceFinish.SetShaderParameter("moisture",finish);
        faceFinish.SetShaderParameter("skull",avatar.HeadPose);
        mouthFree=Mathf.MoveToward(mouthFree,avatar.Drinking ? 0 : 1,seconds*3);
        var expression=avatar.Expression;
        expression.Y*=mouthFree;
        var motion=avatar.Secondary;
        expression.Y*=1-motion.Y;
        faceFinish.SetShaderParameter("expression",expression);
        faceFinish.SetShaderParameter("secondary",motion);
        kit.SetShaderParameter("secondary",motion);
    }
    private readonly HashSet<StandardMaterial3D> threads=[];
    private Color? rimHue;
    private float speed,effort,boost,wind;
    public bool Detailed
    {
        get;
        set
        {
            field=value;
            foreach(var light in bounce) light.Visible=value;
        }
    }=true;
    public float Power {get;private set;}

    public static void Portals(ArrayMesh mesh)
    {
        for(int i=0;i<mesh.GetSurfaceCount();i++)
        {
            if(mesh.SurfaceGetMaterial(i) is not StandardMaterial3D mat) continue;
            mat.AlbedoColor=new("#142339");
            string id=mesh.SurfaceGetName(i);
            if(id is not ("light" or "inside")) continue;
            mat.EmissionEnabled=true;
            mat.Emission=new(id=="light" ? "#ff8634" : "#13cfff");
            mat.EmissionEnergyMultiplier=id=="light" ? 4.5f : 2.8f;
        }
    }

    internal void HandlebarView(bool enabled)=>kit.SetShaderParameter("handlebar_view",enabled);

    public void Fit(Node3D assembly)
    {
        rim.Shader=GD.Load<Shader>("res://bike/turbine.gdshader");
        coat.Shader=GD.Load<Shader>("res://bike/coat.gdshader");
        SetRimEnergy();
        faceFinish.Shader=GD.Load<Shader>("res://rider/complexion.gdshader");
        kit.Shader=GD.Load<Shader>("res://rider/race.gdshader");
        var dermis=GD.Load<Texture2D>("res://rider/dermis.png");
        kit.SetShaderParameter("dermis",dermis);
        faceFinish.SetShaderParameter("dermis",dermis);
        const float lateral=.016f;
        var ring=new TorusMesh {InnerRadius=.293f,OuterRadius=.309f,Rings=96,RingSegments=8,Material=rim};
        foreach(var part in assembly.FindChildren("*","MeshInstance3D",true,false).Cast<MeshInstance3D>())
        {
            part.Layers=RiderLighting.SubjectLayer;
            for(int i=0;i<part.Mesh.GetSurfaceCount();i++)
            {
                if(part.GetActiveMaterial(i) is not StandardMaterial3D mat) continue;
                switch(mat.ResourceName)
                {
                    case "light" or "Reflective glacier filament" or "Indigo bonded seam" or "Tail reflector amber" or "red":
                        mat.EmissionEnabled=true;
                        mat.Emission=new(mat.ResourceName is "red" or "Tail reflector amber" ? "#ff6009" : "#14dfff");
                        mat.EmissionEnergyMultiplier=mat.ResourceName=="Indigo bonded seam" ? 2.2f : 4.3f;
                        if(mat.ResourceName=="light" && !strips.Contains(mat)) strips.Add(mat);
                        if(mat.ResourceName is "Reflective glacier filament" or "Indigo bonded seam") threads.Add(mat);
                        break;
                    case "Race cut":
                        kit.SetShaderParameter("number_plate",mat.AlbedoTexture);
                        part.SetSurfaceOverrideMaterial(i,kit);
                        break;
                    case "Portrait / Bronze skin":
                        faceFinish.SetShaderParameter("portrait",mat.AlbedoTexture);
                        faceFinish.SetShaderParameter("base_tone",mat.AlbedoColor);
                        part.SetSurfaceOverrideMaterial(i,faceFinish);
                        break;
                    case "Curved panoramic shield":
                        var lens=new ShaderMaterial { Shader=GD.Load<Shader>("res://rider/shield.gdshader") };
                        lens.SetShaderParameter("coating",mat.AlbedoTexture);
                        part.SetSurfaceOverrideMaterial(i,lens);
                        break;
                    case "Glove / woven back":
                        var glove=(StandardMaterial3D)mat.Duplicate();
                        glove.Roughness=.6f;
                        glove.RimEnabled=true;
                        glove.Rim=.17f;
                        part.SetSurfaceOverrideMaterial(i,glove);
                        break;
                    case "Ceramic pearl helmet":
                        mat=(StandardMaterial3D)mat.Duplicate();
                        part.SetSurfaceOverrideMaterial(i,mat);
                        mat.AlbedoColor=new("#2b4157");
                        mat.Roughness=.30f;
                        mat.ClearcoatEnabled=true;
                        mat.Clearcoat=.6f;
                        mat.ClearcoatRoughness=.14f;
                        break;
                    case "lacquer":
                        part.SetSurfaceOverrideMaterial(i,coat);
                        break;
                    case "carbon" or "Exposed carbon shoe sole":
                        mat.ClearcoatEnabled=true;
                        mat.Clearcoat=.72f;
                        mat.ClearcoatRoughness=.24f;
                        break;
                    case "alloy" or "Anodised titanium":
                        mat.Metallic=.9f;
                        mat.Roughness=.24f;
                        break;
                }
            }
            if(part.Name.ToString() is "FrontWheel" or "RearWheel")
            {
                // A short throw onto the chain, shoes and fork. No extra shadow maps.
                var fill=new OmniLight3D { Name=part.Name+"Bounce", OmniRange=.78f,
                    Position=assembly.ToLocal(part.GlobalPosition)+Vector3.Up*.14f,
                    LightCullMask=RiderLighting.SubjectLayer, LightColor=new("#1ee0ff"),
                    LightEnergy=.53f, LightSpecular=.37f };
                assembly.AddChild(fill);
                bounce.Add(fill);
                foreach(int sign in new[]{-1,1})
                    part.AddChild(new MeshInstance3D {Mesh=ring,Position=new(lateral*sign,0,0),Rotation=new(0,0,Mathf.Pi/2),
                        CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
            }
        }
        var rear=(Node3D)assembly.FindChild("RearWheel",true,false);
        var hub=assembly.ToLocal(rear.GlobalPosition);
        var rail=new Vector2((ring.InnerRadius+ring.OuterRadius)*.5f,lateral);
        ribbons=Stream(assembly,"WheelTrails",trail,4,hub,rail,31);
        particles=Stream(assembly,"Airflow",sparks,72,hub,rail);
        sparks.SetShaderParameter("particles",true);
    }
    private static MultiMeshInstance3D Stream(Node3D parent,string name,ShaderMaterial effect,int count,
        Vector3 hub,Vector2 rail,int cuts=0)
    {
        effect.Shader=GD.Load<Shader>("res://wake.gdshader");
        effect.SetShaderParameter("hub",hub);
        effect.SetShaderParameter("rail",rail);
        var mesh=new MultiMesh {TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
            Mesh=new QuadMesh { Material=effect,SubdivideDepth=cuts },InstanceCount=count};
        for(int i=0;i<count;i++) mesh.SetInstanceTransform(i,Transform3D.Identity);
        var group=new MultiMeshInstance3D {Name=name,Multimesh=mesh,Visible=false,CustomAabb=new Aabb(-4,-1,-14,8,5,20),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off};
        parent.AddChild(group);
        return group;
    }

    public void Observe(bool riding,double metresPerSecond,double watts,double grade)
    {
        var next=riding ? (float)metresPerSecond : 0;
        if(next>speed) boost=Math.Max(boost,Mathf.Clamp((next-speed)*1.3f,0,1));
        speed=next;
        wind=Mathf.SmoothStep(7,15,speed)*Mathf.SmoothStep(0,4,(float)-grade);
        effort=riding ? Mathf.Clamp((float)watts/400,0,1) : 0;
        if(!riding) boost=0;
    }
    internal static readonly (string Name,Color Base,Color Glow)[] Palettes=[
        ("Glacier",new("#425c71"),new("#1ee0ff")),
        ("Solaire",new("#ee3e14"),new("#ff9b31")),
        ("Ion",new("#9a40ed"),new("#ff54e1")),
        ("Boréale",new("#0c967e"),new("#51ffb3")),
        ("Lunaire",new("#dadff7"),new("#b6caff")),
        ("Acide",new("#95d425"),new("#ddff32"))
    ];
    public void Paint(int jersey,int frame)
    {
        static Vector3 Rgb(Color c)=>new(c.R,c.G,c.B);
        var fabric=Palettes[jersey];
        kit.SetShaderParameter("steel",Rgb(fabric.Base.SrgbToLinear()));
        kit.SetShaderParameter("aqua",Rgb(fabric.Glow.SrgbToLinear()));
        foreach(var mat in threads) mat.Emission=fabric.Glow;
        var bike=Palettes[frame];
        coat.SetShaderParameter("lacquer",frame==0 ? new Color("#13769b") : bike.Base);
        foreach(var mat in strips) mat.Emission=bike.Glow;
        foreach(var light in bounce) light.LightColor=bike.Glow;
        rimHue=frame==0 ? null : bike.Glow.SrgbToLinear();
        trail.SetShaderParameter("tracer",rimHue is {} hue ? Rgb(hue)*1.8f : new Vector3(.01f,.78f,1.8f));
        SetRimEnergy();
    }
    private void SetRimEnergy()
    {
        // The larger dynamic range of Forward+ would saturate both wheels with the Mobile palette.
        var color=rimHue ?? new Color("#1ee0ff").SrgbToLinear();
        rim.SetShaderParameter("flux",new Vector3(color.R,color.G,color.B)*(fullHdr ? 2.45f : 4.8f));
        rim.SetShaderParameter("energy",Power);
    }

    public void Animate(double dt,double metres,bool cockpit)
    {
        float motion=Mathf.SmoothStep(.4f,10,speed);
        boost=Mathf.MoveToward(boost,0,(float)dt*1.3f);
        if(Power!=effort)
        {
            Power=Mathf.MoveToward(Power,effort,(float)dt*1.1f);
            SetRimEnergy();
            foreach(var m in strips) m.EmissionEnergyMultiplier=4.3f+Power*2;
            foreach(var light in bounce) light.LightEnergy=.85f+.64f*Power;
        }
        ribbons.Visible=motion>0 && !cockpit;
        particles.Visible=Detailed && motion>0 && (wind>.005f || boost>.005f);
        if(ribbons.Visible)
        {
            trail.SetShaderParameter("travel",(float)(metres%160));
            trail.SetShaderParameter("motion",motion);
            trail.SetShaderParameter("power",Power);
        }
        if(!particles.Visible) return;
        sparks.SetShaderParameter("travel",(float)(metres%160));
        sparks.SetShaderParameter("motion",motion);
        sparks.SetShaderParameter("acceleration",boost);
        sparks.SetShaderParameter("dive",wind);
    }
}
