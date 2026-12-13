using CyclingSimulator.Core;
using System.Text.Json;
using Microsoft.Data.Sqlite;

// Read a single synthetic outing from an isolated test folder, including its
// latest committed WAL frames. Never instantiate RideStore or run migrations.
internal static class RideAudit
{
    internal static int Run(string path)
    {
        if(!File.Exists(Path.Combine(path,"isolated-ui-test")) &&
           !Path.GetFileName(path).StartsWith("cycling-endurance-",StringComparison.Ordinal))
            throw new InvalidDataException("A fresh test folder is required.");
        SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_winsqlite3());
        using var db=new SqliteConnection(new SqliteConnectionStringBuilder {
            DataSource=Path.Combine(path,"activities.sqlite3"),Mode=SqliteOpenMode.ReadOnly,Pooling=false
        }.ToString());
        db.Open();
        using var tx=db.BeginTransaction(deferred:true);
        using var sql=db.CreateCommand();
        sql.Transaction=tx;
        object? Scalar(string text)
        {
            sql.CommandText=text;
            return sql.ExecuteScalar();
        }
        if(!Equals(Scalar("PRAGMA integrity_check"),"ok") || Scalar("PRAGMA foreign_key_check")!=null ||
           !Equals(Scalar("SELECT count(*) FROM ride"),1L) || !Equals(Scalar("SELECT source FROM ride"),"Virtual"))
            throw new InvalidDataException("Unexpected database or invalid references");
        long count=(long)Scalar("SELECT count(*) FROM sample")!;
        var pos=JsonSerializer.Deserialize<CircuitPosition>((string)Scalar("SELECT position FROM training")!)!;
        sql.CommandText="""
            SELECT s.slot,s.watts,c.metres,c.speed,c.elevation
            FROM sample s JOIN circuit_sample c ON c.ride_id=s.ride_id AND c.slot=s.slot
            WHERE s.source='Virtual' ORDER BY s.slot
            """;
        long n=0,last=0;
        double distance=0;
        using(var reader=sql.ExecuteReader())
        {
            while(reader.Read())
            {
                last=reader.GetInt64(0);
                double watts=reader.GetDouble(1),metres=reader.GetDouble(2),speed=reader.GetDouble(3),z=reader.GetDouble(4);
                if(last!=++n || !double.IsFinite(metres+speed+watts+z) || metres<distance ||
                   speed<0 || metres-distance>60 || watts is <0 or >3000)
                    throw new InvalidDataException($"Discontinuous or invalid observation {n}");
                distance=metres;
            }
        }
        if(n==0 || n!=count || n!=(long)Scalar("SELECT count(*) FROM circuit_sample")! || Math.Abs(distance-pos.Metres)>1e-6)
            throw new InvalidDataException("Missing position or sample");
        bool finished=Scalar("SELECT finished_utc FROM ride") is long;
        long schema=(long)Scalar("PRAGMA user_version")!;
        long results=schema>=5 ? (long)Scalar("SELECT count(*) FROM section_result")! : 0;
        Console.WriteLine($"AUDIT schema={schema} finished={finished} samples={n} distance={distance:F2} climb={pos.Ascent:F2} results={results} integrity=ok");
        return 0;
    }
}
