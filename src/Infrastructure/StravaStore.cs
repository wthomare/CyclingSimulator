using Microsoft.Data.Sqlite;

namespace CyclingSimulator.Infrastructure;

public sealed partial class RideStore
{
    private void UpgradeSync(string folder,int previous)
    {
        if(previous==3)
        {
            using var backup=new SqliteConnection(new SqliteConnectionStringBuilder {
                DataSource=Path.Combine(folder,$"activities-before-v4-{Guid.NewGuid():N}.sqlite3"),Pooling=false }.ToString());
            backup.Open();
            db.BackupDatabase(backup);
        }
        using var tx=db.BeginTransaction();
        using var sql=Command("""
            ALTER TABLE circuit_sample ADD COLUMN step_index INTEGER;
            ALTER TABLE circuit_sample ADD COLUMN prescribed INTEGER;
            CREATE TABLE strava_transfer(ride_id TEXT PRIMARY KEY REFERENCES ride(id),owner INTEGER NOT NULL,
                state TEXT NOT NULL,upload_id TEXT,remote_id TEXT,attempts INTEGER NOT NULL DEFAULT 0,
                after_utc INTEGER NOT NULL DEFAULT 0);
            CREATE TABLE strava_preference(singleton INTEGER PRIMARY KEY CHECK(singleton=1),owner INTEGER);
            PRAGMA user_version=4;
            """);
        sql.Transaction=tx;
        sql.ExecuteNonQuery();
        tx.Commit();
    }

    public long AutoOwner()
    {
        using var sql=Command("SELECT coalesce(owner,0) FROM strava_preference WHERE singleton=1");
        return Convert.ToInt64(sql.ExecuteScalar());
    }

    public void SetAutoOwner(long owner)
    {
        using var sql=Command("INSERT OR REPLACE INTO strava_preference VALUES(1,$owner)",("$owner",owner));
        sql.ExecuteNonQuery();
    }

    public void QueueStrava(string id,long athlete,bool checkedRemote=false)
    {
        if(athlete<=0) throw new InvalidDataException("Connecte ton compte Strava.");
        using var cmd=Command("""
            INSERT INTO strava_transfer(ride_id,owner,state)
            SELECT id,$owner,'En attente' FROM ride WHERE id=$id AND source='Bluetooth' AND finished_utc IS NOT NULL
              AND EXISTS(SELECT 1 FROM sample WHERE ride_id=$id)
            ON CONFLICT(ride_id) DO UPDATE SET state='En attente',after_utc=0,attempts=0,
                upload_id=CASE WHEN state='Réponse à vérifier' AND $checked THEN NULL ELSE upload_id END
            WHERE owner=$owner AND (state IN ('Autorisation requise','Envoi refusé') OR
                (state='Réponse à vérifier' AND $checked))
            """,("$id",id),("$owner",athlete),("$checked",checkedRemote));
        if(cmd.ExecuteNonQuery()==0) throw new InvalidDataException("Vérifie la sortie, le compte et l’état de l’envoi.");
    }

    public Transfer? ClaimStrava(long owner,DateTimeOffset now)
    {
        using var cmd=Command("""
            SELECT ride_id,attempts,upload_id FROM strava_transfer WHERE owner=$owner AND state='En attente'
              AND after_utc<=$now ORDER BY after_utc,rowid LIMIT 1
            """,("$owner",owner),("$now",now.ToUnixTimeSeconds()));
        string id;
        string? upload;
        int attempts;
        using(var r=cmd.ExecuteReader())
        {
            if(!r.Read()) return null;
            id=r.GetString(0);
            attempts=r.GetInt32(1);
            upload=r.IsDBNull(2) ? null : r.GetString(2);
        }
        // Journal the POST before it leaves this process. GET polls are safe to replay.
        if(upload==null)
        {
            using var reserve=Command("UPDATE strava_transfer SET state='Envoi en cours' WHERE ride_id=$id",("$id",id));
            reserve.ExecuteNonQuery();
        }
        if(upload!=null) return new(id,[],"",null,attempts,upload);
        try
        {
            var plan=LoadTraining(id).Plan;
            return new(id,ActivityFile(id),plan?.Name ?? "Sortie vélo en intérieur",null,attempts);
        }
        catch(Exception e) when(e is InvalidDataException or System.Text.Json.JsonException or OverflowException or ArgumentException)
        {
            SetStrava(id,new("Envoi refusé"),now);
            throw new InvalidDataException("Génération du FIT impossible.",e);
        }
    }

    public void SetStrava(string id,UploadResult result,DateTimeOffset retry)
    {
        using var cmd=Command("""
            UPDATE strava_transfer SET state=$state,remote_id=$remote,upload_id=coalesce($upload,upload_id),
              after_utc=$retry,attempts=attempts+1 WHERE ride_id=$id AND state!='Synchronisée'
            """,("$state",result.State),("$remote",result.RemoteId),("$upload",result.UploadId),
            ("$retry",retry.ToUnixTimeSeconds()),("$id",id));
        cmd.ExecuteNonQuery();
    }
}
