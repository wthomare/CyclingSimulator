using Godot;

internal partial class Neopolis
{
    private static readonly Color Honey=new(1,.54f,.175f), Jade=new(.055f,.98f,.84f);
    private readonly Node3D[] gondolas=new Node3D[2];
    private readonly Node3D dial=new(){Name="Helios"};
    private const float Span=36;

    private static void Strut(List<Piece> list,Vector3 a,Vector3 b,float w,float h,Color ink)
    {
        var axis=(b-a).Normalized();
        var up=Math.Abs(axis.Y)>.98f ? Vector3.Back : Vector3.Up;
        Box(list,new(Basis.LookingAt(axis,up),(a+b)*.5f),Vector3.Zero,new(w,h,a.DistanceTo(b)+.025f),ink);
    }

    private Node3D Landmark(string name,int s,List<Piece> parts,float range)
    {
        var node=new Node3D{Name=name,Transform=Frame(s)};
        var structure=Batch(new BoxMesh(),transit,parts);
        structure.VisibilityRangeEnd=range;
        node.AddChild(structure);
        AddChild(node);
        return node;
    }

    private void Pier()
    {
        List<Piece> quay=[];
        var unit=Transform3D.Identity;
        // The quay faces the promenade. Both cabins run on the same parabolic sag profile.
        var line=unit.TranslatedLocal(new(9.4f,0,0)).RotatedLocal(Vector3.Up,.43f);
        foreach(float x in new[]{0f,Span})
        {
            var end=line.TranslatedLocal(new(x,0,0));
            Box(quay,end,new(0,-8,0),new(4.5f,16,8),Steel);
            Box(quay,end,new(0,.1f,0),new(5,.25f,8.4f),Steel);
            Box(quay,end,new(0,.08f,0),new(5.06f,.055f,8.46f),Honey);
            Box(quay,end,new(0,4.76f,0),new(5.2f,.43f,8.7f),Steel);
            for(int j=-1;j<=1;j++)
                Box(quay,end,new(0,4.53f,j*3.1f),new(4.44f,.046f,.092f),new(.86f,.52f,.26f));
            foreach(int rim in new[]{-1,1})
                Box(quay,end,new(2.6f*rim,4.58f,0),new(.07f,.056f,8.7f),Honey);
            Box(quay,end,new(0,.35f,0),new(4.99f,.25f,8.35f),Steel);
            // Raised boarding strips sit alongside both cabins, outside their swept width.
            for(int step=0;step<4;step++)
                Box(quay,end,new((x==0 ? 1 : -1)*(.35f*step-1.65f),.565f+.17f*step,0),
                    new(.36f,.18f,1.12f),Steel);
            Box(quay,end,new(x==0 ? .86f : -.86f,.81f,0),new(2.57f,.67f,1.12f),Steel);
            for(int j=-7;j<=7;j++)
            {
                float y=5.1f+.022f*j*j;
                Box(quay,end,new(0,(4.9f+y)/2,j*.57f),new(4.99f,y-4.9f,.19f),Steel);
                Box(quay,end,new(0,y,j*.57f),new(5.07f,.06f,.21f),j%3==0 ? Honey : new(.44f,.14f,.043f));
            }
            foreach(int side in new[]{-1,1})
            {
                Box(quay,end,new(0,2.4f,side*3.86f),new(4.65f,4.6f,.2f),new(.36f,.12f,.03f));
                for(int j=-3;j<=3;j++)
                    Box(quay,end,new(j*.74f,2.4f,side*3.86f),new(.09f,4.6f,.32f),Steel);
                Box(quay,end,new(0,.68f,side*3.66f),new(5,.92f,.27f),Steel);
            }
        }
        // Connect to the waterside walk, keeping furniture out of the boarding area.
        Box(quay,unit,new(6.6f,.19f,3.8f),new(4.05f,.56f,17.4f),Steel);
        Box(quay,unit,new(4.56f,.29f,3.8f),new(.055f,.057f,17.4f),Amber);
        for(int i=0;i<5;i++)
            Box(quay,unit,new(6.6f,.36f-.105f*i,12.68f+i*.36f),new(4.05f,.21f,.37f),Steel);
        Box(quay,unit,new(6.61f,-.2f,19),new(4.1f,.29f,9.6f),Steel);
        for(int i=-1;i<6;i++)
        {
            float z=i*4;
            Box(quay,unit,new(6.66f,-7,z),new(1.47f,13.7f,1.3f),Steel);
            Box(quay,unit,new(6.65f,-.45f,z),new(4,.57f,1.24f),Steel);
        }
        foreach(int side in new[]{-1,1})
        {
            float x=6.6f+side*1.95f;
            for(int i=-4;i<=12;i++)
            {
                if(side>0 && i<6) continue;
                Box(quay,unit,new(x,.97f,i),new(.06f,1,.06f),Steel);
                Box(quay,unit,new(x,1.47f,i),new(.085f,.078f,1.02f),Steel);
                Box(quay,unit,new(x,1.42f,i),new(.03f,.025f,1.02f),new(.59f,.26f,.08f));
            }
        }
        for(int j=0;j<3;j++)
        {
            float z=6.8f+2.17f*j;
            Box(quay,unit,new(7.98f,.77f,z),new(.93f,.6f,2.06f),Steel);
            for(int k=-1;k<=1;k++)
                plants.Add(new(Frame(-103).TranslatedLocal(new(7.98f,1.07f,z+k*.65f)),
                    j==1 ? new(.45f,.069f,.016f) : new(.044f,.19f,.095f)));
        }
        Box(quay,unit,new(6.42f,1.81f,5.43f),new(.2f,2.8f,.17f),Steel);
        Box(quay,unit,new(6.42f,2.78f,5.43f),new(2.36f,1.08f,.23f),Steel);
        Box(quay,unit,new(6.42f,3.29f,5.43f),new(2.36f,.04f,.27f),Amber);
        Box(quay,unit,new(6.6f,-.2f,13.16f),new(4.05f,.29f,2.4f),Steel);
        var pier=Landmark("EmberQuay",-103,quay,250);
        pier.AddChild(new Label3D{Text="01   /   RIVE  EST\n↗   EXPRESS",Font=RideStyle.Digits,
            FontSize=56,PixelSize=.0046f,OutlineSize=0,Modulate=new(1,.68f,.36f),Layers=CityWeather.Skyline,
            Position=new(6.42f,2.78f,5.56f),VisibilityRangeEnd=66});
        var cable=new Node3D{Name="SkyLine",Transform=line};
        pier.AddChild(cable);
        pier.AddChild(new Label3D{Text="Q U A I   /   01",Font=RideStyle.Digits,FontSize=80,
            PixelSize=.006f,OutlineSize=0,Modulate=Honey*1.6f,Layers=CityWeather.Skyline,
            Transform=line.TranslatedLocal(new(-2.66f,4.97f,0)).RotatedLocal(Vector3.Up,-Mathf.Pi/2),
            VisibilityRangeEnd=105});
        List<Piece> wires=[],cab=[];
        Box(cab,unit,new(0,-.55f,0),new(.16f,1.15f,.14f),Steel);
        Box(cab,unit,new(0,-1.15f,0),new(2.7f,.29f,2.02f),Steel);
        Box(cab,unit,new(0,-1.32f,0),new(2.67f,.06f,2.01f),Honey);
        Box(cab,unit,new(0,-2.06f,0),new(2.48f,1.45f,1.86f),new(.11f,.32f,.48f));
        Box(cab,unit,new(0,-2.99f,0),new(2.64f,.45f,2),new(.6f,.041f,.018f));
        Box(cab,unit,new(0,-3.22f,0),new(2.48f,.07f,1.9f),Honey);
        for(int i=0;i<2;i++)
        {
            float side=i*2-1;
            for(int j=-1;j<=1;j++)
                Box(cab,unit,new(j*1.21f,-2.06f,side*.94f),new(.09f,1.5f,.09f),Steel);
            for(int j=0;j<24;j++)
                Strut(wires,Carrier(j/24f,side),Carrier((j+1)/24f,side),.068f,.068f,Steel);
        }
        cable.AddChild(Batch(new BoxMesh(),transit,wires));
        for(int i=0;i<2;i++)
        {
            var pod=Batch(new BoxMesh(),transit,cab);
            pod.Name="Cabin"+i;
            pod.VisibilityRangeEnd=185;
            cable.AddChild(pod);
            gondolas[i]=pod;
        }
    }

    private static Vector3 Carrier(float t,float side)=>new(Span*t,4.43f-2.9f*t*(1-t),side*1.72f);

    private void AnimateDistricts()
    {
        float t=.5f+.5f*(float)Math.Sin(clock*.31);
        gondolas[0].Position=Carrier(t,-1);
        gondolas[1].Position=Carrier(1-t,1);
        dial.Rotation=new(0,0,(float)(clock*.095%Math.Tau));
    }

    private void Lagoon()
    {
        List<Piece> ribs=[];
        // Successive ribs fold towards the water, with a continuous crest.
        Vector3 last=default;
        for(int j=-7;j<=7;j++)
        {
            float wave=Mathf.Sin(j*.35f);
            Vector3 Curve(int i)
            {
                float a=i*Mathf.Pi/32;
                float arch=Mathf.Sin(a);
                return new(8.7f*Mathf.Cos(a)+wave*arch*3.1f,
                    -1+arch*(12.5f+2.6f*Mathf.Cos(.41f*j)),j*3.25f+arch*wave*3.2f);
            }
            for(int i=0;i<32;i++)
            {
                var a=Curve(i);
                var b=Curve(i+1);
                Strut(ribs,a,b,.44f,.56f,Steel);
                var edge=Vector3.Back*.315f;
                Strut(ribs,a+edge,b+edge,.072f,.076f,j%4==0 ? Honey : Jade);
            }
            var crest=Curve(16);
            if(j>-7) Strut(ribs,last,crest,.45f,.41f,Steel);
            last=crest;
            foreach(int side in new[]{-1,1})
            {
                var foot=Transform3D.Identity.TranslatedLocal(new(8.7f*side,-6,j*3.25f));
                Box(ribs,foot,Vector3.Zero,new(1.05f,15,1.48f),Steel);
                Box(ribs,foot,new(0,7.26f,0),new(1.1f,.095f,1.52f),Jade);
            }
        }
        Landmark("Lagoon",352,ribs,305);
    }

    private void Observatory()
    {
        List<Piece> wings=[],wheel=[];
        var unit=Transform3D.Identity;
        for(int i=-1;i<=1;i+=2)
        {
            for(int j=0;j<=16;j++)
            {
                float h=12+24*Mathf.Pow(1-j/17f,2);
                var fin=unit.TranslatedLocal(new(i*(8.1f+j*.52f),-12,j*.79f))
                    .RotatedLocal(Vector3.Back,-i*(.25f+j*.016f));
                Box(wings,fin,new(0,(h+12)*.5f,0),new(.56f,h+12,1.11f),Steel);
                Box(wings,fin,new(0,h+12,.56f),new(.52f,.18f,1.24f),Honey);
                Box(wings,fin,new(0,h+8,.59f),new(.091f,8,.073f),Honey);
            }
            Strut(wings,new(7.7f*i,-11,0),new(8*i,14,0),1.3f,1.45f,Steel);
            Strut(wings,new(8*i,14,0),new(5.8f*i,14,0),.74f,.85f,Honey);
        }
        var gate=Landmark("Solstice",565,wings,390);
        dial.Position=new(0,14,0);
        gate.AddChild(dial);
        for(int i=0;i<96;i++)
        {
            var ray=unit.RotatedLocal(Vector3.Back,i*Mathf.Tau/96);
            Box(wheel,ray,new(0,6,0),new(.41f,.59f,.61f),Steel);
            Box(wheel,ray,new(0,6,.32f),new(.405f,.086f,.08f),Honey);
            Box(wheel,ray,new(0,5.7f,.32f),new(.082f,i%8==0 ? 1.53f : .45f,.15f),Honey);
            Box(wheel,ray,new(0,3.54f,0),new(.25f,.095f,.125f),Honey);
            if(i%16==0) Box(wheel,ray,new(0,4.6f,0),new(.12f,2.2f,.17f),Steel);
        }
        // A slatted sun and a tilted meridian on the rotating dial.
        for(int i=-10;i<=10;i++)
        {
            float v=i*.155f;
            float chord=2*Mathf.Sqrt(2.76f-v*v);
            Box(wheel,unit,new(0,v,0),new(chord,.107f,.14f),
                new(1,.35f+.022f*i,.063f+.005f*i));
        }
        var orbit=unit.RotatedLocal(Vector3.Back,.63f);
        Vector3 Point(float a)=>orbit*new Vector3(3.54f*Mathf.Cos(a),1.53f*Mathf.Sin(a),1.83f*Mathf.Sin(a));
        for(int i=0;i<64;i++)
            Strut(wheel,Point(i*Mathf.Tau/64),Point((i+1)*Mathf.Tau/64),.062f,.062f,Honey);
        dial.AddChild(Batch(new BoxMesh(),transit,wheel));
    }
}
