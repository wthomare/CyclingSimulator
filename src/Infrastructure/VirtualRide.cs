using CyclingSimulator.Core;

namespace CyclingSimulator.Infrastructure;

public sealed record RideView(string Status, bool HasRide, bool Riding, long Seconds,
    TrainerSample? Trainer, int? Bpm, MeasurementSource Source, bool CanStart, ErgFeedback? Erg,
    TrainingPlan? Plan, TrainingProgress Training, CircuitPosition Circuit, bool WorkoutErg,SectionTiming? Timing=null,
    double? Power3s=null);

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
    private TrainingPlan? plan;
    private TrainingProgress training = new();
    private CircuitPosition circuit = new(Path:Navigation.Start(0));
    private AthleteProfile? athlete;
    private bool workoutErg;
    private int difficulty=RoadDynamics.DefaultDifficulty;
    private long? stoppedPedalling;
    private SectionWatch? watch;
    private readonly ThreeSecondPower shortPower=new();

    private readonly IRoadMotor? motor;
    public RideSession(RideStore store, TimeProvider clock, MeasurementSource preferred,IRoadMotor? motor=null)
    {
        this.motor=motor;
        this.store = store;
        this.clock = clock;
        trainer = new(clock);
        heart = new(clock);
        trainer.Connect();
        ride = store.OpenRide();
        if (ride is not null) (plan,training,circuit) = store.LoadTraining(ride.Id);
        circuit=circuit with { Speed=0,PacerSpeed=0 };
        athlete = store.LoadProfile();
        source = ride?.Source ?? preferred;
        status = ride is null ? "Prêt" : "Sortie retrouvée · en pause";
    }

    public RideView View => new(status, ride is not null, IsLive ? liveRunning : trainer.State == ControlState.Active,
        ride?.Samples ?? finishedSeconds, IsLive ? live.Trainer : trainer.Latest, IsLive ? live.Bpm : heart.Latest?.Bpm,
        source, IsLive ? live.Trainer is not null : trainer.Latest is not null, IsLive ? feed?.Erg : null,
        plan,training,circuit,workoutErg,watch?.Display,shortPower.Average);
    private bool IsLive => source == MeasurementSource.Bluetooth;

    public void Choose(TrainingPlan? next)
    {
        if (ride is not null) return;
        plan = next;
        training = new();
        workoutErg = !IsLive && next is not null;
    }

    public void ConfigureBike(BikeKit kit,double pacerKmh)
    {
        if(ride is not null || !Enum.IsDefined(kit)) return;
        double pace=pacerKmh is >=5 and <=60 ? pacerKmh : 0;
        circuit=circuit with {Kit=kit,PacerKmh=pace,Gap=pace>0 ? 3 : 0,PacerSpeed=0};
    }

    public void SelectRoute(int route)
    {
        if(ride is null && (uint)route<RoadBook.Routes.Count)
            circuit=new(Path:Navigation.Start(route),Kit:circuit.Kit,PacerKmh:circuit.PacerKmh,Gap:circuit.Gap);
    }

    public void GuideTo(int? goal,bool append=false,bool undo=false)
    {
        if(circuit.Path is not {} path) return;
        var next=undo ? path.UndoPass() : append && goal is int pass ? path.AppendPass(pass) : path.GuideTo(goal);
        if(next==path) return;
        circuit=circuit with { Path=next };
        if(ride is not null) store.SavePosition(ride.Id,circuit);
    }

    public void ChooseExit(Way incoming,int choice)
    {
        if(ride is null || circuit.Path is not {} path || path.Way()!=incoming) return;
        var next=path.Select(choice);
        if(next==path) return;
        circuit=circuit with { Path=next };
        store.SavePosition(ride.Id,circuit);
    }

    public void TurnAround()
    {
        if(ride is null || circuit.Path is not {} path) return;
        watch?.Interrupt();
        circuit=circuit with { Path=path.Turn(), Speed=0,Gap=circuit.PacerKmh>0 ? 3 : 0,PacerSpeed=0,ClimbWatts=0,ClimbSamples=0 };
        if(feed?.Erg.Grade==true) feed.SetGrade(0);
        store.SavePosition(ride.Id,circuit);
    }

    public void Intensity(int delta)
    {
        if (plan is not {Test:FtpTest.None} || Math.Abs(delta) != 1) return;
        training = training with { Intensity = Math.Clamp(training.Intensity + delta,75,125) };
        if (ride is not null) store.SaveProgress(ride.Id,training);
        FollowTarget();
    }

    private void FollowTarget()
    {
        if (!workoutErg || plan is null) return;
        if (training.Target(plan) is not int watts) { StopErg(); return; }
        if (IsLive) feed?.SetPower(watts);
        else SetTarget(TrainerMode.ErgWatts,watts);
    }

    public void StartGrade(int percent=RoadDynamics.DefaultDifficulty)
    {
        if ((plan is null || training.Index>=plan.Steps.Length) && liveRunning &&
            percent is >0 and <=100 && feed?.EnableErg(0,true)==true)
            difficulty=percent;
    }

    public void Select(MeasurementSource next, BluetoothFeed? input)
    {
        if (ride is not null && next != ride.Source) return;
        Pause();
        source = next;
        if (ride is null) workoutErg = !IsLive && plan is not null;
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
        try {
            if (ride is null)
            {
                athlete = store.LoadProfile();
                circuit = new(Path:circuit.Path ?? Navigation.Start(0),FtpAtStart:plan?.Ftp ?? athlete?.FtpWatts,
                    Kit:circuit.Kit,PacerKmh:circuit.PacerKmh,Gap:circuit.PacerKmh>0 ? 3 : 0);
                ride = store.Start(clock.GetUtcNow(), source, plan,circuit);
            }
            if(plan is null && watch==null && circuit.PacerKmh==0) watch=new(store.Records(source));
            FollowTarget();
        }
        catch { trainer.Pause(); throw; }
        resumedAt = clock.GetTimestamp();
        shortPower.Reset();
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
        shortPower.Reset();
        watch?.Interrupt();
        trainer.Pause();
        stoppedPedalling = null;
        circuit = circuit with { Speed=0,PacerSpeed=0 };
        feed?.Recording(false);
        if (IsLive) workoutErg = false;
        liveRunning = false;
        if (ride is not null) status = "En pause";
    }

    public void StartErg(int watts)
    {
        if (plan is not null)
        {
            if (training.Target(plan) is not int goal) return;
            watts = goal;
            if (!IsLive) { workoutErg = true; FollowTarget(); return; }
        }
        if (liveRunning && feed?.EnableErg(watts) == true) workoutErg = plan is not null;
        else status = "ERG indisponible · vérifie la cadence et la connexion";
    }
    public void StopErg() { workoutErg = false; feed?.CancelErg(); if (!IsLive && plan is not null) SetTarget(TrainerMode.ResistancePercent,0); }
    public void AdjustErg(int watts) { if (plan is null) feed?.SetPower(watts); }
    public Task StandDown() => feed?.StandDown() ?? Task.CompletedTask;

    public void Finish()
    {
        if (ride is null) return;
        Pause();
        store.Finish(ride.Id, clock.GetUtcNow());
        finishedSeconds = ride.Samples;
        ride = null;
        watch=null;
        circuit=new(Path:Navigation.Start(circuit.Path?.Route ?? 0),Kit:circuit.Kit,
            PacerKmh:circuit.PacerKmh,Gap:circuit.PacerKmh>0 ? 3 : 0);
        plan = null;
        training = new();
        workoutErg = false;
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
            if (liveRunning && plan is not null && training.Index<plan.Steps.Length && live.Trainer?.CadenceRpm==0)
            {
                stoppedPedalling ??= clock.GetTimestamp();
                if (clock.GetElapsedTime(stoppedPedalling.Value)>=TimeSpan.FromSeconds(2))
                {
                    Pause();
                    status="En pause · pédalage interrompu";
                }
            }
            else stoppedPedalling=null;
        }
        else
        {
            bool wasRiding = trainer.State == ControlState.Active;
            trainer.Tick();
            heart.Tick();
            if (wasRiding && trainer.State != ControlState.Active) status = "En pause · cadence indisponible";
        }
        var view = View;
        if(!view.Riding || view.Trainer?.Watts is null) shortPower.Reset();
        if (ride is null || !view.Riding || view.Trainer is not {} sample) return;
        long slot = initialSlot + (long)clock.GetElapsedTime(resumedAt).TotalSeconds;
        if (slot <= ride.LastSlot) return;
        var next = circuit.Advance(sample.Watts ?? 0,athlete?.MassKg ?? 75,athlete?.HeightCm ?? 175,sample.Watts.HasValue,sample.CadenceRpm ?? 0,motor);
        var progress = plan == null ? training : training.Advance(plan,next.Metres - circuit.Metres,sample.Watts);
        var erg = view.Erg;
        if(slot!=ride.LastSlot+1) watch?.Interrupt();
        var result=slot==ride.LastSlot+1 ? watch?.Advance(circuit,next,sample.Watts) : null;
        if (store.Append(ride.Id, slot, clock.GetUtcNow(), sample, view.Bpm,
            IsLive ? (erg?.Applied is null ? null : erg.Grade ? TrainerMode.GradePercent : TrainerMode.ErgWatts) : mode,
            IsLive ? (erg?.Grade == true ? erg.Applied / 100.0 : erg?.Applied) : target,progress,next,plan==null ? null : training.Index,plan==null ? null : training.Target(plan),result))
        {
            ride = ride with { LastSlot = slot, Samples = ride.Samples + 1 };
            shortPower.Add(slot,sample.Watts);
            training = progress;
            circuit = next;
            if (IsLive && erg?.Busy != true) workoutErg = false;
            FollowTarget();
            if (erg?.Grade == true) feed?.SetGrade(RoadDynamics.TrainerGrade(circuit.Slope(),difficulty));
        }
    }
}

public sealed class VirtualRide(RideStore store, TimeProvider clock) : RideSession(store, clock, MeasurementSource.Virtual);
