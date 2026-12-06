using CyclingSimulator.Core;
using Godot;

public partial class IntervalChart : Control
{
    private TrainingPlan? plan;
    private TrainingProgress? progress;
    private double? watts;
    public void Observe(TrainingPlan? current, TrainingProgress state, double? measured)
    {
        if (ReferenceEquals(current,plan) && state == progress && measured == watts) return;
        (plan,progress,watts)=(current,state,measured);
        Visible=plan!=null;
        QueueRedraw();
    }
    public override void _Draw()
    {
        if (plan==null || progress==null || Size.X<=0) return;
        var steps=plan.Steps;
        bool timed=steps.All(s=>!s.Distance);
        double total=timed ? steps.Sum(s=>s.Length) : steps.Length;
        double max=Math.Max(1,steps.Max(s=>s.Watts ?? 0)*1.25);
        float x=0;
        for(int i=0;i<steps.Length;i++)
        {
            var step=steps[i];
            float width=(float)((timed ? step.Length : 1)/total*Size.X);
            float h=Math.Clamp((float)((step.Watts ?? 0)*progress.Intensity/100.0/max)*Size.Y,3,Size.Y);
            DrawRect(new Rect2(x,Size.Y-h,Math.Max(.5f,width-1),h),i==progress.Index ? RideStyle.Lime : new Color("#596778"));
            if (i==progress.Index)
            {
                float at=x+width*(float)(progress.Progress/step.Length);
                DrawLine(new(at,0),new(at,Size.Y),Colors.White,2);
                if (watts.HasValue) DrawCircle(new(at,Math.Clamp(Size.Y*(1-(float)(watts/max)),2,Size.Y-2)),3,new Color("#ffc85a"));
            }
            x+=width;
        }
    }
}
