using Godot;
using static RideStyle;

// Wall time includes presentation and scheduling. It is not a GPU execution timer.
internal partial class FrameReadout : Label
{
    internal CircuitView Source=null!;
    private readonly ulong[] samples=new ulong[120],sorted=new ulong[120];
    private ulong last,reported;
    private int count,index;

    public override void _Ready()
    {
        Format(this,17,Paper,Digits);
        HorizontalAlignment=HorizontalAlignment.Center;
        VerticalAlignment=VerticalAlignment.Center;
        AddThemeStyleboxOverride("normal",Box(new("#071426ea"),5,9,true));
        VisibilityChanged+=Reset;
        Reset();
    }
    private void Reset()
    {
        count=index=0;
        last=reported=Time.GetTicksUsec();
        Text="F3   ·   Mesure du rendu…";
        SetProcess(IsVisibleInTree());
    }

    public override void _Process(double delta)
    {
        ulong now=Time.GetTicksUsec();
        samples[index]=(now-last);
        index=(index+1)%samples.Length;
        count=Math.Min(count+1,samples.Length);
        last=now;
        if(now-reported<500000 || count<2) return;
        reported=now;
        Array.Copy(samples,sorted,count);
        Array.Sort(sorted,0,count);
        double total=0;
        for(int i=0;i<count;i++) total+=sorted[i];
        double fps=1e6*count/Math.Max(1,total);
        double p95=sorted[(count*95-1)/100]/1000.0;
        Text=$"F3     {fps:0} FPS     ·     P95  {p95:0.0} ms     ·     Échelle 3D  {Source.RenderScale*100:0} %";
    }
}
