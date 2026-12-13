namespace CyclingSimulator.Core;

public sealed record RideQuality(double? VariationPercent=null,double? WattsPerBeat=null,
    double? DriftPercent=null,int ErgSeconds=0,int ErgHits=0,int PairedSeconds=0,int? DriftStart=null);

// Only completed, continuous minutes enter the rolling comparison. Keep 20 minutes
// of sums, not the entire ride. A gap resets the window but not the session totals.
internal sealed class QualityAccumulator
{
    private readonly record struct Minute(double Watts,double Beats,double Squares);
    private readonly Minute[] window=new Minute[20];
    private int valid,paired,erg,hits,seconds,minutes;
    private double sum,squares,pairedPower,pulse,watts,beats,energy;
    private double? drift;
    private int? start;

    public void Add(Observation row,bool gap,int elapsed)
    {
        bool power=row.Watts is >=0 and <=3000;
        double w=power ? row.Watts!.Value : 0;
        if(row.Erg && row.AppliedWatts is >0 and <=3000)
        {
            erg++;
            if(power && Math.Abs(w-row.AppliedWatts.Value)<=.10*row.AppliedWatts.Value) hits++;
        }
        if(power) { valid++; sum+=w; squares+=w*w; }
        bool pair=power && row.Bpm is >0 and <=255;
        if(pair) { paired++; pairedPower+=w; pulse+=row.Bpm!.Value; }
        if(elapsed<=300 || drift.HasValue) return;
        if(!pair || gap)
        {
            minutes=seconds=0;
            watts=beats=energy=0;
            if(!pair) return;
        }
        watts+=w; beats+=row.Bpm!.Value; energy+=w*w;
        if(++seconds<60) return;
        window[minutes++%20]=new(watts,beats,energy);
        seconds=0;
        watts=beats=energy=0;
        if(minutes<20) return;
        double first=0,last=0,heartA=0,heartB=0,sq=0;
        for(int i=0;i<20;i++)
        {
            var m=window[(minutes+i)%20];
            if(i<10) { first+=m.Watts; heartA+=m.Beats; }
            else { last+=m.Watts; heartB+=m.Beats; }
            sq+=m.Squares;
        }
        if(first<=0 || Math.Abs(first-last)>.05*first || Variation(first+last,sq,1200)>10) return;
        drift=100*(1-(last/heartB)/(first/heartA));
        start=elapsed-1200;
    }

    private static double Variation(double sum,double squares,int count) =>
        100*Math.Sqrt(Math.Max(0,count*squares/(sum*sum)-1));

    public RideQuality Finish(int duration) => new(
        valid==duration && valid>=30 && sum>0 ? Variation(sum,squares,valid) : null,
        paired>=30 ? pairedPower/pulse : null,drift,erg,hits,paired,start);
}

public sealed record TrainingInsights(double? WeekStress,double? PreviousWeeklyStress,
    int Known,int Rides,int ActiveDays,double? MeanRpe,int Ratings,double?[] Changes)
{
    public double? LoadDifference=>WeekStress-PreviousWeeklyStress;
    public static TrainingInsights Calculate(IEnumerable<Activity> history,DateTime today,bool simulated)
    {
        var end=today.Date.AddDays(1);
        var recent=history.Where(a=>a.Simulated==simulated && a.Start.LocalDateTime>=end.AddDays(-56)
            && a.Start.LocalDateTime<end).ToArray();
        Activity[] Range(int from,int to)=>recent.Where(a=>a.Start.LocalDateTime>=end.AddDays(-from)
            && a.Start.LocalDateTime<end.AddDays(-to)).ToArray();
        var week=Range(7,0);
        var baseline=Range(35,7);
        var current=Range(28,0);
        var previous=Range(56,28);
        static double? Total(Activity[] rows)=>rows.Length>0 && rows.All(a=>a.Results.Stress.HasValue)
            ? rows.Sum(a=>a.Results.Stress) : null;
        double? Change(int index)
        {
            double? before=previous.Max(a=>a.Results.Curve[index]);
            double? after=current.Max(a=>a.Results.Curve[index]);
            return before>0 ? 100*(after/before-1) : null;
        }
        // Avoid projecting a single recent ride onto four weeks of unknown history.
        bool covered=Enumerable.Range(0,4).All(i=>Range(14+7*i,7+7*i).Length>0);
        return new(Total(week),covered ? Total(baseline)/4 : null,week.Count(a=>a.Results.Stress!=null),
            week.Length,week.Select(a=>a.Start.LocalDateTime.Date).Distinct().Count(),
            week.Average(a=>a.Rpe),week.Count(a=>a.Rpe!=null),[Change(4),Change(6),Change(8)]);
    }
}
