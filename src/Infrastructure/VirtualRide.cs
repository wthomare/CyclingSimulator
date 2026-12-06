using CyclingSimulator.Core;

namespace CyclingSimulator.Infrastructure;

public sealed record RideView(string Status, bool HasRide, bool Riding, long Seconds,
    TrainerSample? Trainer, int? Bpm, MeasurementSource Source, bool CanStart, ErgFeedback? Erg);

// Used from one worker. UI only submits commands and reads immutable snapshots.
public class RideSession
{
    private readonly RideStore store;
    private readonly TimeProvider clock;
    private readonly VirtualTrainer trainer;
    private readonly VirtualHeartRateSensor heart;
    private SavedRide? ride;
    private long resumedAt, initialSlot, finishedSeconds;
    private TrainerMode mode = TrainerMode.ErgWatts;
    private double target = 100;
    private string status;
    private BluetoothFeed? feed;
    private bool liveRunning;
    private long liveGeneration;
    private LiveReadings live = new(null, null, 0);
    private MeasurementSource source;

    public RideSession(RideStore store, TimeProvider clock, MeasurementSource preferred)
    {
        this.store = store;
        this.clock = clock;
        trainer = new(clock);
        heart = new(clock);
        trainer.Connect();
        ride = store.OpenRide();
        source = ride?.Source ?? preferred;
        status = ride is null ? "Prêt" : "Sortie retrouvée · en pause";
    }

    public RideView View => new(status, ride is not null, IsLive ? liveRunning : trainer.State == ControlState.Active,
        ride?.Samples ?? finishedSeconds, IsLive ? live.Trainer : trainer.Latest, IsLive ? live.Bpm : heart.Latest?.Bpm,
        source, IsLive ? live.Trainer is not null : trainer.Latest is not null, IsLive ? feed?.Erg : null);
    private bool IsLive => source == MeasurementSource.Bluetooth;

    public void Select(MeasurementSource next, BluetoothFeed? input)
    {
        if (ride is not null && next != ride.Source) return;
        Pause();
        source = next;
        feed = input;
        live = new(null, null, 0);
        status = ride is not null ? "En pause" : IsLive ? "En attente du home trainer" : "Prêt";
    }

    public void Resume()
    {
        if (IsLive)
        {
            if (liveRunning || feed?.Read() is not { Trainer: not null } current) return;
            liveGeneration = current.LinkGeneration;
        }
        else if (!trainer.TryResume()) return;
        try { ride ??= store.Start(clock.GetUtcNow(), source); }
        catch { trainer.Pause(); throw; }
        resumedAt = clock.GetTimestamp();
        initialSlot = ride.LastSlot;
        if (IsLive) { liveRunning = true; feed!.Recording(true); }
        else if (!trainer.TrySetTarget(mode, target)) { Pause(); return; }
        status = "En cours";
    }

    public void SetTarget(TrainerMode next, double value)
    {
        if (IsLive || !trainer.Capabilities.TryGetValue(next, out var range) || !double.IsFinite(value)) return;
        mode = next;
        target = Math.Clamp(value, range.Minimum, range.Maximum);
        if (trainer.State == ControlState.Active && !trainer.TrySetTarget(mode, target)) Pause();
    }

    public void Pause()
    {
        trainer.Pause();
        feed?.Recording(false);
        liveRunning = false;
        if (ride is not null) status = "En pause";
    }

    public void StartErg(int watts)
    {
        if (liveRunning && feed?.EnableErg(watts) != true) status = "ERG indisponible · vérifie la cadence et la connexion";
    }
    public void StopErg() => feed?.CancelErg();
    public void AdjustErg(int watts) => feed?.SetPower(watts);
    public Task StandDown() => feed?.StandDown() ?? Task.CompletedTask;

    public void Finish()
    {
        if (ride is null) return;
        Pause();
        store.Finish(ride.Id, clock.GetUtcNow());
        finishedSeconds = ride.Samples;
        ride = null;
        status = "Sortie enregistrée";
    }

    public void Tick()
    {
        if (IsLive)
        {
            if (liveRunning) feed?.Recording(true);
            live = feed?.Read() ?? new(null, null, 0);
            if (liveRunning && (live.Trainer is null || live.LinkGeneration != liveGeneration))
            {
                Pause();
                status = "En pause · liaison trainer interrompue";
            }
        }
        else
        {
            bool wasRiding = trainer.State == ControlState.Active;
            trainer.Tick();
            heart.Tick();
            if (wasRiding && trainer.State != ControlState.Active) status = "En pause · cadence indisponible";
        }
        var view = View;
        if (ride is null || !view.Riding || view.Trainer is not {} sample) return;
        long slot = initialSlot + (long)clock.GetElapsedTime(resumedAt).TotalSeconds;
        if (slot <= ride.LastSlot) return;
        if (store.Append(ride.Id, slot, clock.GetUtcNow(), sample, view.Bpm,
            IsLive ? (view.Erg?.Applied is null ? null : TrainerMode.ErgWatts) : mode, IsLive ? view.Erg?.Applied : target))
            ride = ride with { LastSlot = slot, Samples = ride.Samples + 1 };
    }
}

public sealed class VirtualRide(RideStore store, TimeProvider clock) : RideSession(store, clock, MeasurementSource.Virtual);
