using Godot;

// Only consumes the displayed motion and telemetry. No connection to a trainer or the session timer.
internal sealed class NightBike
{
    private readonly ShaderMaterial trail=new(), sparks=new();
    private readonly StandardMaterial3D rim=new() { ShadingMode=BaseMaterial3D.ShadingModeEnum.Unshaded };
    private readonly bool fullHdr=RenderingServer.GetCurrentRenderingMethod()=="forward_plus";
    private readonly List<StandardMaterial3D> strips=[];
    private MultiMeshInstance3D ribbons=null!, particles=null!;
    private float speed,effort,boost,wind;
    public bool Detailed {get;set;}=true;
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

    public void Fit(Node3D assembly)
    {
        SetRimEnergy();
        var kit=new ShaderMaterial {Shader=GD.Load<Shader>("res://rider/race.gdshader")};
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
                        break;
                    case "Race cut":
                        kit.SetShaderParameter("number_plate",mat.AlbedoTexture);
                        part.SetSurfaceOverrideMaterial(i,kit);
                        break;
                    case "Ceramic pearl helmet":
                        mat.AlbedoColor=new("#47556a");
                        mat.Roughness=.38f;
                        break;
                    case "lacquer":
                        mat.AlbedoColor=new("#13769b");
                        mat.Roughness=.23f;
                        break;
                }
            }
            if(part.Name.ToString() is "FrontWheel" or "RearWheel")
                foreach(int sign in new[]{-1,1})
                    part.AddChild(new MeshInstance3D {Mesh=ring,Position=new(.016f*sign,0,0),Rotation=new(0,0,Mathf.Pi/2),
                        CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
        }
        ribbons=Stream(assembly,"WheelTrails",trail,2);
        particles=Stream(assembly,"Airflow",sparks,72);
        sparks.SetShaderParameter("particles",true);
    }
    private static MultiMeshInstance3D Stream(Node3D parent,string name,ShaderMaterial effect,int count)
    {
        effect.Shader=GD.Load<Shader>("res://wake.gdshader");
        var mesh=new MultiMesh {TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
            Mesh=new QuadMesh { Material=effect },InstanceCount=count};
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
    private void SetRimEnergy()
    {
        // The larger dynamic range of Forward+ would saturate both wheels with the Mobile palette.
        rim.AlbedoColor=fullHdr ? new(.045f,1.25f+Power*.22f,1.65f+Power*.36f) :
            new(.045f,2.4f+Power,4+Power*2);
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
        }
        ribbons.Visible=motion>0 && !cockpit;
        particles.Visible=Detailed && motion>0 && (wind>.005f || boost>.005f);
        if(ribbons.Visible)
        {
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
