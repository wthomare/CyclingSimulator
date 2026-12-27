using CyclingSimulator.Core;
using Godot;

// Preview the entire itinerary in preparation, then rotate the local map into the direction of travel.
public partial class CircuitMap : Control
{
    private Navigation cursor=Navigation.Start(0);
    public bool Preview { get; init; }
    private int range=2;
    public void SetRange(int index)
    {
        range=1<<Math.Clamp(index,0,2);
        QueueRedraw();
    }
    public void Observe(Navigation next)
    {
        if(Preview ? cursor.Route==next.Route : cursor==next) return;
        cursor=next;
        QueueRedraw();
    }
    internal static Color Tint(double grade) => new(grade switch {
        < -3=>"#538bff", < -1=>"#7edaff", <1=>"#c7cfe0", <3=>"#6be6a2",
        <5=>"#ffde68", <8=>"#ff9645", <12=>"#ff5362", _=>"#ce84ff" });

    private static Vector2 Point(Station s) => new(s.Centre.X,s.Centre.Z);
    public override void _Draw()
    {
        DrawRect(new(Vector2.Zero,Size),new("#101827ed"));
        for(int x=0;x<Size.X;x+=28) DrawLine(new(x,0),new(x,Size.Y),new("#243145"));
        for(int y=0;y<Size.Y;y+=28) DrawLine(new(0,y),new(Size.X,y),new("#243145"));
        var route=RoadBook.Routes[cursor.Route];
        var here=cursor.Way().Road.At(cursor.Offset);
        var centre=Point(here);
        var origin=new Vector2(Size.X*.50f,Size.Y*.67f);
        var right=new Vector2(here.Right.X,here.Right.Z)*cursor.Sign;
        var back=new Vector2(-right.Y,right.X);
        float zoom=Size.Y/(650*range);
        if(world) { DrawWorld(here); return; }
        if(Preview)
        {
            var bounds=new Rect2(centre,Vector2.Zero);
            foreach(int id in route.Links)
            {
                var road=RoadBook.Roads[id];
                for(int j=(int)(road.Base/road.Spacing);j<=road.Steps;j+=8)
                    bounds=bounds.Expand(Point(road[j]));
                bounds=bounds.Expand(Point(road[road.Steps]));
            }
            centre=bounds.GetCenter();
            origin=Size/2;
            right=Vector2.Right;
            back=Vector2.Down;
            zoom=Math.Min((Size.X-40)/bounds.Size.X,(Size.Y-34)/bounds.Size.Y);
        }
        Vector2 Project(Station s)
        {
            var v=Point(s)-centre;
            return origin+zoom*new Vector2(right.Dot(v),back.Dot(v));
        }
        foreach(var road in RoadBook.Roads)
        {
            var points=new List<Vector2>();
            for(int j=0;j<=road.Steps+8;j+=9)
            {
                var p=Project(road[Math.Min(road.Steps,j)]);
                if(p.X< -60 || p.Y< -60 || p.X>Size.X+60 || p.Y>Size.Y+60)
                {
                    if(points.Count>1) DrawPolyline(points.ToArray(),new("#4b607e"),3,true);
                    points.Clear();
                }
                else points.Add(p);
            }
            if(points.Count>1) DrawPolyline(points.ToArray(),new("#4b607e"),3,true);
        }
        if(Preview)
        {
            foreach(int id in route.Links)
            {
                var road=RoadBook.Roads[id];
                var previous=Project(road.At(road.Base));
                int count=Math.Max(100,(int)(road.Length/20));
                for(int i=1;i<=count;i++)
                {
                    double s=road.Base+(road.Length-road.Base)*i/count;
                    var point=Project(road.At(s));
                    DrawLine(previous,point,Tint(road.GradeAt(s)),3.3f,true);
                    previous=point;
                }
                DrawCircle(previous,4,RideStyle.Paper,true,-1,true);
                if(id==UrbanRoads.Skyline)
                {
                    var top=Project(road.At(UrbanRoads.Summit));
                    DrawCircle(top,5,RideStyle.Lime,true,-1,true);
                    LabelAt(top+new Vector2(-121,4),"Jardins  +150 m",RideStyle.Lime);
                    var bridge=Project(road.At(2496));
                    DrawCircle(bridge,4,RideStyle.Paper,true,-1,true);
                    LabelAt(bridge+new Vector2(9,8),"Belvédère",RideStyle.Paper);
                }
                if(id is UrbanRoads.East or UrbanRoads.West)
                {
                    bool east=id==UrbanRoads.East;
                    var landmark=Project(road.At(east ? 440 : 550));
                    DrawCircle(landmark,5,RideStyle.Lime,true,-1,true);
                    LabelAt(landmark+new Vector2(east ? 10 : -122,5),east ? "Les Halles" : "Pont à haubans",RideStyle.Lime);
                    var tunnel=Project(road.At(860));
                    LabelAt(tunnel+new Vector2(east ? 8 : -75,4),"Tunnel",RideStyle.Paper);
                }
            }
        }
        else
        {
            Vector2[] ahead=new Vector2[126];
            for(int i=0;i<ahead.Length;i++)
            {
                var p=cursor.Travel(i*4*range);
                ahead[i]=Project(p.Way().Road.At(p.Offset));
            }
            DrawPolyline(ahead,new("#111920"),8,true);
            DrawPolyline(ahead,RideStyle.Lime,4,true);
            if(cursor.Remaining()<420*range)
            {
                var node=Project(cursor.Way().Road.At(cursor.Way().Reverse.Entry));
                DrawCircle(node,5,RideStyle.Paper,true,-1,true);
            }
            DrawString(RideStyle.Digits,new(10,19),$"{100*range} m",HorizontalAlignment.Left,-1,14,RideStyle.Paper);
            DrawLine(new(10,24),new(10+100*range*zoom,24),RideStyle.Paper,2);
        }
        var mark=Project(here);
        DrawCircle(mark,10,new("#051125"),true,-1,true);
        if(Preview) DrawCircle(mark,6,RideStyle.Lime,true,-1,true);
        else DrawColoredPolygon([mark+new Vector2(0,-9),mark+new Vector2(7,6),mark+new Vector2(0,3),mark+new Vector2(-7,6)],RideStyle.Paper);
    }

    private bool world;
    public void ObserveWorld(Navigation next,bool riding)
    {
        bool show=riding || next.Goal!=null;
        if(world==show && cursor==next) return;
        world=show;
        cursor=next;
        QueueRedraw();
    }
    private void LabelAt(Vector2 p,string name,Color color,int size=15)
    {
        DrawStringOutline(RideStyle.Digits,p,name,HorizontalAlignment.Left,-1,size,6,RideStyle.Ink);
        DrawString(RideStyle.Digits,p,name,HorizontalAlignment.Left,-1,size,color);
    }

    private void DrawWorld(Station here)
    {
        float scale=Math.Min((Size.X-100)/31000,(Size.Y-52)/31000);
        Vector2 Project(Station s) => Size/2+Point(s)*scale;
        Color[] valleys=[new("#6fdff4"),new("#81e2ad"),new("#ffae65"),new("#c29dfb")];
        for(int i=0;i<RoadBook.Roads.Count;i++)
        {
            var road=RoadBook.Roads[i];
            var points=new List<Vector2>();
            for(int j=0;j<road.Steps;j+=24) points.Add(Project(road[j]));
            points.Add(Project(road[road.Steps]));
            Color color=i>=UrbanRoads.Access ? new("#ff93b6") : i>=24 ? new("#ffe08c") : i>=12 ? valleys[(i-12)/3] : road.IsClimb ? new("#ff7383") : new("#a8b5cb");
            DrawPolyline(points.ToArray(),color,2,true);
        }
        if(cursor.Goal!=null)
        {
            foreach(var p in Expedition.Legs(cursor))
            {
                var line=new List<Vector2>();
                double length=p.Remaining();
                for(double s=0;s<length;s+=35) line.Add(Project(p.Way().Road.At(p.Offset+p.Sign*s)));
                line.Add(Project(p.Way().Road.At(p.Way().Reverse.Entry)));
                if(line.Count>1) DrawPolyline(line.ToArray(),RideStyle.Lime,3.8f,true);

            }
        }
        for(int id=8;id<12;id++)
        {
            var road=RoadBook.Roads[id];
            var point=Project(road[road.Steps]);
            DrawCircle(point,4,RideStyle.Paper,true,-1,true);
            var start=point+new Vector2(id==11 ? -76 : 10,5);
            DrawStringOutline(RideStyle.Digits,start,road.Name,HorizontalAlignment.Left,-1,17,5,RideStyle.Ink);
            DrawString(RideStyle.Digits,start,road.Name,HorizontalAlignment.Left,-1,17,RideStyle.Paper);
        }
        var city=Project(RoadBook.Roads[0][0]);
        Color pink=new("#ff93b6");
        DrawCircle(city,11,pink,false,2,true);
        var label=Size/2+new Vector2(Math.Min(Size.X*.32f-54,scale*14500),Size.Y*.35f);
        DrawLine(city+new Vector2(8,8),label,pink,1.5f,true);
        LabelAt(label+new Vector2(5,5),"NÉOPOLIS",pink,18);
        for(int i=0;i<4;i++)
        {
            var valley=RoadBook.Roads[14+3*i];
            var hub=Project(valley[0]);
            DrawCircle(hub,4,valleys[i],true,-1,true);
            var offset=new Vector2(i<2 ? 1 : -1,i is 0 or 3 ? 1 : -1);
            var anchor=Size/2+offset*new Vector2(Math.Min(Size.X*.5f-112,scale*13700),Size.Y*.22f);
            DrawLine(hub,anchor,valleys[i],1,true);
            LabelAt(anchor+new Vector2(offset.X<0 ? -96 : 5,4),valley.Name,valleys[i]);
        }
        DrawLine(new(14,Size.Y-15),new(14+5000*scale,Size.Y-15),RideStyle.Paper,2);
        LabelAt(new(14,Size.Y-23),"5 km",RideStyle.Paper);
        var mark=Project(here);
        DrawCircle(mark,8,RideStyle.Ink,true,-1,true);
        DrawCircle(mark,5,RideStyle.Lime,true,-1,true);
    }
}
