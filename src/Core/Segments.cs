namespace CyclingSimulator.Core;

// Link numbers are stable. Bump Revision when a gate, its direction or a profile moves.
public sealed record TimedSection(int Link,double Start,double Finish,int Spacing)
{
    public const int Revision=1;
    public double Length=>Finish-Start;
    public string Name=>RoadBook.Roads[Link].Name;
    public bool Mountain=>RoadBook.Roads[Link].IsClimb;
    public int MarkCount=>(int)Math.Ceiling(Length/Spacing);
    public double Mark(int index)=>Math.Min(index*Spacing,Length);

    private static readonly TimedSection?[] Sections=RoadBook.Roads.Select((road,i)=>
        road.IsClimb ? new TimedSection(i,road.Base,road.Length,100) :
        i==UrbanRoads.Skyline ? new TimedSection(i,UrbanRoads.Foot,UrbanRoads.Summit,50) :
        i<8 ? new TimedSection(i,200,600,25) :
        new Way(i,1).Loop ? new TimedSection(i,200,1200,50) : null).ToArray();
    public static TimedSection? For(int link)=>(uint)link<Sections.Length ? Sections[link] : null;
}

public sealed record Passage(int Link,double[] Times,double Watts)
{
    public double Seconds=>Times[^1];
    public bool Valid()
    {
        if(TimedSection.For(Link) is not {} s || Times.Length!=s.MarkCount ||
            !double.IsFinite(Watts) || Watts is <0 or >3000) return false;
        double previous=0;
        foreach(double t in Times)
        {
            if(!double.IsFinite(t) || t<=previous) return false;
            previous=t;
        }
        return true;
    }

    // Only the time of the reference is interpolated between recorded gates.
    public double At(double metres)
    {
        var section=TimedSection.For(Link)!;
        if(metres<=0) return 0;
        if(metres>=section.Length) return Seconds;
        int i=(int)(metres/section.Spacing);
        double start=i==0 ? 0 : Times[i-1];
        return start+(Times[i]-start)*(metres-section.Mark(i))/(section.Mark(i+1)-section.Mark(i));
    }

    public double DistanceAt(double seconds)
    {
        var s=TimedSection.For(Link)!;
        if(seconds<=0) return 0;
        if(seconds>=Seconds) return s.Length;
        int i=Array.BinarySearch(Times,seconds);
        if(i>=0) return s.Mark(i+1);
        i=~i;
        double start=i==0 ? 0 : Times[i-1];
        return s.Mark(i)+(s.Mark(i+1)-s.Mark(i))*(seconds-start)/(Times[i]-start);
    }
}

public enum TimingPhase { Approach, Running, Complete }

public sealed record SectionTiming(TimedSection Section,TimingPhase Phase,double Metres,double Seconds,
    double Watts,double? Best,double? Gap,double? ReferenceMetres=null)
{
    public bool Improved=>Phase==TimingPhase.Complete && Gap<0;
}

// A fresh watch per ride and measurement source. Advancing one recorded second
// never sends a trainer command. Interrupted efforts cannot set records.
public sealed class SectionWatch
{
    private readonly Dictionary<int,Passage> records=[];
    private TimedSection? current;
    private double elapsed,energy;
    private double[] marks=[];
    private int index,hold;
    public SectionTiming? Display {get; private set;}

    public SectionWatch(IEnumerable<Passage> best)
    {
        foreach(var p in best)
            if(p.Valid() && (!records.TryGetValue(p.Link,out var old) || p.Seconds<old.Seconds))
                records[p.Link]=p;
    }

    public void Interrupt()
    {
        current=null;
        Display=null;
        hold=0;
    }

    public Passage? Advance(CircuitPosition from,CircuitPosition to,double? watts)
    {
        if(from.Path is not {Sign:1} before || to.Path is not {} after ||
            TimedSection.For(before.Link) is not {} section || watts is not double w ||
            !double.IsFinite(w) || w is <0 or >3000)
        {
            if(hold>0) hold--; else Interrupt();
            return null;
        }
        if(hold>0) {hold--;return null;}
        double start=before.Offset-section.Start;
        // An automatic turn at the summit has already changed Sign to -1.
        double travelled=to.Metres-from.Metres;
        double end=after.Sign==1 ? after.Offset-section.Start : start+travelled;
        if(after.Link!=before.Link || !double.IsFinite(start+end+travelled) || travelled<0 ||
           (after.Sign<0 && (!section.Mountain || end<section.Length-1e-6)) || end<start ||
           Math.Abs(end-start-travelled)>.001)
        {
            Interrupt();
            return null;
        }
        var best=records.GetValueOrDefault(before.Link);
        if(end<=0)
        {
            Interrupt();
            if(end>=-200) Display=new(section,TimingPhase.Approach,end,0,0,best?.Seconds,null);
            return null;
        }
        if(start<=0)
        {
            current=section;
            marks=new double[section.MarkCount];
            index=0;
            elapsed=energy=0;
        }
        if(current!=section)
        {
            Interrupt();
            return null;
        }
        // Split a sample at the actual crossing. Count a second spent stationary
        // inside the segment, and weight the first and final watts proportionally.
        double first=Math.Max(0,start);
        bool crossed=end>=section.Length-1e-6;
        double distance=crossed ? section.Length : end;
        double span=travelled>0 ? Math.Clamp((distance-first)/travelled,0,1) : 1;
        while(index<marks.Length && section.Mark(index+1)<=distance)
        {
            double progress=section.Mark(index+1)-first;
            marks[index++]=elapsed+(travelled>0 ? Math.Clamp(progress/travelled,0,span) : 0);
        }
        elapsed+=span;
        energy+=span*w;
        double mean=energy/Math.Max(.000001,elapsed);
        Display=new(section,crossed ? TimingPhase.Complete : TimingPhase.Running,
            distance,elapsed,mean,best?.Seconds,elapsed-best?.At(distance),best?.DistanceAt(elapsed));
        if(!crossed) return null;
        var result=new Passage(section.Link,marks,mean);
        current=null;
        if(!result.Valid()) { Interrupt();return null; }
        if(best==null || result.Seconds<best.Seconds) records[section.Link]=result;
        hold=10;
        return result;
    }
}
