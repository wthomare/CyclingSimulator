using CyclingSimulator.Core;
using Microsoft.Data.Sqlite;
using System.Text.Json;

namespace CyclingSimulator.Infrastructure;

public sealed record TimedResult(int Link,double Seconds,double Watts,double? Previous,long Slot);
public sealed record SectionSummary(int Link,MeasurementSource Source,int Attempts,DateTimeOffset BestDate,
    double BestSeconds,double BestWatts,double LatestSeconds);

public sealed partial class RideStore
{
    private void UpgradeSections(string folder,int previous)
    {
        // Earlier upgrades already take one backup of the original file.
        if(previous==4)
        {
            using var backup=new SqliteConnection(new SqliteConnectionStringBuilder {
                DataSource=Path.Combine(folder,$"activities-before-v5-{Guid.NewGuid():N}.sqlite3"),Pooling=false }.ToString());
            backup.Open();
            db.BackupDatabase(backup);
            using var check=backup.CreateCommand();
            check.CommandText="PRAGMA quick_check";
            if(!Equals(check.ExecuteScalar(),"ok"))
                throw new InvalidDataException("La sauvegarde n’a pas pu être vérifiée. Mise à niveau interrompue.");
        }
        using var tx=db.BeginTransaction();
        using var sql=Command("""
            CREATE TABLE section_result (
                ride_id TEXT NOT NULL,slot INTEGER NOT NULL,revision INTEGER NOT NULL,link INTEGER NOT NULL,
                seconds REAL NOT NULL CHECK(seconds>0),watts REAL NOT NULL,marks TEXT NOT NULL,
                sequence INTEGER PRIMARY KEY,UNIQUE(ride_id,slot),FOREIGN KEY(ride_id,slot) REFERENCES sample(ride_id,slot));
            CREATE INDEX section_fastest ON section_result(revision,link,seconds);
            PRAGMA user_version=5;
            """);
        sql.Transaction=tx;
        sql.ExecuteNonQuery();
        tx.Commit();
    }

    private void SavePassage(SqliteTransaction tx,string id,long slot,Passage p)
    {
        if(!p.Valid()) throw new InvalidDataException("Temps de passage incohérents.");
        using var cmd=Command("""
            INSERT INTO section_result (ride_id,slot,revision,link,seconds,watts,marks)
            VALUES($id,$slot,$revision,$link,$seconds,$watts,$marks)
            """,("$id",id),("$slot",slot),("$revision",TimedSection.Revision),("$link",p.Link),
            ("$seconds",p.Seconds),("$watts",p.Watts),("$marks",JsonSerializer.Serialize(p.Times)));
        cmd.Transaction=tx;
        cmd.ExecuteNonQuery();
    }

    public SectionSummary[] PersonalBests()
    {
        using var query=Command("""
            WITH ranks AS (
                SELECT s.link,r.source,r.started_utc,s.seconds,s.watts,
                    row_number() OVER (PARTITION BY r.source,s.link ORDER BY s.seconds,s.sequence) AS place,
                    first_value(s.seconds) OVER (PARTITION BY r.source,s.link ORDER BY s.sequence DESC) AS latest,
                    count(*) OVER (PARTITION BY r.source,s.link) AS tries
                FROM section_result s JOIN ride r ON s.ride_id=r.id
                WHERE s.revision=$revision AND r.finished_utc IS NOT NULL)
            SELECT link,source,tries,started_utc,seconds,watts,latest
            FROM ranks WHERE place=1 ORDER BY source,link
            """,("$revision",TimedSection.Revision));
        using var reader=query.ExecuteReader();
        List<SectionSummary> rows=[];
        while(reader.Read())
        {
            if(TimedSection.For(reader.GetInt32(0)) is null) continue;
            rows.Add(new(reader.GetInt32(0),Enum.Parse<MeasurementSource>(reader.GetString(1)),reader.GetInt32(2),
                DateTimeOffset.FromUnixTimeMilliseconds(reader.GetInt64(3)),reader.GetDouble(4),reader.GetDouble(5),reader.GetDouble(6)));
        }
        return rows.ToArray();
    }

    public List<Passage> Records(MeasurementSource source)
    {
        using var query=Command("""
            SELECT s.link,s.watts,s.marks,s.seconds FROM section_result s JOIN ride r ON s.ride_id=r.id
            WHERE s.revision=$revision AND r.source=$source ORDER BY s.link,s.seconds,s.sequence
            """,("$revision",TimedSection.Revision),("$source",source.ToString()));
        List<Passage> items=[];
        using var reader=query.ExecuteReader();
        while(reader.Read())
        {
            int link=reader.GetInt32(0);
            if(items.Count>0 && items[^1].Link==link) continue;
            try
            {
                var p=new Passage(link,JsonSerializer.Deserialize<double[]>(reader.GetString(2))??[],reader.GetDouble(1));
                if(p.Valid() && p.Seconds==reader.GetDouble(3)) items.Add(p);
            }
            catch(JsonException) { /* A damaged reference must not prevent a new ride. */ }
        }
        return items;
    }

    private static TimedResult[] Results(SqliteConnection db,string id,CancellationToken cancel)
    {
        // Recreate the comparison available at the time of each finish, even
        // if the rider set a better time later or the Windows clock changed.
        using var cmd=db.CreateCommand();
        cmd.Parameters.AddWithValue("$id",id);
        cmd.Parameters.AddWithValue("$revision",TimedSection.Revision);
        cmd.CommandText="""
            SELECT s.link,s.seconds,s.watts,
              (SELECT min(p.seconds) FROM section_result p JOIN ride previous ON previous.id=p.ride_id
               WHERE previous.source=r.source AND p.link=s.link AND p.revision=s.revision AND p.sequence<s.sequence),
              s.slot
            FROM section_result s JOIN ride r ON r.id=s.ride_id
            WHERE s.ride_id=$id AND s.revision=$revision ORDER BY s.slot
            """;
        List<TimedResult> results=[];
        using var reader=cmd.ExecuteReader();
        while(reader.Read())
        {
            cancel.ThrowIfCancellationRequested();
            if(TimedSection.For(reader.GetInt32(0))!=null)
                results.Add(new(reader.GetInt32(0),reader.GetDouble(1),reader.GetDouble(2),
                    reader.IsDBNull(3) ? null : reader.GetDouble(3),reader.GetInt64(4)));
        }
        return results.ToArray();
    }
}
