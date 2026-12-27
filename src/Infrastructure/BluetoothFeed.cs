using CyclingSimulator.Core;

namespace CyclingSimulator.Infrastructure;

public sealed record LiveReadings(TrainerSample? Trainer, int? Bpm, long LinkGeneration);

// WinRT callbacks and the recording worker use the same monotonic time base.
public sealed class BluetoothFeed(TimeProvider clock)
{
    private readonly object gate = new();
    private readonly long origin = clock.GetTimestamp();
    private TimeSpan Now => clock.GetElapsedTime(origin);
    private (double Value, TimeSpan At)? watts, cadence, speed;
    private (int Value, TimeSpan At)? heart;
    private TimeSpan? lastBike;
    private long generation;
    private bool recording, blocked, grade, retired;
    private TimeSpan heartbeat;
    private CancellationTokenSource? active;
    private int requested;
    private RunErg? run;
    private ErgLimits? limits;
    private int? applied;
    private string message = "";
    private Task control = Task.CompletedTask;
    private Task cancellation = Task.CompletedTask;
    private string stopReason = "";

    public ErgFeedback Erg
    {
        get
        {
            lock (gate) return new(blocked ? null : limits,active is not null,applied,message,
                active is not null && grade,active is not null && relieving,
                active is { IsCancellationRequested:false } ? Requested : null);
        }
    }
    // Sampled by the existing FTMS worker, never by the render loop.
    private bool relieving;
    public int Requested
    {
        get
        {
            lock (gate)
            {
                if(grade || !relieving || limits is not {} range) return requested;
                return Math.Min(requested,range.Quantize((applied ?? range.Minimum)-5));
            }
        }
    }
    public void Applied(int watts) { lock (gate) applied = watts; }

    public void OfferErg(ErgLimits range, RunErg transport)
    {
        lock (gate) { limits = range; run = transport; }
    }

    public void Recording(bool enabled)
    {
        lock (gate)
        {
            recording = enabled;
            if (enabled && Now - heartbeat > SensorSafety.MaximumAge) CancelErg("suivi de sortie interrompu");
            heartbeat = Now;
            if (!enabled) CancelErg();
        }
    }

    private bool Safe => !retired && recording && Now - heartbeat <= SensorSafety.MaximumAge &&
        watts is {} power && power.Value is >=0 and <=3000 && Now-power.At<=SensorSafety.MaximumAge &&
        cadence is {} c && c.Value is >= 50 and <= 250 && Now - c.At <= SensorSafety.MaximumAge;

    public bool EnableErg(int watts, bool circuitGrade = false)
    {
        lock (gate)
        {
            if (blocked || active is not null || limits is not {} range || run is not {} transport || !Safe ||
                circuitGrade && !range.SupportsGrade) return false;
            var cts = active = new CancellationTokenSource();
            grade = circuitGrade;
            relieving = !grade && cadence?.Value < 60;
            requested = grade ? 0 : range.Quantize(watts);
            message = "Prise de contrôle…";
            stopReason = "";
            cancellation = Task.CompletedTask;
            control = Task.Run(async () =>
            {
                string? failure = null;
                bool unknown = false;
                try { await transport(this, range, cts.Token); }
                catch (StopUnconfirmedException e) { failure = e.Message; unknown = true; }
                catch (OperationCanceledException) when (cts.IsCancellationRequested) { }
                catch (OperationCanceledException) { failure = "Vérification FTMS · délai dépassé"; }
                catch (IOException e) { failure = e.Message; }
                catch (Exception) { failure = circuitGrade ? "Suivi de pente interrompu." : "Contrôle ERG interrompu."; }
                finally
                {
                    Task callbacks;
                    lock (gate)
                    {
                        callbacks = cancellation;
                        active = null;
                        applied = null;
                        blocked |= unknown;
                        string stopped = circuitGrade ? "Pente arrêtée" : "ERG arrêté";
                        message = failure ?? (stopReason.Length > 0 ? $"{stopped} · {stopReason}" : stopped);
                    }
                    await callbacks;
                    cts.Dispose();
                }
            });
            return true;
        }
    }

    public void SetPower(int watts) { lock (gate) if (!grade && limits is {} range) requested = range.Quantize(watts); }
    public void SetGrade(double percent)
    {
        lock (gate)
        {
            if (active is null || !grade) return;
            if (!double.IsFinite(percent)) { CancelErg("pente indisponible"); return; }
            requested = (int)Math.Round(Math.Clamp(percent,-2,2)*100);
        }
    }
    public void CancelErg(string reason = "")
    {
        lock (gate) if (active is { IsCancellationRequested: false } cts)
        {
            message = "Arrêt en cours…";
            stopReason = reason;
            cancellation = cts.CancelAsync();
        }
    }
    internal async Task<bool> Retire()
    {
        lock(gate) retired=true;
        await StandDown().ConfigureAwait(false);
        lock(gate) return !blocked;
    }

    public Task StandDown() { lock (gate) { recording = false; CancelErg(); return control; } }
    public void Watchdog() { lock (gate) if (!Safe) CancelErg("puissance, cadence ou suivi indisponible"); }

    public T BeginWrite<T>(CancellationToken token, Func<T> enqueue)
    {
        lock (gate)
        {
            token.ThrowIfCancellationRequested();
            if (!Safe || active is null || active.Token != token) throw new OperationCanceledException("Cadence ou enregistrement indisponible.");
            return enqueue();
        }
    }

    public void Bike(BikeMeasurement sample)
    {
        if (sample is { Watts: null, CadenceRpm: null, SpeedKph: null }) return;
        lock (gate)
        {
            var now = Now;
            if (lastBike.HasValue && now - lastBike > SensorSafety.MaximumAge) { generation++; CancelErg("données périmées"); }
            if (active is not null && cadence is {} old && now - old.At > SensorSafety.MaximumAge) CancelErg("cadence périmée");
            if(active is not null && watts is {} previous && now-previous.At>SensorSafety.MaximumAge) CancelErg("puissance périmée");
            lastBike = now;
            // Omitted fields can arrive in a different notification. Invalid ones
            // must instead invalidate the last good value immediately.
            if (sample.Watts is {} w) watts = w is >=0 and <=3000 ? (w, now) : null;
            if (sample.CadenceRpm is {} c)
            {
                cadence = c is >=0 and <=250 ? (c, now) : null;
                if(!grade && active is not null) relieving = c<60 || (relieving && c<65);
            }
            if (sample.SpeedKph is {} s) speed = double.IsFinite(s) && s>=0 ? (s, now) : null;
            if (!Safe) CancelErg("puissance, cadence ou suivi indisponible");
        }
    }

    public void Heart(int bpm) { lock (gate) heart = (bpm, Now); }
    public void Disconnected(bool isHeart)
    {
        lock (gate)
        {
            if (isHeart) { heart = null; return; }
            watts = cadence = speed = null;
            lastBike = null;
            CancelErg("liaison perdue");
            limits = null;
            run = null;
            generation++;
        }
    }

    public LiveReadings Read()
    {
        lock (gate)
        {
            var now = Now;
            double? Fresh((double Value, TimeSpan At)? field) =>
                field is {} f && now - f.At <= SensorSafety.MaximumAge ? f.Value : null;
            TrainerSample? trainer = lastBike is {} t && now - t <= SensorSafety.MaximumAge
                ? new(t, Fresh(watts), Fresh(cadence), Fresh(speed), MeasurementSource.Bluetooth) : null;
            return new(trainer, heart is {} h && now - h.At <= TimeSpan.FromSeconds(5) ? h.Value : null, generation);
        }
    }
}
