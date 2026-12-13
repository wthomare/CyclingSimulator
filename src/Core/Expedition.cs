namespace CyclingSimulator.Core;

public readonly record struct Expedition(double Metres,double Ascent,TimeSpan Duration)
{
    // Follow the same junction choices as the ride. Include every descent except the last.
    public static IEnumerable<Navigation> Legs(Navigation path)
    {
        if(path.Goal==null) yield break;
        for(int i=0;i<48;i++)
        {
            yield return path;
            if(path.Goal==null) yield break;
            path=path.Travel(path.Remaining());
        }
        throw new InvalidDataException("Guidage sans issue.");
    }

    public static Expedition Estimate(Navigation start,double watts,double kg)
    {
        double metres=0,ascent=0,seconds=0;
        foreach(var p in Legs(start))
        {
            var road=p.Way().Road;
            double end=p.Way().Reverse.Entry;
            double up=road.AscentTo(end)-road.AscentTo(p.Offset);
            ascent+=p.Sign>0 ? up : road.At(end).Centre.Y-p.Height()-up;
            metres+=p.Remaining();
            // Constant-effort cruise estimate over 100 m slices. No changes to the trainer.
            for(double d=0;d<p.Remaining();d+=100)
            {
                double span=Math.Min(100,p.Remaining()-d);
                double s=p.Offset+p.Sign*d;
                double grade=(road.At(s+p.Sign*span).Centre.Y-road.At(s).Centre.Y)/span;
                double low=.35,high=20;
                for(int j=0;j<10;j++)
                {
                    double v=(low+high)*.5;
                    if(v*((kg+8.5)*9.81*(grade+.0035)+.196*v*v)<watts*.975) low=v;
                    else high=v;
                }
                seconds+=span/Math.Max(.35,Math.Min(road.CornerLimit(s,p.Sign),low));
            }
        }
        return new(metres,ascent,TimeSpan.FromSeconds(seconds));
    }
}

public readonly record struct RidingPose(double Stand,double Aero,double Lean)
{
    public static double Tuck(double grade,double speed) =>
        Math.Clamp((-grade-2)/4,0,1)*Math.Clamp((speed-8)/5,0,1);

    public static RidingPose From(CircuitPosition position,double rpm,double watts,double kg,bool riding)
    {
        if(!riding || position.Path is not {} p) return default;
        var road=p.Way().Road;
        var a=road.At(p.Offset-4).Right;
        var b=road.At(p.Offset+4).Right;
        double bend=(a.X*b.Z-a.Z*b.X)*p.Sign/8;
        var lean=Math.Clamp(Math.Atan(bend*position.Speed*position.Speed/9.81),-.29,.29);
        double stand=rpm is >=35 and <85 && p.Grade()>=5 && watts>=kg*2.7 ? 1 : 0;
        return new(stand,Tuck(p.Grade(),position.Speed),lean);
    }
}
