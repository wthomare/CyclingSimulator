using Godot;
using CyclingSimulator.Core;

public partial class RouteProfile : Control
{
    private CircuitPosition position=new();
    public bool Preview { get; init; }
    public bool Climb {get;init;}
    public bool Compact { get; init; }
    public void Observe(CircuitPosition next)
    {
        if(Preview ? position.Path?.Route==next.Path?.Route : position==next) return;
        position=next;
        QueueRedraw();
    }

    public override void _Draw()
    {
        int steps=Compact ? 60 : 180;
        var z=new double[steps+1];
        var grade=new double[steps+1];
        for(int i=0;i<=steps;i++)
        {
            double ahead=i*1000d/steps;
            if(position.Path is {} nav)
            {
                if(Climb) { var road=nav.Way().Road; double s=road.Base+(road.Length-road.Base)*i/steps; z[i]=road.At(s).Centre.Y; grade[i]=road.GradeAt(s); continue; }
                if(Preview)
                {
                    var route=RoadBook.Routes[nav.Route];
                    int id=route.Links[0];
                    nav=new(nav.Route,id,RoadBook.Roads[id].Base);
                    ahead=i*route.Length/steps;
                }
                var p=nav.Travel(ahead);
                z[i]=p.Height();
                grade[i]=p.Grade();
            }
            else
            {
                z[i]=CircuitPosition.Elevation(position.Metres+ahead);
                grade[i]=CircuitPosition.Grade(position.Metres+ahead);
            }
        }
        double min=z.Min(),range=Math.Max(4,z.Max()-min);
        for(int i=1;i<4;i++)
        {
            float x=5+(Size.X-10)*i/4;
            DrawLine(new(x,2),new(x,Size.Y),new Color("#64849950"),1);
        }
        DrawLine(new(5,Size.Y-1),new(Size.X-5,Size.Y-1),new Color("#86bbd156"));
        var line=new Vector2[steps+1];
        for(int i=0;i<=steps;i++)
        {
            line[i]=new(5+(Size.X-10)*i/steps,Size.Y-5-(Size.Y-10)*(float)((z[i]-min)/range));
            if(i==0) continue;
            var colour=CircuitMap.Tint(grade[i-1]);
            var a=line[i-1];
            var b=line[i];
            DrawPolygon([a,b,new(b.X,Size.Y),new(a.X,Size.Y)],
                [new(colour,.5f),new(colour,.5f),new(colour,.04f),new(colour,.04f)]);
            DrawLine(a,b,new Color(colour,.18f),5,true);
            DrawLine(a,b,colour,2,true);
        }
        if(Climb && position.Path is {} path)
        {
            var road=path.Way().Road;
            int k=Math.Clamp((int)Math.Round(steps*(path.Offset-road.Base)/(road.Length-road.Base)),0,steps);
            DrawLine(new(line[k].X,0),new(line[k].X,Size.Y),RideStyle.Paper,1.5f);
            DrawCircle(line[k],9,new Color(RideStyle.Lime,.3f),true,-1,true);
            DrawCircle(line[k],6,RideStyle.Lime,true,-1,true);
            DrawCircle(line[k],2,RideStyle.Ink,true,-1,true);
        }
        else if(!Compact)
        {
            DrawCircle(line[0],4,RideStyle.Lime,true,-1,true);
            if(!Preview)
            {
                var mark=line[steps/4];
                DrawLine(new(mark.X,0),mark,RideStyle.Paper,1.3f);
                DrawCircle(mark,3.8f,RideStyle.Paper,true,-1,true);
            }
        }
    }
}
