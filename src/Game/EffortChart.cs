using CyclingSimulator.Core;
using Godot;
using static RideStyle;

internal partial class EffortChart : Control
{
    internal double?[] Watts=[];
    public override void _Draw()
    {
        if(Watts.Length==0) return;
        float width=Size.X/Watts.Length, height=Size.Y-31;
        double max=Math.Max(1,Watts.Max()??1);
        Vector2? previous=null;
        for(int i=0;i<Watts.Length;i++)
        {
            float x=i*width;
            int s=Fitness.Durations[i];
            string t=s<60 ? s+" s" : s%3600==0 ? s/3600+" h" : s/60+" min";
            DrawString(Digits,new(x,Size.Y-4),t,HorizontalAlignment.Center,width,17,Muted);
            DrawLine(new(x+3,height),new(x+width-3,height),Edge,2);
            if(Watts[i] is not {} w) { previous=null; continue; }
            Vector2 point=new(x+width/2,height-10-(float)(w/max)*(height-42));
            if(previous is {} p)
            {
                DrawColoredPolygon([p,point,new(point.X,height),new(p.X,height)],new Color("#1c4755"));
                DrawLine(p,point,new Color("#54d6ee"),2,true);
            }
            DrawCircle(point,4,Lime);
            DrawString(Digits,new(x,point.Y-12),w.ToString("0"),HorizontalAlignment.Center,width,21,Paper);
            previous=point;
        }
    }
}
