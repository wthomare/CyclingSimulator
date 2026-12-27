using CyclingSimulator.Core;
using Godot;

internal partial class NightStructures
{
    private void Canopy(Road road)
    {
        // Follow the road tangent and elevation independently on each side.
        // Narrow beams and the structural deck share a batch per 120 m span.
        for(int start=40;start<road.Length-44;start+=120)
        {
            for(int s=start;s<start+120 && s<road.Length-44;s+=4)
            {
                var a=Frame(road,s);
                var b=Frame(road,s+4);
                Bar(a.Origin-Vector3.Up*.79f,b.Origin-Vector3.Up*.79f,8.52f,Carbon,1.18f);
                if(s%80==0)
                {
                    var foot=a.Origin;
                    foot.Y=-25;
                    Bar(foot,a.Origin-Vector3.Up,2.4f,Carbon);
                }
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 P(Transform3D frame,float height)=>frame*new Vector3(side*4.04f,height,0);
                    Bar(P(a,-.42f),P(b,-.42f),.68f,Carbon,.96f);
                    Bar(P(a,-.68f),P(b,-.68f),.72f,neon,.075f);
                    Bar(P(a,.83f),P(b,.83f),.067f,new(.034f,.32f,.26f));
                    Bar(P(a,.47f),P(b,.47f),.041f,Carbon);
                    Bar(P(a,.01f),P(a,.87f),.104f,Carbon);
                    if(s%80==0)
                        Bar(a.Origin-Vector3.Up*6,P(a,-1),.68f,Carbon);
                }
            }
            Flush(Frame(road,start+60).Origin);
        }

        foreach(int s in new[]{425,945,1460,1800,2680,3070,3610,4080})
            SkyPortal(road,s);
        foreach(int s in new[]{1920,2000,2440,2520})
            RoofGarden(road,s);
        AerialSpan(road,2110,2360);
        Lookout(road,2496);
    }

    private void Lookout(Road road,int at)
    {
        var frame=Frame(road,at);
        var dial=frame.TranslatedLocal(new(12,5,0));
        Ring(dial,4.62f,0,64,Carbon,.47f);
        Ring(dial,4.38f,0,64,secondary,.14f);
        Ring(dial.RotatedLocal(Vector3.Up,.75f),3.97f,0,64,neon,.075f);
        Ring(dial.RotatedLocal(Vector3.Up,-.75f),3.97f,0,64,neon,.075f);
        Ring(dial.RotatedLocal(Vector3.Right,Mathf.Pi/2),3.96f,0,64,secondary,.084f);
        Panel(frame,new(12,.36f,0),new(5,.72f,5),Carbon);
        var sign=frame.TranslatedLocal(new(8.7f,2.1f,5.2f));
        Panel(sign,Vector3.Zero,new(6.7f,1.3f,.44f),Carbon);
        Panel(sign,new(0,-.61f,0),new(6.7f,.06f,.46f),secondary);
        Caption(sign,"B E L V É D È R E",.011f);
        Flush(frame.Origin);
    }

    private void SkyPortal(Road road,int at)
    {
        var frame=Frame(road,at);
        foreach(int side in new[]{-1,1})
        {
            Vector3 P(float x,float y,float z=0)=>frame*new Vector3(x*side,y,z);
            float top=23+((at/5+side*7)%29);
            float depth=frame.Origin.Y+28;
            Bar(P(17,-depth),P(17,top),19,Carbon,21);
            // Corner strips and lit office floors on both approach faces.
            for(int floor=0;floor*3.6f<top+depth-4;floor++)
            {
                float y=top-floor*3.6f-2;
                Color glass=(floor+at+side)%5==1 ? new(.32f,.11f,.039f)
                    : (floor+side)%3==0 ? new(.018f,.035f,.058f) : new(.023f,.098f,.14f);
                foreach(int dir in new[]{-1,1})
                    Bar(P(8,y,dir*10.54f),P(26,y,dir*10.54f),.12f,glass,2.46f);
                Bar(P(7.43f,y,-10),P(7.43f,y,10),.12f,glass,2.46f);
            }
            for(int j=-5;j<=5;j++)
            {
                Bar(P(7.26f,-depth,j*2),P(7.26f,top,j*2),.34f,Carbon);
                foreach(int dir in new[]{-1,1})
                    Bar(P(17+j*1.78f,-depth,dir*10.7f),P(17+j*1.78f,top,dir*10.7f),.35f,Carbon);
            }
            foreach(int dir in new[]{-1,1})
            {
                Bar(P(7.18f,-depth,dir*10.8f),P(7.18f,top,dir*10.8f),.135f,neon);
                Bar(P(7,8,dir*5),P(0,13,dir*5),.67f,Carbon);
                Bar(P(7,7.53f,dir*5),P(0,12.53f,dir*5),.095f,secondary);
            }
            for(int k=0;k<3;k++)
            {
                float y=top+k*3;
                Bar(P(17,y),P(17,y+3),17-k*4,Carbon,19-k*4);
                Bar(P(17,y),P(17,y+.12f),17.2f-k*4,k==1 ? neon : secondary,19.2f-k*4);
            }
            Bar(P(17,top+9),P(17,top+23),.31f,neon);
            Bar(P(8,15),P(0,15),11,Carbon,4);
            Bar(P(8,14),P(0,14),11.14f,neon,.07f);
            Bar(P(8,16),P(0,16),11.14f,secondary,.07f);
        }
        Flush(frame.Origin);
    }

    private void AerialSpan(Road road,int start,int end)
    {
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 P(int s,float x,float y)=>Frame(road,s)*new Vector3(x*side,y,0);
            for(int s=start;s<end;s+=5)
            {
                float Arch(int at)=>33*Mathf.Sin(Mathf.Pi*(at-start)/(end-start));
                var cable=P(s,5.25f,Arch(s));
                var next=P(s+5,5.25f,Arch(s+5));
                Bar(cable,next,.65f,Carbon);
                Bar(cable+Vector3.Up*.36f,next+Vector3.Up*.36f,.135f,secondary);
                if(s>start)
                    Bar(cable,P(s,4.27f,-.5f),.059f,(s-start)%20==0 ? neon : Carbon);
                if((s-start)%25==0 && Arch(s)>8)
                    Bar(cable,P(s,0,Arch(s)+2),.23f,Carbon);
            }
        }
        Flush(Frame(road,(start+end)/2).Origin);
    }

    private ArrayMesh? rooftopTrees;
    private void RoofGarden(Road road,int at)
    {
        var centre=Frame(road,at);
        var trees=new List<(Transform3D Pose,Color Tint)>();
        for(int side=-1;side<=1;side+=2)
        for(int j=-4;j<=4;j++)
        {
            var frame=Frame(road,at+j*8);
            Vector3 P(float x,float y,float z=0)=>frame*new Vector3(x*side,y,z);
            float width=side==1 ? 14 : 23;
            float mid=4+width/2;
            Bar(P(mid,-183),P(mid,-1),width,Carbon,9.3f);
            Bar(P(4,-.54f),P(4+width,-.54f),9.35f,Carbon,.84f);
            Bar(P(5,.04f),P(5+width*.62f,.04f),8.65f,new(.036f,.16f,.097f,0),.24f);
            if(side<0)
            {
                // A line of pergolas shelters the outer roof walk.
                Bar(P(20,.04f,-4.25f),P(20,.04f,4.25f),8.6f,new(.041f,.12f,.09f,0),.32f);
                if(j%3!=0)
                {
                    for(int end=-1;end<=1;end+=2)
                    {
                        Bar(P(18,0,end*3.1f),P(18,3.8f,end*3.1f),.31f,Carbon);
                        Bar(P(18,2.1f,end*3.1f),P(21,3.8f,end*3.1f),.2f,Carbon);
                        Bar(P(15.7f,3.88f,end*3.1f),P(23,3.88f,end*3.1f),.25f,Carbon);
                    }
                    for(int strip=0;strip<10;strip++)
                        Bar(P(16+strip*.73f,4,-3.6f),P(16+strip*.73f,4,3.6f),.41f,
                            strip%4==0 ? new(.29f,.117f,.03f) : Carbon,.16f);
                }
                else
                {
                    var b=frame.Basis.Rotated(Vector3.Up,j).ScaledLocal(Vector3.One*2.35f);
                    trees.Add((new(b,P(19,.2f,0)),new(.73f,.085f,.04f)));
                }
            }
            // Stone paths, luminous coping and planted beds wrap the tower roof.
            for(int tile=0;tile<4;tile++)
                Bar(P(8.7f,.17f,tile*2-3),P(11.45f,.17f,tile*2-3),1.96f,
                    tile%2==0 ? new(.15f,.23f,.27f,0) : new(.11f,.2f,.24f,0),.12f);
            Bar(P(8.65f,.24f,-4.1f),P(8.65f,.24f,4.1f),.064f,secondary);
            Bar(P(4+width,.49f,-4.6f),P(4+width,.49f,4.6f),.21f,Carbon,1.34f);
            Bar(P(4+width,1.21f,-4.6f),P(4+width,1.21f,4.6f),.078f,neon);
            Bar(P(5,.28f,-4.13f),P(5,.28f,4.13f),.47f,Carbon,.64f);
            Bar(P(4.72f,.41f,-4.13f),P(4.72f,.41f,4.13f),.074f,secondary);
            for(int k=-3;k<=3;k++)
            {
                var plant=frame.Basis.Rotated(Vector3.Up,k*1.64f).ScaledLocal(new(1.63f,1.25f,1.6f));
                foliage.Add((new(plant,P(5.36f,.52f,k*1.15f)),(j+k)%4==0
                    ? new(.77f,.095f,.18f) : new(.081f,.34f,.134f)));
                foliage.Add((new(plant.ScaledLocal(Vector3.One*1.65f),P(7.7f,.2f,k*1.12f)),
                    new(.11f,.37f,.16f)));
            }
            for(int k=0;k<2;k++)
            {
                if(side>0 && Math.Abs(at+j*8-2496)<16) continue;
                if(side>0 && j%3!=0 && k==0) continue;
                float scale=1.41f+.43f*Mathf.Sin(at+j*11+k*5+side);
                var b=frame.Basis.Rotated(Vector3.Up,j*1.73f+k).ScaledLocal(Vector3.One*scale);
                trees.Add((new(b,P(7.2f+k*5,.13f,k*3-1)),(j+k)%3==0
                    ? new(.096f,.48f,.26f) : new(.94f,.084f,.137f)));
            }
            if(j%2==0)
            {
                Bar(P(5.62f,.3f),P(5.62f,2),.12f,Carbon);
                Bar(P(5.62f,2),P(5.62f,2.69f),.34f,new(.59f,.24f,.064f));
                Bar(P(5.62f,2.7f,-.35f),P(5.62f,2.7f,.35f),.7f,Carbon,.13f);
                Bar(P(5.62f,1.98f,-.29f),P(5.62f,1.98f,.29f),.58f,Carbon,.12f);
            }
        }
        FlushShops(centre.Origin);
        if(rooftopTrees==null)
        {
            rooftopTrees=CanalGarden.Grow(false);
            rooftopTrees.SurfaceSetMaterial(0,new ShaderMaterial{Shader=GD.Load<Shader>("res://neopolis/canopy.gdshader")});
        }
        pieces.AddRange(trees);
        Flush(centre.Origin,rooftopTrees,211);
    }
}
