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
    private readonly Label status = new(), metrics = new(), duration = new();
    private readonly Button start = new(), pause = new(), finish = new();
    private readonly OptionButton modes = new();
    private readonly SpinBox target = new();
    private readonly RideProfilePanel profile = new();
    private readonly RideSensorPanel sensors = new();
    private readonly TrainingPanel training = new();
    private readonly CircuitView circuit = new();
    private readonly Label road = new(), transferMessage = new();
    private readonly HBoxContainer adjustments = new();
    private readonly OptionButton completed = new();
    private readonly SpinBox rpe = new() { MinValue=0, MaxValue=10, Step=1 };
    private readonly Button grade = new() { Text="Suivre la pente du circuit" };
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
    private readonly PowerTrace trace = new() { CustomMinimumSize = new Vector2(0, 100) };
    private readonly Label history = new();
    private IReadOnlyList<RideSummary>? summaries, displayedSummaries;
    private MeasurementSource preferred;
    private AthleteProfile? savedProfile;
    private int profileRevision, shownRevision;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        GetTree().AutoAcceptQuit = false;
        var page = new VBoxContainer();
        AddChild(page);
        var bar = new HBoxContainer();
        page.AddChild(bar);
        var scroll = new ScrollContainer { SizeFlagsVertical=SizeFlags.ExpandFill };
        page.AddChild(scroll);
        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", 12);
        scroll.AddChild(column);
        column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 20) });
        Label heading = new() { Text = "Sortie vélo" };
        heading.AddThemeFontSizeOverride("font_size", 44);
        heading.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        bar.AddChild(heading);
        column.AddChild(training);
        training.Selected += plan => commands.Enqueue((ride,_)=>ride.Choose(plan));
        source.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        source.AddItem("Mon home trainer · Bluetooth");
        source.AddItem("Home trainer simulé");
        preferred = args.Contains("--ride-smoke") || args.Contains("--training-smoke") ? MeasurementSource.Virtual : MeasurementSource.Bluetooth;
        column.AddChild(source);
        column.AddChild(sensors);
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
        status.Modulate = Color.FromHtml("#84e0c3");
        column.AddChild(status);
        metrics.AddThemeFontSizeOverride("font_size", 32);
        column.AddChild(metrics);
        column.AddChild(circuit);
        var roadRow=new HBoxContainer();
        column.AddChild(roadRow);
        roadRow.AddChild(road);
        var camera=new Button { Text="Vue guidon", ToggleMode=true };
        camera.Toggled+=on=>{ circuit.FirstPerson=on; camera.Text=on ? "Vue arrière" : "Vue guidon"; };
        roadRow.AddChild(camera);
        column.AddChild(new Label { Text = "Puissance · dernières 2 minutes" });
        column.AddChild(trace);
        column.AddChild(duration);

        var row = targetRow;
        row.AddThemeConstantOverride("separation", 14);
        column.AddChild(row);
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
        column.AddChild(ergRow);
        ergRow.AddThemeConstantOverride("separation", 10);
        ergRow.AddChild(ergWatts);
        ergRow.AddChild(arm);
        ergRow.AddChild(grade);
        grade.Pressed+=()=>commands.Enqueue((ride,_)=>ride.StartGrade());
        ergRow.AddChild(release);
        ergRow.AddChild(ergState);
        arm.Pressed += () =>
        {
            int watts = (int)ergWatts.Value;
            commands.Enqueue((ride, _) => ride.StartErg(watts));
        };
        release.Pressed += () => { selectedFeed?.CancelErg(); commands.Enqueue((ride,_)=>ride.StopErg()); };
        ergWatts.ValueChanged += v => commands.Enqueue((ride, _) => ride.AdjustErg((int)v));

        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 12);
        bar.AddChild(buttons);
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
                Volatile.Write(ref summaries, store.Recent());
                Volatile.Write(ref completedRows,store.Finished());
            });
        });
        bar.AddChild(adjustments);
        foreach (int d in new[]{-1,1})
        {
            var change=new Button { Text=d<0 ? "−1 %" : "+1 %" };
            adjustments.AddChild(change);
            change.Pressed+=()=>commands.Enqueue((ride,_)=>ride.Intensity(d));
        }
        column.AddChild(profile);
        column.AddChild(new HSeparator());
        column.AddChild(new Label { Text = "Dernières sorties" });
        column.AddChild(history);
        var sendRow=new HBoxContainer();
        column.AddChild(sendRow);
        sendRow.AddChild(completed);
        sendRow.AddChild(new Label { Text="Ressenti 1–10 (0 = sans note)" });
        sendRow.AddChild(rpe);
        sendRow.AddChild(rate);
        sendRow.AddChild(sync);
        column.AddChild(transferMessage);
        completed.ItemSelected+=_=>ShowRating();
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
            Volatile.Write(ref summaries, store.Recent());
            Volatile.Write(ref completedRows,store.Finished());
            Volatile.Write(ref savedPair, store.LoadSensors());
            var ride = session = new RideSession(store, TimeProvider.System, preferred);
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(200));
            DateTimeOffset check = DateTimeOffset.MinValue;
            Task<UploadResult>? upload=null;
            Transfer? job=null;
            do
            {
                bool end = closing;
                ride.Tick();
                while (commands.TryDequeue(out var command)) command(ride, store);
                if (upload?.IsCompleted==true && job is not null)
                {
                    var result=await upload;
                    var delay=result.RetryAfter ?? TimeSpan.FromSeconds(Math.Min(3600,15*Math.Pow(2,Math.Min(8,job.Attempts))));
                    store.SetTransfer(job.Id,result,DateTimeOffset.UtcNow+delay);
                    Volatile.Write(ref completedRows,store.Finished());
                    upload=null;
                }
                if (!end && upload==null && DateTimeOffset.UtcNow>=check && training.Token is {} key)
                {
                    check=DateTimeOffset.UtcNow.AddSeconds(5);
                    job=store.NextTransfer(DateTimeOffset.UtcNow);
                    if (job is not null) upload=new TredictUpload(TrainingPanel.Http).Send(job,key,stop.Token);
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
        }
        var view = Volatile.Read(ref snapshot);
        if (view is null || ReferenceEquals(displayed, view)) return;
        if (displayed?.Source != view.Source || (view.HasRide && displayed is { HasRide: false })) trace.Reset();
        displayed = view;
        bool bluetooth = view.Source == MeasurementSource.Bluetooth;
        training.ShowRide(view);
        circuit.ShowZone(view.WorkoutErg && view.Plan is {} active && view.Training.Target(active) is int watts
            ? watts/(double)active.Ftp : null);
        circuit.Observe(view.Circuit.Metres,view.Trainer?.CadenceRpm,view.Riding);
        road.Text=$"Anneau   ·   Tour {1+(long)(view.Circuit.Metres/CircuitPosition.Length)}   ·   {view.Circuit.Metres/1000:F2} km   ·   {view.Circuit.Speed*3.6:F1} km/h   ·   {CircuitPosition.Grade(view.Circuit.Metres):+0.0;-0.0;0} %   ·   D+ {view.Circuit.Ascent:F0} m";
        adjustments.Visible=view.Plan is not null;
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
        targetRow.Visible = !bluetooth && view.Plan is null;
        var limits = view.Erg?.Limits;
        ergRow.Visible = bluetooth ? (limits is not null || busy || !string.IsNullOrEmpty(view.Erg?.Message)) : view.Plan is not null;
        ergWatts.Visible=view.Plan is null;
        grade.Visible=bluetooth && limits?.SupportsGrade==true && (view.Plan is null || view.Training.Index>=view.Plan.Steps.Length);
        grade.Disabled=!view.Riding || busy || view.Trainer?.CadenceRpm is not (>=50 and <=250);
        if (limits != shownLimits && limits is not null)
        {
            ergWatts.MinValue = limits.Minimum;
            ergWatts.MaxValue = limits.Maximum;
            ergWatts.Step = limits.Increment;
        }
        shownLimits = limits;
        arm.Disabled = !view.Riding || busy || (bluetooth && (limits is null || view.Trainer?.CadenceRpm is not (>= 50 and <= 250))) ||
            (view.Plan is not null && (view.WorkoutErg || view.Training.Target(view.Plan) is null));
        release.Disabled = !busy && !view.WorkoutErg;
        release.Text=view.Erg?.Grade==true ? "Arrêter la pente" : "Arrêter l’ERG";
        ergState.Text = view.Erg?.Applied is {} w && busy && view.Erg.Message != "Arrêt en cours…"
            ? view.Erg.Grade ? $"{w/100.0:F2} % acquittés" : $"{w} W acquittés" : view.Erg?.Message ?? "";
        if (limits is not null && ergState.Text.Length == 0 && arm.Disabled && !busy)
            ergState.Text = view.Riding ? "Cadence requise · 50 à 250 tr/min" : "Disponible pendant la sortie";
        trace.Observe(view.Trainer?.Watts);
        status.Text = view.Status;
        static string Number(double? value, string format) => value?.ToString(format) ?? "—";
        metrics.Text = $"{Number(view.Trainer?.Watts,"F0")} W     {Number(view.Trainer?.CadenceRpm,"F0")} tr/min     {Number(view.Trainer?.SpeedKph,"F1")} km/h     {Number(view.Bpm,"F0")} bpm";
        var t = TimeSpan.FromSeconds(view.Seconds);
        duration.Text = $"Temps enregistré   {(int)t.TotalHours:D2}:{t.Minutes:D2}:{t.Seconds:D2}";
        start.Text = view.HasRide ? "Reprendre" : "Démarrer";
        start.Disabled = view.Riding || busy || !view.CanStart;
        pause.Disabled = !view.Riding;
        finish.Disabled = !view.HasRide;
        var records=Volatile.Read(ref completedRows);
        if (records!=null && !ReferenceEquals(records,shownRows))
        {
            string? id=records.FirstOrDefault()?.Id==shownRows?.FirstOrDefault()?.Id
                ? shownRows?.ElementAtOrDefault(completed.Selected)?.Id : null;
            shownRows=records;
            completed.Clear();
            foreach(var item in records) completed.AddItem(item.Caption+" · "+item.Status);
            if (records.Count>0) completed.Select(Math.Max(0,records.FindIndex(r=>r.Id==id)));
            ShowRating();
        }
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
            history.Text = rows.Count == 0 ? "Aucune sortie terminée." : string.Join("\n", rows.Select(r =>
                $"{r.Started.LocalDateTime:dd/MM HH:mm}    {(r.Source == MeasurementSource.Bluetooth ? "Bluetooth" : "Simulation")}    " +
                $"{TimeSpan.FromSeconds(r.Seconds):g}    {Number(r.DistanceKm,"F2")} km    " +
                $"{Number(r.AverageWatts,"F0")} W moy.    {Number(r.PeakWatts,"F0")} W max.    {Number(r.AverageBpm,"F0")} bpm moy."));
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
