using CyclingSimulator.Core;
using Godot;

internal partial class NightStructures
{
    private sealed record Shuttle(MultiMeshInstance3D Model,Vector3 Centre,Vector3 Travel,double Period,double Phase);
    private readonly List<Shuttle> shuttles=[];
    private double transitTime;
    private BoxMesh? glazing;

    internal void AnimateTransit(double delta,Vector3 eye)
    {
        if(!Visible) return;
        transitTime+=delta;
        foreach(var car in shuttles)
        {
            if(eye.DistanceSquaredTo(car.Centre)>345*345) continue;
            // Each half-cycle includes a short stop, then smooth acceleration and braking.
            double phase=(transitTime/car.Period+car.Phase)%1;
            double run=Math.Clamp((Math.Abs(phase*2-1)-.09)/.82,0,1);
            car.Model.Position=car.Centre+car.Travel*(float)Math.Cos(Math.PI*run);
        }
    }

    private void TransitStop(Road road,int start,int bank,int block,bool east)
    {
        var accent=east ? new Color(.035f,.77f,.81f) : new Color(.93f,.25f,.052f);
        bool behind=(block%2==1)==east;
        var shaft=Frame(road,start+(behind ? 104 : 16)).TranslatedLocal(new(-bank*8.6f,0,0));
        Lift(shaft,bank,accent,block);
        // Keep the train above both the shops and the road portals.
        var line=Frame(road,start+(behind ? 16 : 104)).TranslatedLocal(new(0,15,0))
            .RotatedLocal(Vector3.Up,bank*(east ? .19f : .31f));
        Tram(line,accent,block,east);
        Beacon(Frame(road,start+(behind ? 21 : 100)),-bank,east,block);
    }

    private void Lift(Transform3D frame,int bank,Color accent,int block)
    {
        int decks=4+block%3;
        float top=decks*4.5f;
        void Box(float x,float y,float z,float w,float h,float d,Color c)
            =>Panel(frame,new(bank*x,y,z),new(w,h,d),c);
        Box(-4,(top-22)/2,0,5,top+26,6,Carbon);
        Box(0,-11,0,5,22,6,Carbon);
        for(int i=0;i<=decks;i++)
        {
            float y=i*4.5f;
            Box(-3.85f,y,0,6,.47f,7,Carbon);
            Box(-3.85f,y+.24f,0,6.1f,.07f,7.09f,accent);
            foreach(int s in new[]{-1,1})
                for(int k=0;k<4;k++)
                    Box(-5.84f+k*1.27f,y+2,3.04f*s,1.04f,2.65f,.14f,
                        (i+k)%3==0 ? new(.33f,.12f,.033f) : new(.025f,.09f,.14f));
        }
        foreach(int s in new[]{-1,1})
        {
            Box(.15f,top/2+2,2.16f*s,.38f,top+4,.35f,Carbon);
            Box(.36f,top/2+2,2.16f*s,.065f,top+4,.12f,accent);
        }
        Box(.15f,top+4,0,4,.78f,5,Carbon);
        Box(.15f,top+3.54f,0,4,.1f,5,accent);
        Flush(frame.Origin,range:225);
        float centre=top*.5f+1.86f;
        Box(-1.19f,centre,0,.33f,3.36f,3.96f,Carbon);
        foreach(int sign in new[]{-1,1})
        {
            Box(.14f,centre+sign*1.45f,0,3.3f,.39f,3.94f,Carbon);
            Box(.14f,centre+sign*1.32f,0,3.36f,.09f,4,accent);
            Box(.12f,centre-.66f,sign*1.93f,2.87f,.1f,.11f,Carbon);
            Box(.12f,centre+1.12f,sign*1.92f,2.87f,.09f,.12f,new(.9f,.56f,.29f));
            Box(1.61f,centre,sign*1.82f,.16f,2.6f,.2f,Carbon);
            Box(.35f,centre,sign*1.9f,.11f,2.5f,.14f,Carbon);
        }
        // Interior light strips are visible through the glazed shell on three sides.
        for(int i=-4;i<=4;i++)
            Box(-.96f,centre,i*.39f,.08f,2.55f,.15f,i%3==0 ? accent : new(.043f,.088f,.12f));
        Box(1.71f,centre+1.1f,0,.11f,.08f,3.65f,new(.9f,.56f,.29f));
        Box(1.71f,centre,0,.13f,2.5f,.11f,Carbon);
        Box(1.72f,centre-.66f,0,.12f,.085f,3.72f,Carbon);
        var pivot=frame*new Vector3(0,centre,0);
        var cabin=Flush(pivot,range:182);
        cabin.Name="Lift"+shuttles.Count;
        glazing ??=new BoxMesh {
            Size=new(2.84f,2.53f,3.71f),
            Material=new StandardMaterial3D {
                Transparency=BaseMaterial3D.TransparencyEnum.Alpha,
                AlbedoColor=new(.19f,.6f,.74f,.43f),Roughness=.13f,Metallic=.44f,
                EmissionEnabled=true,Emission=new(.045f,.17f,.25f)
            }
        };
        cabin.AddChild(new MeshInstance3D {
            Mesh=glazing,Layers=CityWeather.Skyline,
            Transform=new(frame.Basis,frame.Basis.X*(bank*.21f)),
            CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=177
        });
        shuttles.Add(new(cabin,pivot,Vector3.Up*(top*.5f),15+block,.12*block));
    }

    private void Tram(Transform3D frame,Color accent,int block,bool east)
    {
        void Box(float x,float y,float z,float w,float h,float d,Color c)
            =>Panel(frame,new(x,y,z),new(w,h,d),c);
        Box(0,-.56f,0,116,1.12f,3.9f,Carbon);
        foreach(int s in new[]{-1,1})
        {
            Box(0,-.78f,s*1.98f,116,.085f,.06f,accent);
            Box(0,.08f,s*.9f,116,.16f,.18f,Carbon);
            Box(s*43,-18,0,3,36,3.4f,Carbon);
            Box(s*43,-1.62f,0,28,1.12f,6,Carbon);
            Box(s*43,4.7f,0,27,.56f,6,Carbon);
            Box(s*43,4.36f,0,27,.11f,6.1f,accent);
            for(int j=-4;j<=4;j++)
                Box(s*43+j*3,2,-2.62f,.34f,5,.46f,Carbon);
        }
        Flush(frame.Origin,range:225);

        for(int car=-1;car<=1;car++)
        {
            float x=car*7.85f;
            Box(x,1.68f,0,7.6f,2.68f,2.76f,Carbon);
            Box(x,3.15f,0,7.26f,.3f,2.69f,Carbon);
            Box(x,3.38f,0,4.6f,.22f,1.56f,Carbon);
            if(car!=0) Box(car*3.93f,1.69f,0,.5f,2.14f,2.1f,Carbon);
            foreach(int s in new[]{-1,1})
            {
                Box(x,.75f,s*1.4f,7.56f,.29f,.08f,accent);
                Box(x,2.81f,s*1.4f,7.56f,.068f,.085f,accent);
                for(int k=-3;k<=3;k++)
                {
                    Box(x+k,1.94f,s*1.39f,.85f,1.13f,.06f,
                        (k+car)%3==0 ? new(.29f,.12f,.05f) : new(.72f,.42f,.16f));
                    if(k%2==0) Box(x+k,1.59f,s*1.44f,.42f,.51f,.056f,Carbon);
                }
            }
        }
        foreach(int s in new[]{-1,1})
        {
            Box(s*11.74f,2,0,.21f,1.12f,2.37f,new(.051f,.174f,.22f));
            Box(s*11.74f,1,0,.24f,.15f,2.32f,new(.82f,.84f,.65f));
        }
        var train=Flush(frame.Origin,range:210);
        train.Name="Tram"+shuttles.Count;
        shuttles.Add(new(train,frame.Origin,frame.Basis.X*43,20+block,block*.19+(east ? 0 : .35)));
    }
}
