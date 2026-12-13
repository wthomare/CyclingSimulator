using Godot;
using CyclingSimulator.Core;
using static RideStyle;

// Redraw on the recorded second, never advance the athlete's clock from a frame.
internal partial class SectionDisplay : Control
{
    private SectionTiming? snapshot;
    private readonly StyleBoxFlat glass=Box(new("#071426ed"),0,12,true);
    private static readonly Color Sky=new("#6feaff");
    private bool inRide;

    public void Observe(SectionTiming? now,bool immersion)
    {
        if(snapshot==now && immersion==inRide) return;
        snapshot=now;
        inRide=immersion;
        Visible=now!=null;
        if(now==null) return;
        Position=new Vector2(24,immersion ? 410 : now.Section.Mountain ? 286 : 111);
        QueueRedraw();
    }

    internal static string Duration(double seconds)
    {
        long ticks=(long)Math.Round(seconds*10);
        return ticks>=36000 ? $"{ticks/36000}:{ticks/600%60:00}:{ticks/10%60:00}" :
            $"{ticks/600}:{ticks/10%60:00},{ticks%10}";
    }
    internal static string Difference(double delta)=>Math.Abs(delta)<.05 ? "0,0 s" :
        (delta<0 ? "−" : "+")+(Math.Abs(delta)<60 ? $"{Math.Abs(delta):0.0} s" : Duration(Math.Abs(delta)));

    public override void _Draw()
    {
        if(snapshot is not {} p) return;
        bool approach=p.Phase==TimingPhase.Approach;
        bool done=p.Phase==TimingPhase.Complete;
        Color accent=approach ? Sky : p.Gap>.05 ? Coral : Lime;
        DrawStyleBox(glass,new Rect2(Vector2.Zero,Size));
        const int right=270;
        void Line(string text,int x,int y,int size,Color color,bool align=false,bool title=false)
        {
            var font=title ? Display : Digits;
            float edge=align ? x-font.GetStringSize(text,fontSize:size).X : x;
            DrawString(font,new(edge,y),text,fontSize:size,modulate:color);
        }
        string title=done ? p.Improved ? "RECORD PERSONNEL" : p.Best==null ? "PREMIER TEMPS" : "ARRIVÉE" :
            approach ? "DÉPART DANS" : p.Section.Mountain ? "CHRONO DU COL" : "CHRONO";
        string context=p.Section.Mountain ? "COL" : $"{p.Section.Length:0} M";
        if(!done && !approach) context=p.Section.Length-p.Metres>=1000
            ? $"{(p.Section.Length-p.Metres)/1000:0.00} KM" : $"{Math.Ceiling(p.Section.Length-p.Metres):0} M";
        Line(title,16,24,18,accent);
        Line(context,right,24,18,Paper,true);
        Line(approach ? $"{Math.Ceiling(-p.Metres):0} m" : Duration(p.Seconds),16,66,40,Paper,false,true);
        Line(p.Gap is {} gap ? Difference(gap) : p.Best!=null ? Duration(p.Best.Value) : "—",
            right,63,25,accent,true);
        float progress=approach ? (float)(1+p.Metres/200) : (float)(p.Metres/p.Section.Length);
        float x=16+(right-16)*Mathf.Clamp(progress,0,1);
        DrawLine(new(16,83),new(right,83),Edge,5);
        DrawLine(new(16,83),new(x,83),accent,5);
        for(int i=1;i<10;i++)
        {
            float tick=16+(right-16)*.1f*i;
            DrawLine(new(tick,80),new(tick,86),Ink,2);
        }
        DrawCircle(new(x,83),4,Paper);
        Line(approach ? "SEGMENT LIBRE" : $"MOY.   {p.Watts:0} W",16,110,16,Muted);
        Line(p.Best==null ? "SANS RÉFÉRENCE" : approach ? "RECORD" : $"RÉF.   {Duration(p.Best.Value)}",
            right,110,16,Muted,true);
    }
}
