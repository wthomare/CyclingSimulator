using Godot;

// Instanced meshes, only allocated in the inspection view. All attachment
// points come from the same constrained pose as the textured rider.
internal sealed class AnatomyMesh
{
    private readonly Node3D root=new(){Name="Anatomy"};
    private readonly MultiMesh shafts,round,muscles,tendons;
    private static readonly Color Ivory=new("e6dac2"),Cartilage=new("d8d1c5");
    private int ns,nr;
    internal AnatomyMesh(Node3D owner)
    {
        owner.AddChild(root);
        shafts=Batch("Bones",Profile(false),256,false);
        round=Batch("Joints",new SphereMesh{Radius=1,Height=2,RadialSegments=20,Rings=12},128,false);
        muscles=Batch("Fibres",Profile(true),42,true);
        tendons=Batch("Tendons",new CylinderMesh{TopRadius=.84f,BottomRadius=1,Height=1,RadialSegments=8},48,true);
    }

    private MultiMesh Batch(string name,Mesh mesh,int count,bool fibre)
    {
        var tex=Image.CreateEmpty(128,128,false,Image.Format.Rgb8);
        var random=new Random(14);
        for(int x=0;x<128;x++)
        {
            float strand=(float)random.NextDouble();
            for(int y=0;y<128;y++)
            {
                float v=fibre ? .65f+.29f*strand+.06f*Mathf.Sin(.31f*y+x) : .90f+.1f*(float)random.NextDouble();
                tex.SetPixel(x,y,new Color(v,v,v));
            }
        }
        tex.GenerateMipmaps();
        var material=new StandardMaterial3D { VertexColorUseAsAlbedo=true,
            AlbedoTexture=ImageTexture.CreateFromImage(tex),Roughness=fibre?.51f:.75f,
            CullMode=BaseMaterial3D.CullModeEnum.Disabled };
        var batch=new MultiMesh {TransformFormat=MultiMesh.TransformFormatEnum.Transform3D,
            UseColors=true,Mesh=mesh,InstanceCount=count,VisibleInstanceCount=0};
        root.AddChild(new MultiMeshInstance3D{Name=name,Multimesh=batch,MaterialOverride=material});
        return batch;
    }

    private static ArrayMesh Profile(bool fibre)
    {
        float[] radii=fibre ? [.15f,.44f,.72f,.91f,1,.96f,.86f,.69f,.49f,.31f,.18f]
            : [.16f,1.19f,1.31f,.94f,.82f,.78f,.76f,.82f,1.02f,1.32f,1.16f,.14f];
        using var tool=new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        const int sides=18;
        for(int j=0;j<radii.Length;j++)
        for(int i=0;i<=sides;i++)
        {
            float angle=Mathf.Tau*i/sides;
            float v=(float)j/(radii.Length-1);
            // Concentrate the flared articular surfaces near the ends.
            if(!fibre) v=.5f-.5f*Mathf.Cos(v*Mathf.Pi);
            var radial=new Vector3(Mathf.Cos(angle),0,Mathf.Sin(angle));
            float slope=(radii[Math.Min(j+1,radii.Length-1)]-radii[Math.Max(0,j-1)])*.5f;
            tool.SetNormal((radial-Vector3.Up*slope).Normalized());
            tool.SetUV(new((float)i/sides,v));
            float ridge=fibre ? 1 : 1+.055f*Mathf.Cos(3*angle+v*1.7f);
            var section=radial*new Vector3(1,1,fibre ? .83f : .91f);
            tool.AddVertex(section*(radii[j]*ridge)+Vector3.Up*(v-.5f));
            if(j==0 || i==0) continue;
            int k=j*(sides+1)+i;
            foreach(int index in new[]{k-sides-2,k-sides-1,k,k-sides-2,k,k-1}) tool.AddIndex(index);
        }
        return tool.Commit();
    }

    private static void Segment(MultiMesh mesh,int index,Vector3 a,Vector3 b,float radius,Color color)
    {
        var line=b-a;
        var basis=line.LengthSquared()>1e-10f ? new Basis(new Quaternion(Vector3.Up,line.Normalized())) : Basis.Identity;
        mesh.SetInstanceTransform(index,new(basis*Basis.FromScale(new(radius,line.Length(),radius)),(a+b)*.5f));
        mesh.SetInstanceColor(index,color);
    }

    private void Bone(Vector3 a,Vector3 b,float radius)=>Segment(shafts,ns++,a,b,radius,Ivory);
    private void Ball(Vector3 p,float r)=>Oval(p,Basis.Identity,Vector3.One*r,Cartilage);
    private void Oval(Vector3 p,Basis basis,Vector3 size,Color color)
    {
        round.SetInstanceTransform(nr,new(basis*Basis.FromScale(size),p));
        round.SetInstanceColor(nr++,color);
    }

    internal void Show(bool visible)=>root.Visible=visible;
    internal void Update(RiderBiomechanics rider,bool showMuscles)
    {
        ns=nr=0;
        int nt=0;
        void Tendon(Vector3 a,Vector3 b,float r)=>Segment(tendons,nt++,a,b,r,new("dfc8b3"));
        var t=rider.Torso;
        var hip=t.Pelvis*new Vector3(0,1.005f,.148f);
        var collar=t.Chest*new Vector3(0,1.346f,-.224f);
        var skull=t.Head*new Vector3(0,1.452f,-.26f);
        Vector3 last=hip;
        void Spine(Vector3 end,int count,float r)
        {
            var start=last;
            for(int j=1;j<=count;j++)
            {
                var next=start.Lerp(end,(float)j/count);
                Bone(last,next,r);
                Ball(next,r*1.14f);
                last=next;
            }
        }
        Spine(t.Pelvis*new Vector3(0,1.076f,.101f),3,.018f);
        Spine(t.Lumbar*new Vector3(0,1.175f,.015f),5,.017f);
        Spine(t.Thoracic*new Vector3(0,1.264f,-.104f),5,.015f);
        Spine(collar,4,.013f);
        Spine(t.Neck*new Vector3(0,1.385f,-.242f),2,.011f);
        Spine(t.CervicalMid*new Vector3(0,1.423f,-.253f),2,.011f);
        Spine(skull,3,.011f);
        var head=t.Head;
        Oval(head*new Vector3(0,1.499f,-.264f),head.Basis,new(.079f,.092f,.094f),Ivory);
        Oval(head*new Vector3(0,1.451f,-.319f),head.Basis,new(.061f,.048f,.059f),Ivory);
        for(int i=0;i<2;i++)
        {
            int s=2*i-1;
            var arm=rider.Arm(i);
            var leg=rider.Leg(i);
            var shoulder=arm.Hinge*new Vector3(s*.18f,1.306f,-.239f);
            var elbow=arm.Hinge*new Vector3(s*.218f,1.055f,-.182f);
            var wrist=arm.Hand.Palm*RiderLimbs.Wrist(s);
            var sternum=arm.Clavicle*RiderLimbs.Sternum(s);
            var blade=arm.Scapula*new Vector3(s*.08f,1.313f,-.131f);
            var tip=arm.Scapula*new Vector3(s*.104f,1.246f,-.102f);
            Bone(sternum,shoulder,.011f); Bone(shoulder,blade,.013f);
            Bone(blade,tip,.014f); Bone(tip,shoulder,.01f);
            Ball(shoulder,.028f); Bone(shoulder,elbow,.017f); Ball(elbow,.02f);
            var ulna=arm.Forearm.Basis.X*.011f;
            var radius=arm.Cuff.Basis.X*.011f;
            Bone(elbow+ulna,wrist+radius,.009f); Bone(elbow-ulna,wrist-radius,.008f);
            for(int row=0;row<2;row++)
            for(int col=0;col<4;col++)
            {
                var carpal=wrist+arm.Hand.Palm.Basis*new Vector3(s*(col-1.5f)*.010f,-row*.005f,-row*.011f);
                Oval(carpal,arm.Hand.Palm.Basis,new(.006f,.009f,.007f),Ivory);
            }
            for(int finger=0;finger<5;finger++)
            {
                var previous=wrist+arm.Hand.Palm.Basis*new Vector3((finger==4 ? -.018f : (finger-1.5f)*.009f)*s,-.004f,-.009f);
                var cord=rider.Dynamics.Fibres[32+5*i+finger].End;
                for(int joint=0;joint<4;joint++)
                {
                    var p=HandAnatomy.Joint(arm.Hand,s,finger,joint,i==1 ? rider.Support.Reach : 0);
                    float r=(finger==4 ? .0053f : .0046f)-joint*.00052f;
                    if(finger!=4 || joint>0) Bone(previous,p,r);
                    if(joint<3) Ball(p,r*1.25f);
                    var insertion=p.Lerp(arm.Hand.Palm*RiderLimbs.Hood(s),.29f);
                    if(showMuscles) Tendon(cord,insertion,.00165f);
                    cord=insertion;
                    previous=p;
                }
            }
            var eye=head*new Vector3(s*.032f,1.485f,-.35f);
            Oval(eye,head.Basis,new(.021f,.02f,.017f),new("253548"));
            Bone(head*new Vector3(s*.055f,1.47f,-.286f),head*new Vector3(s*.028f,1.418f,-.348f),.012f);
            for(int j=0;j<9;j++)
            {
                float v=j/8f;
                float width=.095f+.041f*Mathf.Sin(v*2.9f);
                var origin=t.Chest*new Vector3(0,1.317f-.137f*v,-.209f+.18f*v);
                var outer=t.Chest*new Vector3(s*width,1.259f-.13f*v,-.248f+.152f*v);
                var end=t.Chest*new Vector3(0,1.214f-.101f*v,-.29f+.126f*v);
                Bone(origin,outer,.005f); Bone(outer,end,.005f);
            }
            var wing=t.Pelvis*new Vector3(s*.088f,1.061f,.153f);
            Oval(wing,t.Pelvis.Basis,new(.047f,.067f,.054f),Ivory);
            Bone(hip,leg.Hip,.024f); Bone(wing,leg.Hip,.018f); Ball(leg.Hip,.028f);
            Bone(leg.Hip,leg.Knee,.023f); var femur=new Basis(leg.Thigh);
            for(int condyle=-1;condyle<=1;condyle+=2)
                Oval(leg.Knee+femur.X*(.016f*condyle),femur,new(.019f,.025f,.024f),Cartilage);
            var patella=leg.Knee+((leg.Knee-leg.Hip).Normalized()+(leg.Knee-leg.Ankle).Normalized()).Normalized()*.034f;
            Oval(patella,femur,new(.019f,.022f,.011f),Ivory);
            if(showMuscles) Tendon(patella,leg.Knee.Lerp(leg.Ankle,.13f)-femur.Z*.019f,.006f);
            Bone(leg.Knee,leg.Ankle,.016f);
            Bone(leg.Knee+Vector3.Right*s*.021f,leg.Ankle+Vector3.Right*s*.019f,.007f);
            Ball(leg.Ankle,.019f);
            for(int k=-2;k<=2;k++)
            {
                var toe=leg.Pedal+new Vector3(.014f*k,.02f,-.057f);
                Bone(leg.Ankle,toe,.006f);
            }
        }
        tendons.VisibleInstanceCount=nt;
        shafts.VisibleInstanceCount=ns;
        round.VisibleInstanceCount=nr;
        var fibres=rider.Dynamics.Fibres;
        muscles.VisibleInstanceCount=showMuscles ? fibres.Length : 0;
        if(showMuscles) for(int j=0;j<fibres.Length;j++)
        {
            var f=fibres[j];
            Segment(muscles,j,f.Start,f.End,f.Radius,new Color("752c31").Lerp(new Color("c86554"),f.Tension));
        }
    }
}
