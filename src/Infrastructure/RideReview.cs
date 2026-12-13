using System.Text.Json;
using CyclingSimulator.Core;

namespace CyclingSimulator.Infrastructure;

public sealed record StepReview(Interval Plan,bool Completed,int Seconds,double Metres,double? Adjusted,
    double? Actual,double? Cadence,int Hits,int Missing)
{
    public bool? Passed=>Completed && Plan.Watts!=null && Seconds>0 ? Hits>=.8*Seconds : null;
}
public sealed record RideReview(string Name,int Active,double? Watts,double? Cadence,double? Pulse,
    int Missing,StepReview[] Steps,bool Legacy,bool Planned)
{
    public TimedResult[] Results {get;init;}=[];
}

public sealed partial class RideStore
{
    public static RideReview Review(string folder,string id,CancellationToken cancel)
    {
        using var db=ReadOnly(folder);
        using var cmd=db.CreateCommand();
        cmd.Parameters.AddWithValue("$id",id);
        cmd.CommandText="""
            SELECT w.plan,w.progress,count(s.slot),avg(s.watts),avg(s.cadence),avg(s.bpm),count(s.slot)-count(s.watts)
            FROM ride r LEFT JOIN training w ON w.ride_id=r.id LEFT JOIN sample s ON s.ride_id=r.id
            WHERE r.id=$id AND r.finished_utc IS NOT NULL GROUP BY r.id
            """;
        TrainingPlan? plan;
        TrainingProgress? progress;
        RideReview review;
        using(var reader=cmd.ExecuteReader())
        {
            if(!reader.Read()) throw new InvalidDataException();
            plan=reader.IsDBNull(0) ? null : JsonSerializer.Deserialize<TrainingPlan>(reader.GetString(0));
            progress=reader.IsDBNull(1) ? null : JsonSerializer.Deserialize<TrainingProgress>(reader.GetString(1));
            double? Number(int i)=>reader.IsDBNull(i) ? null : reader.GetDouble(i);
            review=new(plan?.Name ?? "Sortie libre",reader.GetInt32(2),Number(3),Number(4),Number(5),
                reader.GetInt32(6),[],false,plan?.TredictId!=null);
        }
        if(plan==null) return review with {Results=Results(db,id,cancel)};
        // Actual target for every second, including any intensity adjustments.
        cmd.CommandText="""
            SELECT c.step_index,count(*),max(c.metres),avg(c.prescribed),avg(s.watts),avg(s.cadence),
                sum(CASE WHEN abs(s.watts-c.prescribed)<=0.1*c.prescribed THEN 1 ELSE 0 END),
                count(*)-count(s.watts)
            FROM circuit_sample c JOIN sample s ON c.ride_id=s.ride_id AND c.slot=s.slot
            WHERE c.ride_id=$id GROUP BY c.step_index ORDER BY c.step_index
            """;
        var rows=plan.Steps.Select(step=>new StepReview(step,false,0,0,null,null,null,0,0)).ToArray();
        using var r=cmd.ExecuteReader();
        double start=0;
        int count=0;
        while(r.Read())
        {
            cancel.ThrowIfCancellationRequested();
            if(r.IsDBNull(0)) return review with {Legacy=true};
            int i=r.GetInt32(0);
            count+=r.GetInt32(1);
            if(i<0 || i>=rows.Length) continue;
            double? Get(int col)=>r.IsDBNull(col)?null:r.GetDouble(col);
            double end=Get(2)??start;
            rows[i]=new(plan.Steps[i],progress?.Index>i,r.GetInt32(1),end-start,Get(3),Get(4),Get(5),r.GetInt32(6),r.GetInt32(7));
            start=end;
        }
        return count==review.Active ? review with {Steps=rows} : review with {Legacy=true};
    }
}
