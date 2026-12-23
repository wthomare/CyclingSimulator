using System.Collections.Concurrent;
using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Godot;

public partial class RideScreen : MarginContainer
{
    private readonly ConcurrentQueue<Action<RideSession, RideStore>> commands = new();
    private readonly CancellationTokenSource stop = new();
    private RideView? snapshot;
    private Task? worker;
    private volatile bool closing;
    private string? fault;
    private readonly Label status = new(), duration = new();
    private readonly Button start = new(), pause = new(), finish = new();
    private readonly OptionButton modes = new();
    private readonly SpinBox target = new();
    private readonly RideProfilePanel profile = new();
    private readonly RideSensorPanel sensors = new();
    private readonly TrainingPanel training = new();
    private readonly CircuitView circuit = new();
    private readonly Label transferMessage = new();
    private readonly HBoxContainer adjustments = new();
    private readonly OptionButton completed = new();
    private readonly SpinBox rpe = new() { MinValue=0, MaxValue=10, Step=1 };
    private readonly Button grade = new() { Name="FollowGrade", Text="Suivre la pente", Visible=false,
        TooltipText="Sortie libre · pédale à 50 tr/min minimum. Difficulté réglable dans Préparation, rubrique Matériel." };
    private readonly SpinBox difficulty=new() {Name="GradeDifficulty",MinValue=0,MaxValue=100,
        Value=RoadDynamics.DefaultDifficulty,Step=1,Suffix="%",CustomMinimumSize=new(125,0),
        TooltipText="À 25 %, une montée à 6 % demande 1,5 % au trainer. La vitesse du vélo reste calculée sur 6 %."};
    private readonly Button sync = new() { Text="Synchroniser cette sortie" }, rate = new() { Text="Enregistrer le ressenti" };
    private List<CompletedRide>? completedRows, shownRows;
    private string? transferError;
    private readonly OptionButton source = new() { Disabled = true, Name = "Source" };
    private readonly HBoxContainer targetRow = new();
    private readonly HBoxContainer ergRow = new();
    private readonly SpinBox ergWatts = new() { MinValue = 0, MaxValue = 350, Value = 75, Suffix = "W" };
    private readonly Button arm = new() { Text = "Activer la puissance ERG" }, release = new() { Text = "Arrêter l’ERG" };
    private readonly Label ergState = new();
    private ErgLimits? shownLimits;
    private BluetoothFeed? selectedFeed;
    private PairedSensors? savedPair;
    private bool loadedPair;
    private readonly PowerTrace trace = new() { CustomMinimumSize = new Vector2(0, 64) };
    private readonly Label history = new();
    private IReadOnlyList<RideSummary>? summaries, displayedSummaries;
    private MeasurementSource preferred;
    private AthleteProfile? savedProfile;
    private int profileRevision, shownRevision;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        GetTree().AutoAcceptQuit = false;
        BuildDashboard();
        training.Selected += plan => commands.Enqueue((ride,_)=>ride.Choose(plan));
        source.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        source.AddItem("Mon home trainer · Bluetooth");
        source.AddItem("Home trainer simulé");
        preferred = args.Contains("--ride-smoke") || args.Contains("--training-smoke") ? MeasurementSource.Virtual : MeasurementSource.Bluetooth;

        sensors.InputChanged += input =>
        {
            selectedFeed?.CancelErg();
            selectedFeed = input;
            commands.Enqueue((ride, _) => ride.Select(MeasurementSource.Bluetooth, input));
        };
        sensors.PairChanged += pair => commands.Enqueue((_, store) => store.SaveSensors(pair));
        source.ItemSelected += index =>
        {
            sensors.StopLinks();
            var next = index == 0 ? MeasurementSource.Bluetooth : MeasurementSource.Virtual;
            commands.Enqueue((ride, _) => ride.Select(next, null));
            if (next == MeasurementSource.Bluetooth) sensors.ReconnectRemembered();
        };
        status.Text = "Ouverture des activités locales…";

        var row = targetRow;
        row.AddThemeConstantOverride("separation", 14);
        modes.Name = "Mode";
        modes.AddItem("Puissance ERG");
        modes.AddItem("Résistance");
        modes.AddItem("Pente");
        row.AddChild(modes);
        target.Name = "Cible";
        target.CustomMinimumSize = new Vector2(150, 44);
        row.AddChild(target);
        target.ValueChanged += _ => SubmitTarget();
        modes.ItemSelected += _ => ConfigureTarget();
        ConfigureTarget();
        ergRow.AddThemeConstantOverride("separation", 10);
        ergRow.AddChild(ergWatts);
        ergRow.AddChild(arm);
        ergRow.AddChild(grade);
        grade.Pressed+=()=>{
            int percent=(int)difficulty.Value;
            commands.Enqueue((ride,_)=>ride.StartGrade(percent));
        };
        ergRow.AddChild(release);
        ergRow.AddChild(ergState);
        arm.Pressed += () =>
        {
            int watts = (int)ergWatts.Value;
            commands.Enqueue((ride, _) => ride.StartErg(watts));
        };
        release.Pressed += () => { selectedFeed?.CancelErg(); commands.Enqueue((ride,_)=>ride.StopErg()); };
        ergWatts.ValueChanged += v => commands.Enqueue((ride, _) => ride.AdjustErg((int)v));

        buttons.AddThemeConstantOverride("separation", 12);
        void Button(Button button, string name, string caption, Action<RideSession> action)
        {
            button.Name = name;
            button.Text = caption;
            button.Disabled = true;
            button.CustomMinimumSize = new Vector2(148, 48);
            button.Pressed += () =>
            {
                if (button == pause || button == finish) selectedFeed?.CancelErg();
                commands.Enqueue((ride, _) => action(ride));
            };
            buttons.AddChild(button);
        }
        Button(start, "Depart", "Démarrer", ride => ride.Resume());
        Button(pause, "Pause", "Pause", ride => ride.Pause());
        Button(finish, "Fin", "Terminer", ride =>
        {
            ride.Finish();
            commands.Enqueue((_, store) => {
                Volatile.Write(ref personalBests,store.PersonalBests());
                Volatile.Write(ref summaries, store.Recent());
                Volatile.Write(ref completedRows,store.Finished());
            });
        });
        foreach (int d in new[]{-1,1})
        {
            var change=new Button { Text=d<0 ? "−1 %" : "+1 %" };
            adjustments.AddChild(change);
            change.Pressed+=()=>commands.Enqueue((ride,_)=>ride.Intensity(d));
        }

        sendRow.AddChild(new Label { Text="Ressenti 1–10 (0 = sans note)" });
        sendRow.AddChild(rpe);
        sendRow.AddChild(rate);
        sendRow.AddChild(sync);
        completed.ItemSelected+=_=>{ ShowRating();LoadReview(); };
        void Submit(bool send)
        {
            if (shownRows is null || completed.Selected<0) return;
            string id=shownRows[completed.Selected].Id;
            int value=(int)rpe.Value;
            commands.Enqueue((ride,store)=>
            {
                if (ride.View.Riding) return;
                try {
                    store.Rate(id,value==0 ? null : value);
                    if (send) store.Queue(id);
                    Volatile.Write(ref transferError,null);
                }
                catch (InvalidDataException e) { Volatile.Write(ref transferError,e.Message); }
                Volatile.Write(ref completedRows,store.Finished());
            });
        }
        rate.Pressed+=()=>Submit(false);
        sync.Pressed+=()=>Submit(true);
        profile.Save += value => commands.Enqueue((_, store) =>
        {
            store.SaveProfile(value);
            Volatile.Write(ref savedProfile, value);
            Interlocked.Increment(ref profileRevision);
        });
        worker = Task.Run(Run);
        if ((args.Contains("--ride-smoke") || args.Contains("--ble-scan-smoke") || args.Contains("--training-smoke")) && DisplayServer.GetName() == "headless" &&
            System.Environment.GetEnvironmentVariable("CYCLINGSIMULATOR_DATA_DIR") is { Length: > 0 } testFolder &&
            System.IO.File.Exists(System.IO.Path.Combine(testFolder, "isolated-ui-test")))
            AddChild((Node)GD.Load<GDScript>("res://RideSmoke.gd").New().AsGodotObject());
    }

    private TrainerMode SelectedMode => modes.Selected switch
    {
        1 => TrainerMode.ResistancePercent, 2 => TrainerMode.GradePercent, _ => TrainerMode.ErgWatts
    };

    private void ConfigureTarget()
    {
        var mode = SelectedMode;
        target.SetBlockSignals(true);
        target.MinValue = mode == TrainerMode.GradePercent ? -5 : 0;
        target.MaxValue = mode switch { TrainerMode.ErgWatts => 350, TrainerMode.GradePercent => 8, _ => 100 };
        target.Step = mode == TrainerMode.GradePercent ? 0.1 : 1;
        target.Suffix = mode == TrainerMode.ErgWatts ? "W" : "%";
        target.Value = mode == TrainerMode.ErgWatts ? 100 : 0;
        target.SetBlockSignals(false);
        SubmitTarget();
    }

    private void SubmitTarget()
    {
        var mode = SelectedMode;
        var value = target.Value;
        commands.Enqueue((ride, _) => ride.SetTarget(mode, value));
    }

    private async Task Run()
    {
        RideSession? session = null;
        try
        {
            string folder = System.Environment.GetEnvironmentVariable("CYCLINGSIMULATOR_DATA_DIR") ??
                System.IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData), "CyclingSimulator");
            using var store = new RideStore(folder);
            Volatile.Write(ref savedProfile, store.LoadProfile());
            Interlocked.Increment(ref profileRevision);
            Volatile.Write(ref personalBests,store.PersonalBests());
            Volatile.Write(ref summaries, store.Recent());
            Volatile.Write(ref completedRows,store.Finished());
            Volatile.Write(ref savedPair, store.LoadSensors());
            Interlocked.Exchange(ref autoOwner,store.AutoOwner());
            using var motor = new JoltRoadMotor();
            var ride = session = new RideSession(store, TimeProvider.System, preferred, motor);
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(200));
            DateTimeOffset check = DateTimeOffset.MinValue;
            Task<UploadResult>? upload=null;
            Transfer? job=null;
            bool stravaJob=false,preferStrava=false;
            do
            {
                bool end = closing;
                ride.Tick();
                while (commands.TryDequeue(out var command)) command(ride, store);
                if (upload?.IsCompleted==true && job is not null)
                {
                    UploadResult result;
                    try { result=await upload; }
                    catch(Exception) { result=new("Réponse à vérifier"); }
                    var delay=result.RetryAfter ?? TimeSpan.FromSeconds(Math.Min(3600,15*Math.Pow(2,Math.Min(8,job.Attempts))));
                    var retry=DateTimeOffset.UtcNow+TimeSpan.FromSeconds(Math.Clamp(delay.TotalSeconds,2,86400));
                    if(stravaJob) store.SetStrava(job.Id,result,retry);
                    else store.SetTransfer(job.Id,result,retry);
                    Volatile.Write(ref latestSync,$"{(stravaJob ? "Strava" : "Tredict")}    /    {result.State}    ·    {DateTime.Now:HH:mm}");
                    Volatile.Write(ref completedRows,store.Finished());
                    upload=null;
                }
                if (!end && !ride.View.Riding && upload==null && DateTimeOffset.UtcNow>=check)
                {
                    check=DateTimeOffset.UtcNow.AddSeconds(3);
                    long owner=strava.Athlete;
                    string? key=training.Token;
                    job=null;
                    for(int i=0;i<2 && job==null;i++)
                    {
                        stravaJob=i==0 ? preferStrava : !preferStrava;
                        if(stravaJob && owner>0)
                        {
                            try { job=store.ClaimStrava(owner,DateTimeOffset.UtcNow); }
                            catch(InvalidDataException)
                            {
                                Volatile.Write(ref transferError,"Fichier FIT indisponible pour Strava. La sortie reste sur ce PC.");
                                Volatile.Write(ref completedRows,store.Finished());
                            }
                        }
                        if(!stravaJob && key!=null) job=store.NextTransfer(DateTimeOffset.UtcNow);
                    }
                    if(job!=null)
                    {
                        preferStrava=!stravaJob;
                        if(stravaJob) Volatile.Write(ref completedRows,store.Finished());
                        upload=stravaJob ? strava.Send(job,owner,stop.Token) : new TredictUpload(TrainingPanel.Http).Send(job,key!,stop.Token);
                    }
                }
                if (end) { ride.Pause(); return; }
                Volatile.Write(ref snapshot, ride.View);
            } while (await timer.WaitForNextTickAsync(stop.Token));
        }
        catch (OperationCanceledException) when (stop.IsCancellationRequested) { }
        catch (Exception e)
        {
            Volatile.Write(ref fault, $"Enregistrement indisponible ({e.GetType().Name}). Vérifie l’espace libre et ferme toute autre instance.");
        }
        finally { if (session is not null) await session.StandDown(); }
    }

    private RideView? displayed;
    public override void _Process(double delta)
    {
        if (closing && worker?.IsCompleted == true) { GetTree().Quit(); return; }
        if (Volatile.Read(ref fault) is {} error)
        {
            if(immersive) SetImmersion(false);
            status.Text = error;
            start.Disabled = pause.Disabled = finish.Disabled = true;
            source.Disabled = true;
            sensors.Visible = false;
            profile.Visible = false;
            return;
        }
        int revision = Volatile.Read(ref profileRevision);
        if (revision != shownRevision)
        {
            profile.ShowSaved(Volatile.Read(ref savedProfile));
            training.Ftp=Volatile.Read(ref savedProfile)?.FtpWatts ?? 0;
            shownRevision = revision;
            if(pageIndex==4) RefreshPerformance($"FTP du profil · {training.Ftp} W");
        }
        var view = Volatile.Read(ref snapshot);
        if (view is null || ReferenceEquals(displayed, view)) return;
        if (displayed?.Source != view.Source || (view.HasRide && displayed is { HasRide: false })) trace.Reset();
        if (view.Riding && displayed is {Riding:false}) Navigate(0);
        if (!view.HasRide && displayed is {HasRide:true}) Navigate(2);
        if(displayed?.HasRide==true && !view.HasRide) circuit.ResetEffort();
        Announce(displayed,view);
        circuit.Pace(view.Timing);
        displayed = view;
        bool bluetooth = view.Source == MeasurementSource.Bluetooth;
        training.ShowRide(view);
        circuit.ShowZone(view.WorkoutErg && view.Plan is {} active && view.Training.Target(active) is int watts
            ? watts/(double)active.Ftp : null);
        circuit.Follow(view.Circuit,view.Trainer?.CadenceRpm ?? 0,view.Riding,view.Trainer?.Watts ?? 0,Volatile.Read(ref savedProfile)?.MassKg ?? 75,!bluetooth);
        UpdateDashboard(view);
        adjustments.Visible=view.Plan is {Test:FtpTest.None};
        if (!loadedPair)
        {
            loadedPair = true;
            sensors.Restore(Volatile.Read(ref savedPair), bluetooth);
        }
        source.Select(bluetooth ? 0 : 1);
        bool busy = view.Erg?.Busy == true;
        source.Disabled = view.HasRide || busy;
        sensors.Visible = bluetooth;
        sensors.SetRiding(view.Riding || busy);
        difficulty.Editable=!busy;
        grade.Text=$"Suivre la pente · {difficulty.Value:0} %";
        targetRow.Visible = !bluetooth && view.Plan is null;
        var limits = view.Erg?.Limits;
        bool freeRide=view.Plan is null || view.Training.Index>=view.Plan.Steps.Length;
        ergRow.Visible = bluetooth ? (view.Riding || limits is not null || busy || !string.IsNullOrEmpty(view.Erg?.Message)) : view.Plan is not null;
        arm.Visible=!bluetooth || limits is not null;
        ergWatts.Visible=view.Plan is null && arm.Visible;
        grade.Visible=bluetooth && limits?.SupportsGrade==true && freeRide && !busy && !view.WorkoutErg;
        grade.Disabled=difficulty.Value==0 || view.Trainer?.Watts is null || !view.Riding || busy || view.Trainer?.CadenceRpm is not (>=50 and <=250);
        if (limits != shownLimits && limits is not null)
        {
            ergWatts.MinValue = limits.Minimum;
            ergWatts.MaxValue = limits.Maximum;
            ergWatts.Step = limits.Increment;
            arm.TooltipText=$"Consigne ERG de {limits.Minimum} à {limits.Maximum} W, par pas de {limits.Increment} W. Progression limitée à 5 W/s.";
            grade.TooltipText="Pente du circuit × difficulté, limitée à ±2 % sur le home trainer. Variation maximale de 0,10 point par seconde.";
        }
        shownLimits = limits;
        arm.Disabled = !view.Riding || busy || (bluetooth && (view.Trainer?.Watts is null || limits is null || view.Trainer?.CadenceRpm is not (>= 50 and <= 250))) ||
            (view.Plan is not null && (view.WorkoutErg || view.Training.Target(view.Plan) is null));
        release.Disabled = !busy && !view.WorkoutErg;
        release.Visible = !release.Disabled;
        release.Text=view.Erg?.Grade==true ? "Arrêter la pente" : "Arrêter l’ERG";
        ergState.Text = view.Erg?.Message ?? "";
        if(view.Erg is {Busy:true,Applied:int w,Goal:int goal})
        {
            if(view.Erg.Grade)
                ergState.Text=$"Pente confirmée · {w/100.0:+0.00;−0.00;0.00} %"+
                    (w!=goal ? $"   →   cible {goal/100.0:+0.00;−0.00;0.00} %" : Math.Abs(w)==200 ? " · limite atteinte" : "");
            else
                ergState.Text=view.Erg.Relieving ? $"Cadence basse · {w} W acquittés" :
                    $"{w} W acquittés"+(w!=goal ? $"   →   cible {goal} W" : w==limits?.Maximum ? " · plafond ERG" : "");
        }
        if (bluetooth && freeRide && view.Riding && !busy && ergState.Text.Length==0)
            ergState.Text=limits?.SupportsGrade!=true ? "Lecture seule · suivi de pente indisponible" :
                difficulty.Value==0 ? "Pente inactive · difficulté à 0 %" :
                grade.Disabled ? "Pente inactive · puissance et 50 à 250 tr/min requis" : "Lecture seule · pente inactive";
        else if (limits is not null && ergState.Text.Length == 0 && arm.Disabled && !busy)
            ergState.Text = view.Riding ? view.Trainer?.Watts is null ? "Puissance indisponible" : "Cadence requise · 50 à 250 tr/min" : "Disponible pendant la sortie";
        trace.Observe(view.Trainer?.Watts);
        status.Text = !view.HasRide && bluetooth && !view.CanStart ? "En attente de mesures" : view.Status;

        var t = TimeSpan.FromSeconds(view.Seconds);
        duration.Text = $"{(int)t.TotalHours:D2}:{t.Minutes:D2}:{t.Seconds:D2}";
        start.Text = view.HasRide ? "Reprendre" : "Démarrer";
        start.Disabled = view.Riding || busy || training.Preparing || !view.CanStart;
        pause.Disabled = !view.Riding;
        finish.Disabled = !view.HasRide;
        UpdateImmersion();
        var records=Volatile.Read(ref completedRows);
        if (records!=null && !ReferenceEquals(records,shownRows))
        {
            string? id=records.FirstOrDefault()?.Id==shownRows?.FirstOrDefault()?.Id
                ? shownRows?.ElementAtOrDefault(completed.Selected)?.Id : null;
            var previous=shownRows?.ElementAtOrDefault(completed.Selected);
            ListDeliveries(records);
            shownRows=records;
            completed.Clear();
            foreach(var item in records) completed.AddItem(item.Caption+" · "+item.Status);
            if (records.Count>0) completed.Select(Math.Max(0,records.FindIndex(r=>r.Id==id)));
            var current=shownRows.ElementAtOrDefault(completed.Selected);
            if(previous?.Id!=current?.Id || previous?.Rpe!=current?.Rpe || current?.Status!="Locale") ShowRating();
            if(pageIndex==2 && previous?.Id!=current?.Id) LoadReview();
        }
        UpdateConnections(view);
        var selected=shownRows?.ElementAtOrDefault(completed.Selected);
        sync.Disabled=view.Riding || selected?.Status is not ("Locale" or "Autorisation requise");
        rate.Disabled=view.Riding || selected?.Status!="Locale";
        rpe.Editable=!rate.Disabled;
        transferMessage.Text=Volatile.Read(ref transferError) ?? (selected?.Status=="En attente" && training.Token==null ?
            "Sortie conservée sur ce PC. Enregistre ton jeton Tredict pour permettre l’envoi." : "");
        var rows = Volatile.Read(ref summaries);
        if (rows is not null && !ReferenceEquals(rows, displayedSummaries))
        {
            displayedSummaries = rows;
            ShowHistory(rows);
            ShowRecords();
        }
    }

    private void ShowRating() => rpe.Value=shownRows?.ElementAtOrDefault(completed.Selected)?.Rpe ?? 0;

    public override void _Notification(int what)
    {
        if (what == NotificationWMCloseRequest && worker is not null)
        {
            closing = true;
            selectedFeed?.CancelErg();
            GetViewport().GuiDisableInput = true;
        }
    }

    public override void _ExitTree()
    {
        selectedFeed?.CancelErg();
        stop.Cancel();
        if (worker is not null) _ = worker.ContinueWith(_ => stop.Dispose(), TaskScheduler.Default);
        else stop.Dispose();
    }
}
