using CyclingSimulator.Core;
using Microsoft.Data.Sqlite;

namespace CyclingSimulator.Infrastructure;

public sealed record SavedRide(string Id, long Samples, long LastSlot, MeasurementSource Source = MeasurementSource.Virtual);
public sealed record RideSummary(DateTimeOffset Started, MeasurementSource Source, long Seconds,
    double? AverageWatts, double? PeakWatts, double? AverageBpm, double? DistanceKm, double? CircuitKm=null);
public sealed record PairedSensors(string TrainerId, string TrainerName, string? HeartId, string? HeartName);

public sealed partial class RideStore : IDisposable
{
    private static readonly Lazy<bool> Provider = new(() =>
    {
        SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_winsqlite3());
        return true;
    });

    private readonly FileStream writerLock;
    private readonly SqliteConnection db;

    public RideStore(string folder)
    {
        _ = Provider.Value;
        Directory.CreateDirectory(folder);
        writerLock = new FileStream(Path.Combine(folder, "ride.writer"), FileMode.OpenOrCreate,
            FileAccess.ReadWrite, FileShare.None);
        db = new SqliteConnection(new SqliteConnectionStringBuilder
        {
            DataSource = Path.Combine(folder, "activities.sqlite3"), Pooling = false
        }.ToString());
        try
        {
            db.Open();
            using var version = Command("PRAGMA user_version");
            var schema = Convert.ToInt32(version.ExecuteScalar());
            if (schema is < 0 or > 5) throw new InvalidDataException("Version de la base non prise en charge.");
            using var settings = Command("PRAGMA foreign_keys=ON; PRAGMA journal_mode=WAL; PRAGMA synchronous=FULL;");
            settings.ExecuteNonQuery();
            if (schema == 0)
            {
                using var tx = db.BeginTransaction();
                using var create = Command("""
                    CREATE TABLE ride(id TEXT PRIMARY KEY, started_utc INTEGER NOT NULL, finished_utc INTEGER);
                    CREATE TABLE profile(id INTEGER PRIMARY KEY CHECK(id=1), height_cm REAL NOT NULL,
                        mass_kg REAL NOT NULL, avatar TEXT NOT NULL, ftp_w INTEGER NOT NULL,
                        resting_bpm INTEGER NOT NULL, maximum_bpm INTEGER NOT NULL);
                    CREATE UNIQUE INDEX one_open ON ride((1)) WHERE finished_utc IS NULL;
                    CREATE TABLE sample(ride_id TEXT REFERENCES ride(id), slot INTEGER NOT NULL,
                        utc_ms INTEGER NOT NULL, watts REAL, cadence REAL, speed_kph REAL, bpm INTEGER,
                        source TEXT NOT NULL, mode TEXT NOT NULL, target REAL NOT NULL,
                        PRIMARY KEY(ride_id,slot));
                    PRAGMA user_version=1;
                    """);
                create.Transaction = tx;
                create.ExecuteNonQuery();
                tx.Commit();
            }
            if (schema < 2)
            {
                if (schema == 1)
                {
                    using var backup = new SqliteConnection(new SqliteConnectionStringBuilder
                    {
                        DataSource = Path.Combine(folder, $"activities-before-v2-{Guid.NewGuid():N}.sqlite3"), Pooling = false
                    }.ToString());
                    backup.Open();
                    db.BackupDatabase(backup);
                }
                using var tx = db.BeginTransaction();
                using var upgrade = Command("""
                    ALTER TABLE ride ADD COLUMN source TEXT NOT NULL DEFAULT 'Virtual';
                    CREATE TABLE sample_v2(ride_id TEXT REFERENCES ride(id), slot INTEGER NOT NULL,
                        utc_ms INTEGER NOT NULL, watts REAL, cadence REAL, speed_kph REAL, bpm INTEGER,
                        source TEXT NOT NULL, mode TEXT NOT NULL, target REAL,
                        PRIMARY KEY(ride_id,slot));
                    INSERT INTO sample_v2 SELECT ride_id,slot,utc_ms,watts,cadence,speed_kph,bpm,source,mode,target FROM sample;
                    DROP TABLE sample;
                    ALTER TABLE sample_v2 RENAME TO sample;
                    CREATE INDEX recent_ride ON ride(started_utc DESC) WHERE finished_utc IS NOT NULL;
                    PRAGMA user_version=2;
                    """);
                upgrade.Transaction = tx;
                upgrade.ExecuteNonQuery();
                tx.Commit();
            }
            using var preferences = Command("""
                CREATE TABLE IF NOT EXISTS paired_sensors(id INTEGER PRIMARY KEY CHECK(id=1),
                    trainer_id TEXT NOT NULL, trainer_name TEXT NOT NULL, heart_id TEXT, heart_name TEXT)
                """);
            preferences.ExecuteNonQuery();
            if (schema < 3) UpgradeTraining(folder, schema);
            if (schema < 4) UpgradeSync(folder,schema);
            if (schema < 5) UpgradeSections(folder,schema);
            using var interrupted=Command("""
                UPDATE strava_transfer SET state='Réponse à vérifier' WHERE state='Envoi en cours';
                UPDATE transfer SET state='Réponse à vérifier' WHERE state='Envoi en cours';
                """);
            interrupted.ExecuteNonQuery();
        }
        catch { Dispose(); throw; }
    }

    private SqliteCommand Command(string sql, params (string Name, object? Value)[] values)
    {
        var cmd = db.CreateCommand();
        cmd.CommandText = sql;
        foreach (var (name, value) in values) cmd.Parameters.AddWithValue(name, value ?? DBNull.Value);
        return cmd;
    }

    public AthleteProfile? LoadProfile()
    {
        using var cmd = Command("SELECT height_cm,mass_kg,avatar,ftp_w,resting_bpm,maximum_bpm FROM profile WHERE id=1");
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? new(reader.GetDouble(0), reader.GetDouble(1), reader.GetString(2),
            reader.GetInt32(3), reader.GetInt32(4), reader.GetInt32(5)) : null;
    }

    public PairedSensors? LoadSensors()
    {
        using var cmd = Command("SELECT trainer_id,trainer_name,heart_id,heart_name FROM paired_sensors WHERE id=1");
        using var r = cmd.ExecuteReader();
        return r.Read() ? new(r.GetString(0), r.GetString(1), r.IsDBNull(2) ? null : r.GetString(2),
            r.IsDBNull(3) ? null : r.GetString(3)) : null;
    }

    public void SaveSensors(PairedSensors? pair)
    {
        using var cmd = pair is null ? Command("DELETE FROM paired_sensors WHERE id=1")
            : Command("INSERT OR REPLACE INTO paired_sensors VALUES (1,$bike,$name,$hr,$strap)",
                ("$bike",pair.TrainerId), ("$name",pair.TrainerName), ("$hr",pair.HeartId), ("$strap",pair.HeartName));
        cmd.ExecuteNonQuery();
    }

    public void SaveProfile(AthleteProfile profile)
    {
        if (!profile.IsValid) throw new ArgumentException("Profil invalide.", nameof(profile));
        using var cmd = Command("""
            INSERT INTO profile VALUES (1,$height,$mass,$avatar,$ftp,$rest,$max)
            ON CONFLICT(id) DO UPDATE SET height_cm=excluded.height_cm,mass_kg=excluded.mass_kg,
                avatar=excluded.avatar,ftp_w=excluded.ftp_w,resting_bpm=excluded.resting_bpm,maximum_bpm=excluded.maximum_bpm
            """, ("$height",profile.HeightCm), ("$mass",profile.MassKg), ("$avatar",profile.Avatar),
            ("$ftp",profile.FtpWatts), ("$rest",profile.RestingBpm), ("$max",profile.MaximumBpm));
        cmd.ExecuteNonQuery();
    }

    public SavedRide? OpenRide()
    {
        using var cmd = Command("""
            SELECT r.id, count(s.slot), coalesce(max(s.slot),0), r.source
            FROM ride r LEFT JOIN sample s ON s.ride_id=r.id
            WHERE r.finished_utc IS NULL GROUP BY r.id
            """);
        using var reader = cmd.ExecuteReader();
        return reader.Read() ? new(reader.GetString(0), reader.GetInt64(1), reader.GetInt64(2),
            Enum.Parse<MeasurementSource>(reader.GetString(3))) : null;
    }

    public SavedRide Start(DateTimeOffset utc, MeasurementSource source = MeasurementSource.Virtual, TrainingPlan? plan = null, CircuitPosition? initial = null)
    {
        var ride = new SavedRide(Guid.NewGuid().ToString("N"), 0, 0, source);
        using var cmd = Command("INSERT INTO ride(id,started_utc,source) VALUES ($id,$utc,$source)",
            ("$id", ride.Id), ("$utc", utc.ToUnixTimeMilliseconds()), ("$source",source.ToString()));
        using var tx = db.BeginTransaction();
        cmd.Transaction = tx;
        cmd.ExecuteNonQuery();
        using var training = Command("INSERT INTO training(ride_id,plan,position) VALUES ($id,$plan,$pos)", ("$id",ride.Id),
            ("$pos",initial is null ? null : System.Text.Json.JsonSerializer.Serialize(initial)),
            ("$plan",plan == null ? null : System.Text.Json.JsonSerializer.Serialize(plan)));
        training.Transaction = tx;
        training.ExecuteNonQuery();
        tx.Commit();
        return ride;
    }

    // Only the writer thread calls Append. Commands belong to this connection
    // and each execution rebinds every value, including explicit SQL NULLs.
    private SqliteCommand? insertSample,saveCheckpoint,insertPoint;
    internal double LastWriteMs {get;private set;}
    internal long Writes {get;private set;}

    private SqliteCommand Reuse(ref SqliteCommand? cached,string sql,params (string Name,object? Value)[] values)
    {
        if(cached==null)
        {
            cached=Command(sql,values);
            cached.Prepare();
        }
        else
        {
            for(int i=0;i<values.Length;i++)
                cached.Parameters[i].Value=values[i].Value ?? DBNull.Value;
        }
        return cached;
    }

    public bool Append(string id, long slot, DateTimeOffset utc, TrainerSample sample, int? bpm,
        TrainerMode? mode, double? target, TrainingProgress? progress = null, CircuitPosition? circuit = null, int? stepIndex=null, int? prescribed=null, Passage? passage=null)
    {
        long start=System.Diagnostics.Stopwatch.GetTimestamp();
        var cmd=Reuse(ref insertSample,"""
            INSERT INTO sample(ride_id,slot,utc_ms,watts,cadence,speed_kph,bpm,source,mode,target)
            SELECT id,$slot,$utc,$watts,$cadence,$speed,$bpm,$source,$mode,$target FROM ride
            WHERE id=$id AND source=$source AND finished_utc IS NULL ON CONFLICT(ride_id,slot) DO NOTHING
            """, ("$id",id), ("$slot",slot), ("$utc",utc.ToUnixTimeMilliseconds()), ("$watts",sample.Watts),
            ("$cadence",sample.CadenceRpm), ("$speed",sample.SpeedKph), ("$bpm",bpm),
            ("$source",sample.Source.ToString()), ("$mode",mode?.ToString() ?? "FreeRide"), ("$target",target));
        using var tx = db.BeginTransaction();
        cmd.Transaction = tx;
        bool inserted = cmd.ExecuteNonQuery() == 1;
        if (inserted && circuit is not null)
        {
            var checkpoint=Reuse(ref saveCheckpoint,"""
                INSERT INTO training(ride_id,progress,position) VALUES($id,$p,$c)
                ON CONFLICT(ride_id) DO UPDATE SET progress=$p,position=$c
                """, ("$id",id), ("$p",System.Text.Json.JsonSerializer.Serialize(progress)), ("$c",System.Text.Json.JsonSerializer.Serialize(circuit)));
            checkpoint.Transaction = tx;
            checkpoint.ExecuteNonQuery();
            var point=Reuse(ref insertPoint,"INSERT INTO circuit_sample(ride_id,slot,metres,speed,elevation,step_index,prescribed) VALUES($id,$slot,$m,$v,$z,$step,$goal)",
                ("$id",id), ("$slot",slot), ("$m",circuit.Metres), ("$v",circuit.Speed), ("$z",circuit.Height()),("$step",stepIndex),("$goal",prescribed));
            point.Transaction = tx;
            point.ExecuteNonQuery();
            if(passage!=null) SavePassage(tx,id,slot,passage);
        }
        tx.Commit();
        LastWriteMs=System.Diagnostics.Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        Writes++;
        return inserted;
    }

    public void Finish(string id, DateTimeOffset utc)
    {
        using var tx=db.BeginTransaction();
        using var cmd = Command("UPDATE ride SET finished_utc=$utc WHERE id=$id AND finished_utc IS NULL",
            ("$utc",utc.ToUnixTimeMilliseconds()), ("$id",id));
        cmd.Transaction=tx;
        if (cmd.ExecuteNonQuery() != 1) throw new InvalidOperationException("Activité déjà terminée.");
        // Opt-in applies to new Bluetooth recordings only. Build the FIT later, after the ride.
        using var auto=Command("""
            INSERT INTO strava_transfer(ride_id,owner,state)
            SELECT id,owner,'En attente' FROM ride CROSS JOIN strava_preference
            WHERE id=$id AND source='Bluetooth' AND owner>0 AND EXISTS(SELECT 1 FROM sample WHERE ride_id=$id)
            """,("$id",id));
        auto.Transaction=tx;
        auto.ExecuteNonQuery();
        tx.Commit();
    }

    public IReadOnlyList<RideSummary> Recent()
    {
        using var cmd = Command("""
            SELECT r.started_utc,r.source,count(s.slot),avg(s.watts),max(s.watts),avg(s.bpm),
                   sum(s.speed_kph)/3600.0,
                   (SELECT c.metres/1000.0 FROM circuit_sample c WHERE c.ride_id=r.id ORDER BY c.slot DESC LIMIT 1)
            FROM (SELECT * FROM ride WHERE finished_utc IS NOT NULL ORDER BY started_utc DESC LIMIT 5) r
            LEFT JOIN sample s ON s.ride_id=r.id GROUP BY r.id ORDER BY r.started_utc DESC
            """);
        using var reader = cmd.ExecuteReader();
        var rows = new List<RideSummary>();
        double? Number(int i) => reader.IsDBNull(i) ? null : reader.GetDouble(i);
        while (reader.Read()) rows.Add(new(DateTimeOffset.FromUnixTimeMilliseconds(reader.GetInt64(0)),
            Enum.Parse<MeasurementSource>(reader.GetString(1)), reader.GetInt64(2), Number(3), Number(4), Number(5), Number(6), Number(7)));
        return rows;
    }

    public void Dispose()
    {
        try
        {
            insertSample?.Dispose();
            saveCheckpoint?.Dispose();
            insertPoint?.Dispose();
        }
        finally { try { db.Dispose(); } finally { writerLock.Dispose(); } }
    }
}
