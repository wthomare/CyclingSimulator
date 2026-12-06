using Godot;
using CyclingSimulator.Core;

public partial class RouteProfile : Control
{
    private float fraction;
    public void Observe(double metres)
    {
        float next=(float)(metres % CircuitPosition.Length / CircuitPosition.Length);
        if(Mathf.IsEqualApprox(next,fraction)) return;
        fraction=next;
        QueueRedraw();
    }
    private Vector2 Point(float t) => new(4+(Size.X-8)*t,
        Size.Y * (0.52f - 0.30f*(float)(CircuitPosition.Elevation(t*CircuitPosition.Length)/4)));
    public override void _Draw()
    {
        var line=new Vector2[81];
        for(int i=0;i<line.Length;i++) line[i]=Point(i/80f);
        var area=new Vector2[line.Length+2];
        line.CopyTo(area,0);
        area[^2]=new(line[^1].X,Size.Y); area[^1]=new(line[0].X,Size.Y);
        DrawColoredPolygon(area,new Color("#384149"));
        DrawPolyline(line,new("#8f9ea3"),1.5f,true);
        Vector2 current=Point(fraction);
        DrawLine(new(current.X,2),new(current.X,Size.Y),RideStyle.Lime,1);
        DrawCircle(current,4,RideStyle.Lime,true,-1,true);
    }
}
