using CyclingSimulator.Core;
using Godot;

// Preview the entire itinerary in preparation, then rotate the local map into the direction of travel.
public partial class CircuitMap : Control
{
    private Navigation cursor=Navigation.Start(0);
    public bool Preview { get; init; }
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
        float zoom=Size.Y/650;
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
            }
        }
        else
        {
            Vector2[] ahead=new Vector2[126];
            for(int i=0;i<ahead.Length;i++)
            {
                var p=cursor.Travel(i*4);
                ahead[i]=Project(p.Way().Road.At(p.Offset));
            }
            DrawPolyline(ahead,new("#111920"),8,true);
            DrawPolyline(ahead,RideStyle.Lime,4,true);
            if(cursor.Remaining()<420)
            {
                var node=Project(cursor.Way().Road.At(cursor.Way().Reverse.Entry));
                DrawCircle(node,5,RideStyle.Paper,true,-1,true);
            }
            DrawString(RideStyle.Digits,new(10,19),"100 m",HorizontalAlignment.Left,-1,14,RideStyle.Paper);
            DrawLine(new(10,24),new(10+100*zoom,24),RideStyle.Paper,2);
        }
        var mark=Project(here);
        DrawCircle(mark,10,new("#051125"),true,-1,true);
        if(Preview) DrawCircle(mark,6,RideStyle.Lime,true,-1,true);
        else DrawColoredPolygon([mark+new Vector2(0,-9),mark+new Vector2(7,6),mark+new Vector2(0,3),mark+new Vector2(-7,6)],RideStyle.Paper);
    }
}
