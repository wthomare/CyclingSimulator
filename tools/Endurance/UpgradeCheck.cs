using CyclingSimulator.Infrastructure;
using Microsoft.Data.Sqlite;

// Test the production migration against an existing synthetic v4 soak. The
// original may still be recording. Take a consistent snapshot including WAL.
internal static class UpgradeCheck
{
    private static SqliteConnection Open(string file,SqliteOpenMode mode=SqliteOpenMode.ReadOnly)
    {
        var db=new SqliteConnection(new SqliteConnectionStringBuilder {
            DataSource=file,Mode=mode,Pooling=false
        }.ToString());
        db.Open();
        return db;
    }

    private static long Number(SqliteConnection db,string text)
    {
        using var sql=db.CreateCommand();
        sql.CommandText=text;
        return (long)sql.ExecuteScalar()!;
    }

    private static void Compare(SqliteConnection expected,SqliteConnection actual)
    {
        foreach(string table in new[]{"profile","ride","training","sample","circuit_sample"})
        {
            using var a=expected.CreateCommand();
            using var b=actual.CreateCommand();
            a.CommandText=b.CommandText=$"SELECT * FROM {table} ORDER BY rowid";
            using var reference=a.ExecuteReader();
            using var copy=b.ExecuteReader();
            while(reference.Read())
            {
                if(!copy.Read() || copy.FieldCount!=reference.FieldCount)
                    throw new InvalidDataException($"Missing row in {table}");
                for(int i=0;i<reference.FieldCount;i++)
                    if(!Equals(reference.GetValue(i),copy.GetValue(i)))
                        throw new InvalidDataException($"Changed {table}.{copy.GetName(i)}");
            }
            if(copy.Read()) throw new InvalidDataException($"Additional row in {table}");
        }
    }

    public static int Run(string path)
    {
        string folder=Path.GetFullPath(path);
        if(!Path.GetFileName(folder).StartsWith("cycling-endurance-",StringComparison.Ordinal)
            || !string.Equals(Path.GetDirectoryName(folder),Path.TrimEndingDirectorySeparator(Path.GetTempPath()),
                StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Expected a temporary endurance test folder");
        SQLitePCL.raw.SetProvider(new SQLitePCL.SQLite3Provider_winsqlite3());
        var trial=Directory.CreateTempSubdirectory("cycling-endurance-").FullName;
        string snapshot=Path.Combine(trial,"reference.sqlite3");
        string file=Path.Combine(trial,"activities.sqlite3");
        using(var source=Open(Path.Combine(folder,"activities.sqlite3")))
        {
            if(Number(source,"PRAGMA user_version")!=4 || Number(source,"SELECT count(*) FROM ride")!=1 ||
               Number(source,"SELECT count(*) FROM ride WHERE source='Virtual'")!=1)
                throw new InvalidDataException("Expected one virtual v4 session");
            using var target=Open(snapshot,SqliteOpenMode.ReadWriteCreate);
            source.BackupDatabase(target);
        }
        using var original=Open(snapshot);
        long samples=Number(original,"SELECT count(*) FROM sample");
        bool finished=Number(original,"SELECT count(finished_utc) FROM ride")==1;
        using(var target=Open(file,SqliteOpenMode.ReadWriteCreate)) original.BackupDatabase(target);
        using(var upgraded=new RideStore(trial))
        {
            if(finished)
            {
                if(upgraded.OpenRide()!=null || upgraded.Recent().Single().Seconds!=samples)
                    throw new InvalidDataException("Incomplete history");
            }
            else
            {
                var session=new VirtualRide(upgraded,TimeProvider.System);
                if(session.View.Riding || session.View.Seconds!=samples || upgraded.OpenRide()?.Samples!=samples)
                    throw new InvalidDataException("Interrupted ride did not recover paused");
            }
        }
        using var backup=Open(Directory.GetFiles(trial,"activities-before-v5-*.sqlite3").Single());
        using var migrated=Open(file);
        if(Number(backup,"PRAGMA user_version")!=4 || Number(migrated,"PRAGMA user_version")!=5 ||
           Number(migrated,"SELECT count(*) FROM section_result")!=0)
            throw new InvalidDataException("Unexpected migrated schema or generated records");
        Compare(original,backup);
        Compare(original,migrated);
        Console.WriteLine($"UPGRADE finished={finished} samples={samples} backup=v4 migrated=v5 rows=identical folder={trial}");
        return RideAudit.Run(trial);
    }
}
