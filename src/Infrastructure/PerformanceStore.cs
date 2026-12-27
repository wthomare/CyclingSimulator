using System.Text.Json;
using CyclingSimulator.Core;
using Microsoft.Data.Sqlite;

namespace CyclingSimulator.Infrastructure;

internal sealed record ImportedRide(string Id,DateTimeOffset Start,string Credit,int Seconds,
    double? Metres,double? Ascent,double?[] Power,int?[] Heart)
{
    internal IEnumerable<Observation> Measurements()
    {
        for(int i=0;i<Math.Max(Power.Length,Heart.Length);i++)
            yield return new(i,i*1000L,Power.ElementAtOrDefault(i),Heart.ElementAtOrDefault(i));
    }
}

// Completed local rides cannot acquire more samples. Keep only the derived
// effort for this folder/profile, never a cursor, connection or imported file.
public sealed class PerformanceCache(string folder,AthleteProfile? profile)
{
    private readonly object gate=new();
    private readonly Dictionary<string,(Effort Result,bool Erg)> entries=[];
    private const int Capacity=2048;
    public bool Matches(string path,AthleteProfile? athlete)=>folder==path && profile==athlete;
    private static Effort Copy(Effort result)=>result with {
        Curve=[..result.Curve],PowerZones=[..result.PowerZones],HeartZones=[..result.HeartZones]
    };
    public int Count { get { lock(gate) return entries.Count; } }

    internal bool TryRead(string id,out Effort effort,out bool erg)
    {
        lock(gate)
        {
            if(entries.TryGetValue(id,out var item))
            {
                effort=Copy(item.Result);
                erg=item.Erg;
                return true;
            }
        }
        effort=null!;
        erg=false;
        return false;
    }

    internal void Remember(string id,Effort effort,bool erg)
    {
        lock(gate) if(entries.Count<Capacity) entries.TryAdd(id,(Copy(effort),erg));
    }
}

public sealed partial class RideStore
{
    private static SqliteConnection ReadOnly(string folder)
    {
        _=Provider.Value;
        var connection=new SqliteConnection(new SqliteConnectionStringBuilder {
            DataSource=Path.Combine(folder,"activities.sqlite3"),Pooling=false,Mode=SqliteOpenMode.ReadOnly }.ToString());
        connection.Open();
        return connection;
    }

    internal static HashSet<string> Uploaded(string folder)
    {
        using var connection=ReadOnly(folder);
        using var command=connection.CreateCommand();
        command.CommandText="SELECT remote_id FROM transfer WHERE remote_id IS NOT NULL";
        using var reader=command.ExecuteReader();
        var ids=new HashSet<string>();
        while(reader.Read()) ids.Add(reader.GetString(0));
        return ids;
    }

    public static Activity[] Performance(string folder,AthleteProfile? profile,CancellationToken cancel)
        => ReadPerformance(folder,profile,cancel).Activities;

    public static (Activity[] Activities,int UnreadableImports) ReadPerformance(
        string folder,AthleteProfile? profile,CancellationToken cancel,PerformanceCache? summaries=null)
    {
        cancel.ThrowIfCancellationRequested();
        if(summaries?.Matches(folder,profile)==false) summaries=null;
        int unreadable=0;
        using var db=ReadOnly(folder);
        using var query=db.CreateCommand();
        query.CommandText="""
            SELECT r.id,r.started_utc,r.source,w.plan,w.position,w.rpe
            FROM ride r LEFT JOIN training w ON w.ride_id=r.id
            WHERE r.finished_utc IS NOT NULL ORDER BY r.started_utc DESC
            """;
        List<(string Id,DateTimeOffset Date,bool Sim,TrainingPlan? Plan,CircuitPosition? End,int? Rpe)> headers=[];
        using(var reader=query.ExecuteReader())
        {
            while(reader.Read())
            {
                cancel.ThrowIfCancellationRequested();
                headers.Add((reader.GetString(0),DateTimeOffset.FromUnixTimeMilliseconds(reader.GetInt64(1)),
                    reader.GetString(2)!=nameof(MeasurementSource.Bluetooth),
                    reader.IsDBNull(3) ? null : JsonSerializer.Deserialize<TrainingPlan>(reader.GetString(3)),
                    reader.IsDBNull(4) ? null : JsonSerializer.Deserialize<CircuitPosition>(reader.GetString(4)),
                    reader.IsDBNull(5) ? null : reader.GetInt32(5)));
            }
        }
        var rides=new List<Activity>();
        query.CommandText="SELECT slot,utc_ms,watts,bpm,mode=$erg,target FROM sample WHERE ride_id=$id ORDER BY slot";
        query.Parameters.AddWithValue("$erg",nameof(TrainerMode.ErgWatts));
        var id=query.Parameters.Add("$id",SqliteType.Text);
        bool erg=false;
        IEnumerable<Observation> Rows()
        {
            using var r=query.ExecuteReader();
            while(r.Read())
            {
                cancel.ThrowIfCancellationRequested();
                bool controlled=r.GetBoolean(4);
                erg|=controlled;
                yield return new(r.GetInt64(0),r.GetInt64(1),r.IsDBNull(2)?null:r.GetDouble(2),r.IsDBNull(3)?null:r.GetInt32(3),controlled,
                    controlled && !r.IsDBNull(5) ? r.GetDouble(5) : null);
            }
        }
        foreach(var h in headers)
        {
            cancel.ThrowIfCancellationRequested();
            Effort effort;
            if(summaries==null || !summaries.TryRead(h.Id,out effort,out erg))
            {
                id.Value=h.Id;
                erg=false;
                effort=Fitness.Analyse(Rows(),profile,h.End?.FtpAtStart ?? h.Plan?.Ftp,h.Sim ? null : h.Plan);
                summaries?.Remember(h.Id,effort,erg);
            }
            rides.Add(new(h.Date,h.Plan?.Name ?? "Sortie libre",h.Sim,h.End?.Metres,h.End?.Ascent,effort,!erg && !h.Sim && h.Plan==null,h.Rpe));
        }
        var cache=Path.Combine(folder,"imports");
        if(Directory.Exists(cache))
        {
            var known=Uploaded(folder);
            foreach(string path in Directory.EnumerateFiles(cache,"*.json"))
            {
                cancel.ThrowIfCancellationRequested();
                ImportedRide? a;
                try
                {
                    using var input=File.OpenRead(path);
                    a=JsonSerializer.Deserialize<ImportedRide>(input);
                }
                catch(Exception error) when(error is IOException or UnauthorizedAccessException or JsonException)
                {
                    unreadable++;
                    continue;
                }
                if(a is not {Id.Length:>0,Credit.Length:>0,Seconds:>=0,Power:not null,Heart:not null} ||
                   (a.Power.Length!=0 && a.Power.Length!=a.Seconds) ||
                   (a.Heart.Length!=0 && a.Heart.Length!=a.Seconds))
                {
                    unreadable++;
                    continue;
                }
                if(known.Add(a.Id)) rides.Add(new(a.Start,a.Credit,false,a.Metres,a.Ascent,
                    Fitness.Analyse(a.Measurements(),profile,null,reportedSeconds:a.Seconds)));
            }
        }
        return (rides.OrderByDescending(r=>r.Start).ToArray(),unreadable);
    }
}
