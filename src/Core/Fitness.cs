namespace CyclingSimulator.Core;

public readonly record struct Observation(long Slot, long UtcMs, double? Watts, int? Bpm, bool Erg=false, double? AppliedWatts=null);
public sealed record Effort(int Seconds, double?[] Curve, double? Normalized, double? Intensity,
    double? Stress, int[] PowerZones, int[] HeartZones, int? Proposal)
{
    public RideQuality Quality {get;init;}=new();
}
public sealed record Activity(DateTimeOffset Start, string Name, bool Simulated, double? Metres,
    double? Ascent, Effort Results, bool FreePower=false,int? Rpe=null);
public enum Period { Week, Month, Year, All, Days30, Days90, Days365 }

public static class Fitness
{
    public static ReadOnlySpan<int> Durations => [1,5,15,30,60,120,300,600,1200,1800,3600,5400,7200];
    public static DateTime Since(DateTime today, Period period) => period switch {
        Period.Week => today.Date.AddDays(-((int)today.DayOfWeek+6)%7),
        Period.Days30 => today.Date.AddDays(-29),
        Period.Days90 => today.Date.AddDays(-89),
        Period.Days365 => today.Date.AddDays(-364),
        Period.Month => new(today.Year,today.Month,1),
        Period.Year => new(today.Year,1,1),
        _ => DateTime.MinValue
    };

    // Compare independent free rides on different days. Exclude imports without a known control mode.
    public static int? Trend(IEnumerable<Activity> history,DateTime today,int ftp)
    {
        if(ftp<=0) return null;
        var evidence=history.Where(r=>r.FreePower && !r.Simulated && r.Results.Normalized.HasValue &&
            r.Start.LocalDateTime>=Since(today,Period.Days30) && r.Start.LocalDateTime<today.Date.AddDays(1) &&
            r.Results.Curve[6]>ftp*1.1 && r.Results.Curve[8]*.95>=ftp*1.03)
            .GroupBy(r=>r.Start.LocalDateTime.Date)
            .Select(day=>day.Max(r=>r.Results.Curve[8]!.Value))
            .OrderDescending().Take(2).ToArray();
        if(evidence.Length!=2) return null;
        int suggested=(int)Math.Round(evidence[1]*.95);
        return suggested>ftp && suggested<=1000 ? suggested : null;
    }

    public static TrainingPlan Protocol(int ftp, FtpTest test)
    {
        if(ftp<=0 || test==FtpTest.None) throw new ArgumentOutOfRangeException();
        int warm=Math.Clamp((int)(ftp*.55),1,200);
        if(test==FtpTest.Twenty)
            return new("FTP · 20 minutes", [new("Échauffement",570,false,warm),new("Transition libre",30,false,null),
                new("20 min libres",1200,false,null),new("Retour au calme",300,false,null)],ftp,test);
        var steps=new List<Interval> { new("Échauffement",300,false,warm) };
        int increment=Math.Clamp(ftp/12,5,20);
        for(int w=warm+increment;w<=350;w+=increment)
            steps.Add(new($"Palier {steps.Count}",60,false,w));
        steps.Add(new("Retour au calme",300,false,null));
        return new("FTP · Rampe",steps.ToArray(),ftp,test);
    }

    private static int Zone(double ratio,ReadOnlySpan<double> limits)
    {
        int i=0;
        while(i<limits.Length && ratio>limits[i]) i++;
        return i;
    }

    // One cumulative sum per second in a bounded ring. Never join two sides of a pause.
    public static Effort Analyse(IEnumerable<Observation> rows,AthleteProfile? profile,int? ftp,
        TrainingPlan? protocol=null,int? reportedSeconds=null)
    {
        // Only indices written since the latest gap may be read. The ring
        // length is fixed even if the pool returns a larger buffer.
        int length=Durations[^1]+1;
        var buffer=System.Buffers.ArrayPool<double>.Shared.Rent(length);
        try { return AnalyseRows(rows,profile,ftp,protocol,reportedSeconds,buffer.AsSpan(0,length)); }
        finally { System.Buffers.ArrayPool<double>.Shared.Return(buffer,clearArray:true); }
    }

    private static Effort AnalyseRows(IEnumerable<Observation> rows,AthleteProfile? profile,int? ftp,
        TrainingPlan? protocol,int? reportedSeconds,Span<double> sums)
    {
        var curve=new double?[Durations.Length];
        int[] power=new int[7],heart=new int[5];
        int run=0,total=0,missing=0,windows=0;
        double fourth=0,peak=0;
        int from=protocol?.Test switch {
            FtpTest.Twenty => (int)protocol.Steps.Take(2).Sum(s=>s.Length),
            FtpTest.Ramp => (int)protocol.Steps[0].Length,
            _ => 0
        };
        int until=from==0 ? 0 : (int)protocol!.Steps.SkipLast(1).Sum(s=>s.Length);
        bool interrupted=false;
        Observation? previous=null;
        var quality=new QualityAccumulator();
        foreach(var sample in rows)
        {
            total++;
            bool gap=previous is {} p && (sample.Slot!=p.Slot+1 || sample.UtcMs-p.UtcMs is <=0 or >1600);
            previous=sample;
            quality.Add(sample,gap,total);
            bool testing=total>from && total<=until;
            if(profile is {IsValid:true} && sample.Bpm is >0 and <=255)
                heart[Zone((sample.Bpm.Value-profile.RestingBpm)/(double)(profile.MaximumBpm-profile.RestingBpm),[.6,.7,.8,.9])]++;
            if(gap) run=0;
            if(testing && gap && total>from+1) interrupted=true;
            if(testing && protocol!.Test==FtpTest.Twenty && sample.Erg) interrupted=true;
            if(sample.Watts is not (>=0 and <=3000))
            {
                run=0;
                missing++;
                if(testing) interrupted=true;
                continue;
            }
            double w=sample.Watts.Value;
            if(profile is {IsValid:true}) power[Zone(w/profile.FtpWatts,[.55,.75,.9,1.05,1.2,1.5])]++;
            if(run==0) sums[0]=0;
            double sum=sums[run%sums.Length]+w;
            sums[++run%sums.Length]=sum;
            for(int i=0;i<curve.Length && Durations[i]<=run;i++)
            {
                int n=Durations[i];
                double mean=(sum-sums[(run-n)%sums.Length])/n;
                curve[i]=Math.Max(curve[i]??0,mean);
                if(n==30) { double square=mean*mean; fourth+=square*square; windows++; }
                if(testing && total-from>=n && n==(protocol!.Test==FtpTest.Ramp ? 60 : 1200))
                    peak=Math.Max(peak,mean);
            }
        }
        int seconds=reportedSeconds ?? total;
        double? np=windows>0 && missing==0 && seconds==total ? Math.Pow(fourth/windows,.25) : null;
        double? intensity=ftp>0 ? np/ftp : null;
        double? stress=intensity*intensity*seconds/36;
        int? proposal=null;
        if(!interrupted && peak>0 && (protocol?.Test==FtpTest.Twenty || total>=from+180))
        {
            int estimate=(int)Math.Round(peak*(protocol?.Test==FtpTest.Twenty ? .95 : .75));
            if(estimate is >0 and <=1000) proposal=estimate;
        }
        return new(seconds,curve,np,intensity,stress,power,heart,proposal)
            {Quality=quality.Finish(seconds)};
    }
}
