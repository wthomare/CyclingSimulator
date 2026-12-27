using CyclingSimulator.Core;
using Godot;

internal partial class NightStructures
{
    private void Urban(int link,Road road)
    {
        if(link==UrbanRoads.Skyline)
        {
            Canopy(road);
            return;
        }
        if(link==UrbanRoads.Access)
        {
            for(int s=160;s<=440;s+=40)
            {
                var pose=Frame(road,s);
                Ring(pose,8,1,16,Carbon,.5f);
                Ring(pose,7.68f,1,16,s%80==0 ? neon : secondary,.095f);
            }
            Flush(Frame(road,300).Origin);
            return;
        }
        foreach(int s in new[]{168,828})
        {
            Tunnel(road,s);
            Flush(Frame(road,s+32).Origin);
        }
        ShoppingStreets(road,link==UrbanRoads.East);
        if(link==UrbanRoads.East) Hall(road);
        else Viaduct(road);
        for(int s=1400;s<road.Length-160;s+=540)
        {
            Bridge(road,s);
            Flush(Frame(road,s).Origin);
        }
    }

    private void Hall(Road road)
    {
        Color glass=new(.055f,.14f,.22f,0), warm=new(.81f,.36f,.117f);
        for(int i=0;i<20;i++)
        {
            var frame=Frame(road,360+8*i);
            foreach(int side in new[]{-1,1})
            {
                Vector3 P(float x,float y,float z=0)=>frame*new Vector3(side*x,y,z);
                float roof=21+4*((i/4+side+2)%3);
                Bar(P(11,3),P(11,roof),8.9f,glass,8);
                Bar(P(13,-16),P(13,3),5,Carbon,8.6f);
                Bar(P(5.5f,-3),P(5.5f,8),.54f,Carbon);
                Bar(P(5.2f,.25f),P(5.2f,7.7f),.055f,warm);
                Bar(P(5.5f,7.8f),P(0,10),.32f,Carbon);
                Bar(P(5.5f,7.58f),P(0,9.78f),.055f,neon);
                Bar(P(6,9),P(0,11.4f),8.55f,glass,.17f);
                // Suspended rails run from one roof truss to the next.
                if(i>0)
                {
                    var previous=Frame(road,352+8*i);
                    for(int rail=0;rail<3;rail++)
                    {
                        float x=.8f+1.45f*rail, y=9.88f-.4f*x;
                        var a=previous*new Vector3(side*x,y,0);
                        Bar(a,P(x,y),.16f,Carbon);
                        Bar(a-Vector3.Up*.095f,P(x,y-.095f),.046f,rail==1 ? warm : new(.04f,.23f,.31f));
                    }
                }
                for(int floor=2;floor*3<roof;floor++)
                {
                    float y=3*floor;
                    Bar(P(6.6f,y,-4.25f),P(6.6f,y,4.25f),1.27f,Carbon,.4f);
                    if(floor<=3)
                    {
                        Bar(P(5.87f,y,-4.25f),P(5.87f,y,4.25f),.1f,floor==2 ? neon : warm,.055f);
                        Bar(P(5.95f,y+.72f,-4.25f),P(5.95f,y+.72f,4.25f),.07f,Carbon);
                        for(int pane=-4;pane<4;pane++)
                            Bar(P(6.35f,y-2.85f,pane),P(6.35f,y,pane),.105f,Carbon);
                    }
                    for(int j=-1;j<=1;j++)
                        if((j+floor+i+side)%4!=0)
                            Bar(P(6.44f,y-1.42f,2.5f*j-1.18f),P(6.44f,y-1.42f,2.5f*j+1.18f),.2f,
                                (i+floor)%3==0 ? new(.32f,.11f,.039f) : new(.032f,.13f,.19f),1.95f);
                }
                if(i%5==0 || i==19)
                {
                    Bar(P(7,12),P(0,12),6,Carbon,10);
                    for(int k=0;k<4;k++)
                        Bar(P(7,7.2f+k*2.7f),P(0,7.2f+k*2.7f),6.12f,secondary,.08f);
                }
            }
        }
        Flush(Frame(road,436).Origin);
        for(int i=0;i<20;i++)
        {
            var frame=Frame(road,360+8*i);
            foreach(int side in new[]{-1,1})
                Shop(frame,side,i,true,true);
            if(i%5==0 || i==19)
            {
                var sign=frame.TranslatedLocal(new(0,6.12f,0));
                Panel(sign,Vector3.Zero,new(8.2f,1.34f,.45f),Carbon);
                Panel(sign,new(0,-.63f,0),new(8.2f,.054f,.51f),secondary);
                Caption(sign,i is 0 or 19 ? "L E S   H A L L E S" : i switch {
                    5=>"G A L E R I E   /   01",10=>"L A   P E N D U L E",_=>"G A L E R I E   /   02"},.013f);
                if(i is 0 or 19) HallEntrance(frame,i==0 ? 1 : -1);
            }
            if(i%5==4) FlushShops(Frame(road,344+8*i).Origin);
        }
    }

    private void Viaduct(Road road)
    {
        for(int side=-1;side<=1;side+=2)
        {
            Vector3 P(double s,float x,float y)=>Frame(road,s)*new Vector3(x*side,y,0);
            for(int s=416;s<680;s+=4)
            {
                Bar(P(s,4.1f,-.5f),P(s+4,4.1f,-.5f),1,Carbon,1.3f);
                Bar(P(s,4,.9f),P(s+4,4,.9f),.084f,neon);
                Bar(P(s,4,0),P(s,4,.9f),.13f,Carbon);
            }
            foreach(int s in new[]{480,612})
            {
                Bar(P(s,5,-36),P(s,5,0),2.6f,Carbon);
                Bar(P(s,5,0),P(s,8,32),1.7f,Carbon);
                Bar(P(s,4.1f,0),P(s,7.1f,32),.14f,secondary);
                Bar(P(s,6,12),P(s,0,17),1,Carbon);
                Bar(P(s,6,11.4f),P(s,0,16.4f),.12f,neon);
                for(int i=1;i<=9;i++)
                foreach(int dir in new[]{-1,1})
                    Bar(P(s,7,18+i*1.5f),P(s+dir*i*7,4.7f,.1f),.073f,i%3==0 ? secondary : neon);
            }
        }
        Flush(Frame(road,548).Origin);
    }
}
