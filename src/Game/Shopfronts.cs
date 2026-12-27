using CyclingSimulator.Core;
using Godot;

internal partial class NightStructures
{
    // One instanced group per block. The fine detail stops well before the skyline.
    private readonly List<(Transform3D Pose,Color Tint)> foliage=[],lanterns=[];
    private ArrayMesh? herbs;
    private SphereMesh? lantern;
    private void FlushShops(Vector3 origin)
    {
        Flush(origin,range:225);
        FlushDisplays(origin);
        if(foliage.Count>0)
        {
            if(herbs==null)
            {
                herbs=CanalGarden.Grow(true);
                herbs.SurfaceSetMaterial(0,new ShaderMaterial{Shader=GD.Load<Shader>("res://neopolis/canopy.gdshader")});
            }
            pieces.AddRange(foliage);
            foliage.Clear();
            Flush(origin,herbs,118);
        }
        if(lanterns.Count>0)
        {
            lantern ??=new SphereMesh{RadialSegments=12,Rings=8,
                Material=new ShaderMaterial{Shader=GD.Load<Shader>("res://neopolis/lantern.gdshader")}};
            pieces.AddRange(lanterns);
            lanterns.Clear();
            Flush(origin,lantern,162);
        }
    }

    private void HallEntrance(Transform3D frame,int direction)
    {
        var face=frame.TranslatedLocal(new(0,0,direction*4.6f))
            .RotatedLocal(Vector3.Up,direction<0 ? Mathf.Pi : 0);
        foreach(int side in new[]{-1,1})
        {
            for(int j=0;j<7;j++)
            {
                float x=(6.1f+j*1.25f)*side;
                float high=13.8f-.8f*j;
                Panel(face,new(x,high/2,0),new(.56f,high,1.3f),Carbon);
                Panel(face,new(x,high/2,.67f),new(.13f,high,.05f),j%3==0 ? secondary : neon);
            }
            Bar(face*new Vector3(side*6,7,0),face*new Vector3(0,14,0),.34f,Carbon);
            Bar(face*new Vector3(side*6,7,.21f),face*new Vector3(0,14,.21f),.085f,neon);
        }
        var dial=face.TranslatedLocal(new(0,10.4f,.55f));
        Ring(dial,2.38f,0,60,Carbon,.48f);
        Ring(dial,2.44f,0,60,secondary,.097f);
        for(int i=0;i<60;i++)
        {
            var tick=dial.RotatedLocal(Vector3.Back,i*Mathf.Tau/60);
            Panel(tick,new(0,1.94f,0),new(.063f,i%5==0 ? .43f : .115f,.08f),neon);
        }
        // Fixed hands mark the opening hour of the market.
        Bar(dial.Origin,dial*new Vector3(-.84f,.49f,0),.135f,secondary);
        Bar(dial.Origin,dial*new Vector3(1.34f,.78f,0),.085f,secondary);
    }

    private void Panel(Transform3D frame,Vector3 centre,Vector3 size,Color color)
        =>pieces.Add((new(frame.Basis.ScaledLocal(size),frame*centre),color));

    private void Caption(Transform3D frame,string title,float scale)
    {
        foreach(int direction in new[]{-1,1})
            AddChild(new Label3D {
                Text=title,Font=RideStyle.Digits,FontSize=64,PixelSize=scale,
                Layers=CityWeather.Skyline,DoubleSided=false,OutlineSize=0,
                VisibilityRangeEnd=98,Modulate=new(1.48f,1.73f,1.81f),
                Transform=frame.TranslatedLocal(new(0,0,.24f*direction))
                    .RotatedLocal(Vector3.Up,direction<0 ? Mathf.Pi : 0)
            });
    }

    private void ShoppingStreets(Road road,bool east)
    {
        // Stagger the frontages to leave uninterrupted views across the water.
        foreach(int start in new[]{1000,1600,2200,2600})
        {
            int block=(start-1000)/500;
            int bank=(block%2==0)==east ? 1 : -1;
            TransitStop(road,start,bank,block,east);
            for(int i=0;i<16;i++)
            {
                var frame=Frame(road,start+i*8);
                Shop(frame,bank,i+block*2,east,false);
                if(i>=5 && i<=10) Shop(frame,-bank,15-i+block*2,east,false);
                if(i%8==7) FlushShops(Frame(road,start+i*8-28).Origin);
            }
        }
    }

    private void Shop(Transform3D frame,int side,int index,bool east,bool indoor)
    {
        int type=(index/2+(side==1 ? 0 : 1)+(east ? 0 : 1))%4;
        Color honey=new(.66f,.245f,.056f), ice=new(.045f,.62f,.93f),
            rose=new(.86f,.055f,.17f), jade=new(.035f,.54f,.36f);
        Color ink=type switch {0=>honey,1=>ice,2=>rose,_=>jade};
        if(!east) ink=type switch {0=>honey,1=>ice,2=>new(.81f,.14f,.038f),_=>new(.18f,.31f,.62f)};
        Color wood=new(.194f,.078f,.032f,0);
        Vector3 Pos(float x,float y,float z)=>new(side*x,y,z);
        void Slab(float x,float y,float z,float w,float h,float d,Color c)
            =>Panel(frame,Pos(x,y,z),new(w,h,d),c);
        Vector3 At(float x,float y,float z)=>frame*Pos(x,y,z);

        Slab(8.35f,-5.95f,0,7.3f,12,8.55f,Carbon);
        Slab(4.68f,.08f,0,.12f,.064f,8.43f,ink);
        Slab(10.24f,1.64f,0,.36f,3.44f,8.55f,Carbon);
        // A lit back room behind the real shelves, seen through the front mullions.
        var window=frame.TranslatedLocal(Pos(9.86f,1.54f,0)).RotatedLocal(Vector3.Up,-side*Mathf.Pi/2);
        windows.Add((new(window.Basis.ScaledLocal(new(7.68f,2.86f,1)),window.Origin),ink));
        if((index+side*2)%6==0)
            Projector(frame,side,east,indoor);
        Slab(7.96f,1.6f,-3.94f,4.4f,3.3f,.21f,Carbon);
        Slab(7.96f,1.6f,3.94f,4.4f,3.3f,.21f,Carbon);
        Slab(7.8f,3.12f,0,6.47f,.42f,8.52f,Carbon);
        Slab(4.54f,3.1f,0,.088f,.061f,8.42f,ink);
        Slab(6.6f,2.85f,0,.18f,.064f,7.84f,honey);
        for(int k=-2;k<=2;k++)
            Slab(5.96f,1.49f,k*1.95f,.106f,3,.104f,Carbon);

        if(!indoor)
        {
            float height=east ? 7.7f+type*1.8f : 5+type*.9f;
            Slab(9.4f,(height+3)/2,0,5.6f,height-3,8.25f,Carbon);
            Slab(6.51f,4.26f,0,.12f,1.72f,7.8f,new(.14f,.079f,.043f));
            for(int j=-5;j<=5;j++)
                Slab(6.31f,4.36f,j*.75f,.33f,2.2f,.12f,wood);
            Slab(8.8f,height,0,6.56f,.34f,8.4f,Carbon);
            Slab(5.5f,height,0,.12f,.06f,8.4f,ink);
            if(!east)
            {
                Bar(At(5.75f,3.3f,-3.9f),At(5.75f,height,3.9f),.21f,Carbon);
                Bar(At(5.75f,3.3f,3.9f),At(5.75f,height,-3.9f),.21f,Carbon);
            }
        }

        // Recessed display cases, shelving and a bicycle on the workshop stand.
        Slab(7.55f,.34f,0,1.44f,.67f,6.88f,wood);
        Slab(7.55f,.72f,0,1.54f,.1f,7,Carbon);
        Slab(6.81f,.59f,0,.05f,.04f,6.8f,ink);
        if(type==1)
        {
            foreach(int wheel in new[]{-1,1})
            {
                var rim=frame.TranslatedLocal(Pos(7,1.42f,wheel*.97f))
                    .RotatedLocal(Vector3.Up,Mathf.Pi/2);
                Ring(rim,.61f,0,24,ice,.043f);
            }
            Vector3 P(float z,float h)=>At(7,h,z);
            var bb=P(-.22f,1.37f);
            var saddle=P(-.48f,2.19f);
            var stem=P(.66f,2.12f);
            Bar(P(-.97f,1.42f),bb,.064f,honey);
            Bar(P(-.97f,1.42f),saddle,.064f,honey);
            Bar(bb,saddle,.075f,honey);
            Bar(saddle,stem,.07f,honey);
            Bar(bb,stem,.09f,honey);
            Bar(P(.97f,1.42f),P(.55f,2.38f),.074f,honey);
            Bar(P(-.72f,2.26f),P(-.29f,2.26f),.087f,Carbon);
            Bar(P(.55f,2.38f),P(.89f,2.38f),.09f,Carbon);
        }
        else
        {
            for(int shelf=0;shelf<(type==0 ? 1 : 3);shelf++)
            {
                float y=.83f+shelf*.62f;
                Slab(8.86f,y,0,.87f,.1f,6.9f,wood);
                for(int j=-4;j<=4;j++)
                {
                    if(Math.Abs(j)<2 && shelf>0) continue;
                    float h=.15f+.3f*Mathf.Abs(Mathf.Sin(j*57+shelf*23+index));
                    Slab(8.68f,y+h/2+.05f,j*.74f,.39f,h,.44f,
                        (j+shelf)%3==0 ? new(.22f,.093f,.035f) : Carbon);
                }
            }
        }
        if(east && type>=2)
        {
            Slab(5.11f,.29f,0,.81f,.5f,5.84f,wood);
            for(int plant=-4;plant<=4;plant++)
            {
                var origin=At(5.12f,.52f,plant*.62f);
                var basis=frame.Basis.Rotated(Vector3.Up,plant*1.74f)
                    .ScaledLocal(new(1.28f,plant%2==0 ? 1.94f : 1.2f,1.48f));
                foliage.Add((new(basis,origin),plant%3==0 ? new(.88f,.076f,.093f) : new(.065f,.43f,.145f)));
            }
        }
        if(index%2==0)
        {
            var blade=frame.TranslatedLocal(Pos(5.45f,4.68f,2.5f));
            Panel(blade,Vector3.Zero,new(1.76f,2.65f,.43f),Carbon);
            Panel(blade,new(-side*.84f,0,0),new(.055f,2.64f,.47f),ink);
            Panel(blade,new(0,-1.27f,0),new(1.74f,.08f,.48f),ink);
            string name=east ? type switch {0=>"CAFÉ",1=>"VÉLO",2=>"FLEUR",_=>"THÉ"}
                : type switch {0=>"FER",1=>"CYCLE",2=>"PORT",_=>"BASSIN"};
            Caption(blade,name,.0076f);
            Bar(At(5.48f,5.74f,2.5f),At(7.21f,5.74f,2.5f),.13f,Carbon);
        }
        if(east)
        {
            for(int j=-1;j<=1;j++)
            {
                float z=j*1.47f;
                float y=2.18f+.16f*Mathf.Cos(j+index);
                Slab(5.04f,(3.12f+y)/2,z,.034f,3.12f-y,.034f,Carbon);
                lanterns.Add((new(frame.Basis.ScaledLocal(new(.52f,.37f,.52f)),At(5.04f,y,z)),
                    index%3==0 ? rose : honey));
                Slab(5.04f,y-.34f,z,.24f,.08f,.24f,wood);
                Slab(5.04f,y-.51f,z,.045f,.27f,.045f,rose);
            }
        }
        else
        {
            if(type==2)
            {
                for(int j=0;j<4;j++)
                {
                    float z=-2.7f+1.8f*j;
                    Slab(5.2f,.62f,z,1.05f,1.24f,1.59f,Carbon);
                    for(int slat=0;slat<6;slat++)
                        Slab(4.66f,.65f,z-.6f+slat*.24f,.06f,1.12f,.09f,wood);
                    Slab(4.62f,1.13f,z,.05f,.062f,1.42f,honey);
                }
            }
            if(index%4==0)
            {
                var gear=frame.TranslatedLocal(Pos(5,5.1f,0)).RotatedLocal(Vector3.Up,Mathf.Pi/2);
                Ring(gear,1.36f,0,24,ice,.095f);
                Ring(gear,.52f,0,16,honey,.12f);
                for(int i=0;i<12;i++)
                {
                    var arm=gear.RotatedLocal(Vector3.Back,i*Mathf.Tau/12);
                    Panel(arm,new(0,1.5f,0),new(.19f,.29f,.2f),ice);
                    if(i%2==0) Panel(arm,new(0,.92f,0),new(.15f,.78f,.17f),Carbon);
                }
            }
            Bar(At(4.83f,0,3.6f),At(4.83f,3,3.6f),.26f,Carbon);
            Bar(At(4.83f,1.55f,3.6f),At(4.83f,3,2.12f),.18f,Carbon);
            Slab(4.68f,1.44f,3.6f,.054f,2.7f,.08f,ice);
        }
    }
}
