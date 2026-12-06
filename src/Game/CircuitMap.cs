using Godot;
using CyclingSimulator.Core;

// Axonometric projection of the same horizontal circle and elevation used by the ride.
public partial class CircuitMap : Control
{
    private Vector2 Project(double t, float height)
    {
        float s=(float)Math.Sin(t), c=(float)Math.Cos(t);
        return new(Size.X*(.49f+.39f*s+.13f*c), Size.Y*(.49f+.10f*s-.235f*c)-height*1.6f);
    }
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero,Size),new("#191d2d"));
        var grid=new Color("#2a2e3c");
        for(float x=-Size.Y;x<Size.X+Size.Y;x+=32) DrawLine(new(x,0),new(x-Size.Y,Size.Y),grid,1,true);
        for(float y=20;y<Size.Y;y+=32) DrawLine(new(0,y),new(Size.X,y),grid,1);
        for(int i=0;i<100;i++)
        {
            double a=Math.Tau*i/100,b=Math.Tau*(i+1)/100;
            Vector2 ground=Project(a,-10),end=Project(b,-10);
            var p=Project(a,(float)CircuitPosition.Elevation(a*CircuitPosition.Radius));
            var q=Project(b,(float)CircuitPosition.Elevation(b*CircuitPosition.Radius));
            DrawLine(ground,end,new("#475361"),1,true);
            if(i%4==0) DrawLine(ground,p,new("#506168"),1,true);
            double grade=CircuitPosition.Grade(a*CircuitPosition.Radius);
            var color=new Color(grade switch { < -3 => "#4075c2", < -1=>"#6eb8ec",<1=>"#bec8c8",<3=>"#77bf99",_=>"#ead274" });
            DrawLine(p,q,color,4,true);
        }
        var start=Project(0,0);
        DrawCircle(start,6,RideStyle.Paper,true,-1,true);
        DrawCircle(start,3,RideStyle.Ink,true,-1,true);
        DrawString(RideStyle.Digits,start+new Vector2(9,-7),"DÉPART",HorizontalAlignment.Left,-1,15,RideStyle.Paper);
    }
}
