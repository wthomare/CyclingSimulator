using Godot;
using CyclingSimulator.Core;

public partial class RouteProfile : Control
{
    private CircuitPosition position=new();
    public bool Preview { get; init; }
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
        var line=new Vector2[steps+1];
        for(int i=0;i<=steps;i++)
        {
            line[i]=new(5+(Size.X-10)*i/steps,Size.Y-5-(Size.Y-10)*(float)((z[i]-min)/range));
            if(i==0) continue;
            var colour=CircuitMap.Tint(grade[i-1]);
            var a=line[i-1];
            var b=line[i];
            DrawColoredPolygon([a,b,new(b.X,Size.Y),new(a.X,Size.Y)],new(colour,.24f));
            DrawLine(a,b,colour,2,true);
        }
        if(!Compact) DrawCircle(line[0],4,RideStyle.Lime,true,-1,true);
    }
}
