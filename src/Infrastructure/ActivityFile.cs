using Dynastream.Fit;
using FitTime = Dynastream.Fit.DateTime;

namespace CyclingSimulator.Infrastructure;

public sealed partial class RideStore
{
    internal byte[] ActivityFile(string id)
    {
        using var info = Command("SELECT started_utc,finished_utc FROM ride WHERE id=$id AND finished_utc IS NOT NULL", ("$id",id));
        long start, end;
        using (var row = info.ExecuteReader())
        {
            if (!row.Read()) throw new InvalidDataException("Termine la sortie avant de la synchroniser.");
            start = row.GetInt64(0);
            end = row.GetInt64(1);
        }
        static FitTime Time(long ms) => new(DateTimeOffset.FromUnixTimeMilliseconds(ms).UtcDateTime);
        using var stream = new MemoryStream();
        var writer = new Encode(ProtocolVersion.V20);
        writer.Open(stream);
        var file = new FileIdMesg();
        file.SetType(Dynastream.Fit.File.Activity);
        file.SetManufacturer(Manufacturer.Development);
        file.SetProduct(1);
        file.SetSerialNumber(Convert.ToUInt32(id[..8],16));
        file.SetTimeCreated(Time(start));
        writer.Write(file);
        void Timer(long ms, EventType type)
        {
            var evt = new EventMesg();
            evt.SetTimestamp(Time(ms));
            evt.SetEvent(Event.Timer);
            evt.SetEventType(type);
            writer.Write(evt);
        }
        using var cmd = Command("""
            SELECT s.utc_ms,s.watts,s.cadence,s.bpm,s.speed_kph,c.metres,c.speed,c.elevation
            FROM sample s LEFT JOIN circuit_sample c ON c.ride_id=s.ride_id AND c.slot=s.slot
            WHERE s.ride_id=$id ORDER BY s.slot
            """, ("$id",id));
        using var r = cmd.ExecuteReader();
        long? previous = null;
        int count = 0;
        double distance = 0;
        double legacyMetres = 0;
        while (r.Read())
        {
            long stamp = r.GetInt64(0);
            if (previous is null || stamp - previous > 1800)
            {
                if (previous.HasValue) Timer(previous.Value,EventType.StopAll);
                Timer(Math.Max(start,stamp-1000),EventType.Start);
            }
            var record = new RecordMesg();
            record.SetTimestamp(Time(stamp));
            if (!r.IsDBNull(1)) record.SetPower((ushort)Math.Clamp(Math.Round(r.GetDouble(1)),0,65534));
            if (!r.IsDBNull(2)) record.SetCadence((byte)Math.Clamp(Math.Round(r.GetDouble(2)),0,254));
            if (!r.IsDBNull(3)) record.SetHeartRate((byte)Math.Clamp(r.GetInt32(3),0,254));
            double? speed = !r.IsDBNull(6) ? r.GetDouble(6) : !r.IsDBNull(4) ? r.GetDouble(4)/3.6 : null;
            if (speed.HasValue) record.SetSpeed((float)speed.Value);
            if (r.IsDBNull(5)) legacyMetres += speed ?? 0;
            distance = legacyMetres + (r.IsDBNull(5) ? 0 : r.GetDouble(5));
            record.SetDistance((float)distance);
            if (!r.IsDBNull(7)) record.SetAltitude((float)r.GetDouble(7));
            writer.Write(record);
            previous = stamp;
            count++;
        }
        if (previous is null) throw new InvalidDataException("Cette sortie ne contient aucune mesure.");
        Timer(previous.Value,EventType.StopAll);
        var lap = new LapMesg();
        lap.SetMessageIndex(0);
        lap.SetStartTime(Time(start));
        lap.SetTimestamp(Time(end));
        lap.SetTotalElapsedTime((end-start)/1000f);
        lap.SetTotalTimerTime(count);
        lap.SetTotalDistance((float)distance);
        lap.SetSport(Sport.Cycling);
        writer.Write(lap);
        var session = new SessionMesg();
        session.SetMessageIndex(0);
        session.SetSport(Sport.Cycling);
        session.SetSubSport(SubSport.IndoorCycling);
        session.SetStartTime(Time(start));
        session.SetTimestamp(Time(end));
        session.SetTotalTimerTime(count);
        session.SetTotalElapsedTime((end-start)/1000f);
        session.SetTotalDistance((float)distance);
        session.SetFirstLapIndex(0);
        session.SetNumLaps(1);
        writer.Write(session);
        var activity = new ActivityMesg();
        activity.SetTimestamp(Time(end));
        activity.SetNumSessions(1);
        activity.SetTotalTimerTime(count);
        activity.SetEvent(Event.Activity);
        activity.SetEventType(EventType.Stop);
        writer.Write(activity);
        writer.Close();
        return stream.ToArray();
    }
}
