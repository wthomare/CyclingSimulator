using Godot;

// Geometry only. Pose and contact times are supplied by RiderBiomechanics.
internal sealed class RiderBottle
{
    private static Transform3D Dock=>DrinkMotion.Dock;
    private readonly Node3D bottle=new(){Name="Bidon",Transform=Dock};
    internal void Apply(Transform3D pose)=>bottle.Transform=pose;

    internal void Mount(Node3D owner)
    {
        var dark=new StandardMaterial3D {AlbedoColor=new("#132638"),Metallic=.25f,Roughness=.36f};
        var light=new StandardMaterial3D {AlbedoColor=new("#aec6db"),Roughness=.44f};
        var glow=new StandardMaterial3D {AlbedoColor=new("#22dbff"),EmissionEnabled=true,
            Emission=new("#15eaff"),EmissionEnergyMultiplier=.28f};
        var cage=new Node3D {Name="PorteBidon",Transform=Dock};
        owner.AddChild(cage);
        owner.AddChild(bottle);
        // Centred cradle bolted to the inside face of the down tube.
        var carbon=new StandardMaterial3D {AlbedoColor=new("#16222f"),Metallic=.58f,Roughness=.29f};
        var trim=new StandardMaterial3D {AlbedoColor=new("#00a7bb"),Metallic=.42f,Roughness=.28f};
        var bolt=new StandardMaterial3D {AlbedoColor=new("#8a9ba8"),Metallic=.85f,Roughness=.26f};
        Part(cage,new CapsuleMesh { Radius=.009f,Height=.146f,RadialSegments=12 },new(0,-.027f,-.044f),carbon);
        foreach(float height in new[]{-.062f,.002f})
        {
            var fastener=new MeshInstance3D {Mesh=new CylinderMesh {TopRadius=.005f,BottomRadius=.006f,
                Height=.007f,RadialSegments=6,Material=bolt},Rotation=new(Mathf.Pi/2,0,0),
                Position=new(0,height,-.036f)};
            cage.AddChild(fastener);
        }
        foreach(int side in new[]{-1,1})
        {
            Ribbon(side,carbon,false);
            Ribbon(side,trim,true);
        }
        Part(cage,new CylinderMesh {TopRadius=.034f,BottomRadius=.030f,Height=.006f,
            RadialSegments=40},new(0,-.095f,0),carbon);

        void Ribbon(int side,StandardMaterial3D finish,bool stripe)
        {
            using var tool=new SurfaceTool();
            tool.Begin(Mesh.PrimitiveType.Triangles);
            const int count=42;
            for(int i=0;i<=count;i++)
            {
                float t=(float)i/count;
                float phi=side*t*(side==1 ? .78f : 2.85f);
                var radial=new Vector3(Mathf.Sin(phi),0,-Mathf.Cos(phi));
                float height=side==1 ? -.057f-.025f*t : -.027f-.040f*Mathf.SmoothStep(0,.84f,t)+.007f*Mathf.Sin(t*Mathf.Pi);
                float width=.013f-.006f*t;
                if(stripe){ height+=width*.62f; width=.0011f; }
                float taper=Mathf.Sqrt(Mathf.Clamp(1-Mathf.Pow(Mathf.Max(0,t-.91f)/.09f,2),.001f,1));
                for(int j=0;j<10;j++)
                {
                    float angle=Mathf.Tau*j/10;
                    float r=(stripe ? .0408f : .0383f)+Mathf.Cos(angle)*(stripe ? .00055f : .0027f)*taper;
                    tool.AddVertex(radial*r+Vector3.Up*(height+width*Mathf.Sin(angle)*taper));
                    if(i==0) continue;
                    int a=(i-1)*10+j,b=(i-1)*10+(j+1)%10;
                    if(side<0) (a,b)=(b,a);
                    foreach(int k in new[]{a,b,b+10,a,b+10,a+10}) tool.AddIndex(k);
                }
            }
            tool.GenerateNormals();
            finish.CullMode=BaseMaterial3D.CullModeEnum.Disabled;
            cage.AddChild(new MeshInstance3D{Mesh=tool.Commit(),MaterialOverride=finish});
        }
        Section(-.092f,-.084f,.028f,.034f,dark);
        Section(-.084f,.015f,.034f,.035f,light);
        Section(.015f,.045f,.035f,.035f,dark);
        Section(.045f,.066f,.035f,.025f,light);
        Section(.066f,.078f,.025f,.033f,dark);
        Section(.078f,.085f,.033f,.033f,glow);
        Section(.085f,.099f,.033f,.015f,dark);
        Section(.099f,.123f,.009f,.007f,dark);
        Section(-.010f,.015f,.0356f,.0356f,dark);
        Section(-.005f,0,.036f,.036f,glow);
        void Section(float bottom,float top,float r1,float r2,Material finish)=>
            Part(bottle,new CylinderMesh{BottomRadius=r1,TopRadius=r2,Height=top-bottom,
                RadialSegments=24,Rings=1},new(0,(bottom+top)*.5f,0),finish);
    }

    private static void Part(Node3D parent,PrimitiveMesh mesh,Vector3 position,Material finish)
    {
        mesh.Material=finish;
        parent.AddChild(new MeshInstance3D{Mesh=mesh,Position=position,
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off});
    }

}
