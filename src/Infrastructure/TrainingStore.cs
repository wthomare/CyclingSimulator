using System.Text.Json;
using CyclingSimulator.Core;
using Microsoft.Data.Sqlite;

namespace CyclingSimulator.Infrastructure;

public sealed record CompletedRide(string Id, string Caption, string Status, int? Rpe,
    string StravaState="Locale",string? StravaId=null,long? Owner=null,bool Simulated=false,string? RemoteId=null);
public sealed record Transfer(string Id, byte[] Fit, string Name, int? Rpe, int Attempts,string? UploadId=null);
public sealed partial class RideStore
{
    private void UpgradeTraining(string folder, int previous)
    {
        if (previous == 2)
        {
            using var backup = new SqliteConnection(new SqliteConnectionStringBuilder {
                DataSource = Path.Combine(folder, $"activities-before-v3-{Guid.NewGuid():N}.sqlite3"), Pooling = false }.ToString());
            backup.Open();
            db.BackupDatabase(backup);
        }
        using var tx = db.BeginTransaction();
        using var sql = Command("""
            CREATE TABLE training(ride_id TEXT PRIMARY KEY REFERENCES ride(id), plan TEXT, progress TEXT, position TEXT,rpe INTEGER);
            CREATE TABLE circuit_sample(ride_id TEXT,slot INTEGER,metres REAL,speed REAL,elevation REAL,
                PRIMARY KEY(ride_id,slot), FOREIGN KEY(ride_id,slot) REFERENCES sample(ride_id,slot));
            CREATE TABLE transfer(ride_id TEXT PRIMARY KEY REFERENCES ride(id), fit BLOB NOT NULL, name TEXT NOT NULL,
                state TEXT NOT NULL, attempts INTEGER NOT NULL DEFAULT 0, after_utc INTEGER NOT NULL DEFAULT 0, remote_id TEXT);
            PRAGMA user_version=3;
            """);
        sql.Transaction = tx;
        sql.ExecuteNonQuery();
        tx.Commit();
    }

    public (TrainingPlan? Plan, TrainingProgress Progress, CircuitPosition Position) LoadTraining(string id)
    {
        using var cmd = Command("SELECT plan,progress,position FROM training WHERE ride_id=$id", ("$id",id));
        using var r = cmd.ExecuteReader();
        if (!r.Read()) return (null,new(),new());
        T? Read<T>(int i) => r.IsDBNull(i) ? default : JsonSerializer.Deserialize<T>(r.GetString(i));
        return (Read<TrainingPlan>(0),Read<TrainingProgress>(1) ?? new(),Read<CircuitPosition>(2) ?? new());
    }

    public void SavePosition(string id, CircuitPosition position)
    {
        using var cmd=Command("UPDATE training SET position=$pos WHERE ride_id=$id",("$id",id),("$pos",JsonSerializer.Serialize(position)));
        cmd.ExecuteNonQuery();
    }

    public void SaveProgress(string id, TrainingProgress progress)
    {
        using var cmd = Command("UPDATE training SET progress=$p WHERE ride_id=$id", ("$id",id), ("$p",JsonSerializer.Serialize(progress)));
        cmd.ExecuteNonQuery();
    }

    public List<CompletedRide> Finished()
    {
        using var cmd = Command("""
            SELECT r.id,r.started_utc,r.source,coalesce(t.state,'Locale'),w.rpe,w.plan,w.progress,w.position,coalesce(s.state,'Locale'),s.remote_id,s.owner,t.remote_id
            FROM ride r LEFT JOIN transfer t ON t.ride_id=r.id LEFT JOIN training w ON w.ride_id=r.id
            LEFT JOIN strava_transfer s ON s.ride_id=r.id
            WHERE r.finished_utc IS NOT NULL ORDER BY r.started_utc DESC
            """);
        using var r = cmd.ExecuteReader();
        var rows = new List<CompletedRide>();
        while (r.Read())
        {
            string caption=$"{DateTimeOffset.FromUnixTimeMilliseconds(r.GetInt64(1)).LocalDateTime:dd/MM/yyyy HH:mm} · {(r.GetString(2)=="Virtual" ? "Simulation" : r.GetString(2))}";
            if (!r.IsDBNull(7) && JsonSerializer.Deserialize<CircuitPosition>(r.GetString(7)) is {} circuit)
                caption+=$" · {(circuit.Path is {} nav ? RoadBook.Routes[nav.Route].Name : "Anneau")} · {circuit.Metres/1000:F2} km · D+ {circuit.Ascent:F0} m";
            if (!r.IsDBNull(5) && !r.IsDBNull(6) && JsonSerializer.Deserialize<TrainingProgress>(r.GetString(6)) is {} p)
                caption+=$" · {p.Passed}/{p.Scored} intervalles réussis";
            rows.Add(new(r.GetString(0),caption,r.GetString(3),r.IsDBNull(4) ? null : r.GetInt32(4),
                r.GetString(8),r.IsDBNull(9) ? null : r.GetString(9),r.IsDBNull(10) ? null : r.GetInt64(10),
                r.GetString(2)!=nameof(MeasurementSource.Bluetooth),r.IsDBNull(11) ? null : r.GetString(11)));
        }
        return rows;
    }

    public void Rate(string id, int? rpe)
    {
        if (rpe is < 1 or > 10) throw new ArgumentOutOfRangeException(nameof(rpe));
        using var cmd = Command("""
            INSERT INTO training(ride_id,rpe) SELECT id,$r FROM ride WHERE id=$id AND finished_utc IS NOT NULL
            AND NOT EXISTS(SELECT 1 FROM transfer WHERE ride_id=$id)
            ON CONFLICT(ride_id) DO UPDATE SET rpe=$r
            """, ("$id",id), ("$r",rpe));
        cmd.ExecuteNonQuery();
    }

    public void Queue(string id)
    {
        using var exists = Command("SELECT state FROM transfer WHERE ride_id=$id", ("$id",id));
        if (exists.ExecuteScalar() is string previous)
        {
            if (previous is "Autorisation requise" or "Envoi refusé" or "Réponse à vérifier" or "Fichier refusé")
            {
                using var retry = Command("UPDATE transfer SET state='En attente',after_utc=0,attempts=0 WHERE ride_id=$id", ("$id",id));
                retry.ExecuteNonQuery();
            }
            return;
        }
        var (plan,_,_) = LoadTraining(id);
        var fit = ActivityFile(id);
        using var cmd = Command("INSERT INTO transfer(ride_id,fit,name,state) VALUES($id,$fit,$name,'En attente')",
            ("$id",id), ("$fit",fit), ("$name",plan?.Name ?? "Sortie vélo"));
        cmd.ExecuteNonQuery();
    }

    public Transfer? NextTransfer(DateTimeOffset now)
    {
        using var cmd = Command("""
            SELECT t.ride_id,t.fit,t.name,w.rpe,t.attempts FROM transfer t LEFT JOIN training w ON w.ride_id=t.ride_id
            WHERE state='En attente' AND after_utc<=$now ORDER BY after_utc LIMIT 1
            """, ("$now",now.ToUnixTimeSeconds()));
        using var r = cmd.ExecuteReader();
        return r.Read() ? new(r.GetString(0),(byte[])r[1],r.GetString(2),r.IsDBNull(3) ? null : r.GetInt32(3),r.GetInt32(4)) : null;
    }

    // The writer is exclusive. Persist the reservation before any HTTP request.
    // NextTransfer remains a non-mutating preview for diagnostics.
    public Transfer? ClaimTredict(DateTimeOffset now)
    {
        var job=NextTransfer(now);
        if(job is null) return null;
        using var reserve=Command("UPDATE transfer SET state='Envoi en cours' WHERE ride_id=$id AND state='En attente'",
            ("$id",job.Id));
        return reserve.ExecuteNonQuery()==1 ? job : null;
    }

    public void SetTransfer(string id, UploadResult result, DateTimeOffset retry)
    {
        using var cmd = Command("UPDATE transfer SET state=$state,remote_id=$remote,after_utc=$retry,attempts=attempts+1 WHERE ride_id=$id AND state IN ('En attente','Envoi en cours')",
            ("$id",id), ("$state",result.State), ("$remote",result.RemoteId), ("$retry",retry.ToUnixTimeSeconds()));
        cmd.ExecuteNonQuery();
    }
}
