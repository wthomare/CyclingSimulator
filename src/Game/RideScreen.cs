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
        var scroll = new ScrollContainer();
        AddChild(scroll);
        var column = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        column.AddThemeConstantOverride("separation", 12);
        scroll.AddChild(column);
        column.AddChild(new Control { CustomMinimumSize = new Vector2(0, 20) });
        Label heading = new() { Text = "Sortie vélo" };
        heading.AddThemeFontSizeOverride("font_size", 44);
        column.AddChild(heading);
        source.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        source.AddItem("Mon home trainer · Bluetooth");
        source.AddItem("Home trainer simulé");
        preferred = args.Contains("--ride-smoke") ? MeasurementSource.Virtual : MeasurementSource.Bluetooth;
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
        ergRow.AddChild(release);
        ergRow.AddChild(ergState);
        arm.Pressed += () =>
        {
            int watts = (int)ergWatts.Value;
            commands.Enqueue((ride, _) => ride.StartErg(watts));
        };
        release.Pressed += () => selectedFeed?.CancelErg();
        ergWatts.ValueChanged += v => commands.Enqueue((ride, _) => ride.AdjustErg((int)v));

        var buttons = new HBoxContainer();
        buttons.AddThemeConstantOverride("separation", 12);
        column.AddChild(buttons);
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
            commands.Enqueue((_, store) => Volatile.Write(ref summaries, store.Recent()));
        });
        column.AddChild(profile);
        column.AddChild(new HSeparator());
        column.AddChild(new Label { Text = "Dernières sorties" });
        column.AddChild(history);
        profile.Save += value => commands.Enqueue((_, store) =>
        {
            store.SaveProfile(value);
            Volatile.Write(ref savedProfile, value);
            Interlocked.Increment(ref profileRevision);
        });
        worker = Task.Run(Run);
        if ((args.Contains("--ride-smoke") || args.Contains("--ble-scan-smoke")) && DisplayServer.GetName() == "headless" &&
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
            Volatile.Write(ref savedPair, store.LoadSensors());
            var ride = session = new RideSession(store, TimeProvider.System, preferred);
            using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(200));
            do
            {
                bool end = closing;
                ride.Tick();
                while (commands.TryDequeue(out var command)) command(ride, store);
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
            shownRevision = revision;
        }
        var view = Volatile.Read(ref snapshot);
        if (view is null || ReferenceEquals(displayed, view)) return;
        if (displayed?.Source != view.Source || (view.HasRide && displayed is { HasRide: false })) trace.Reset();
        displayed = view;
        bool bluetooth = view.Source == MeasurementSource.Bluetooth;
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
        targetRow.Visible = !bluetooth;
        var limits = view.Erg?.Limits;
        ergRow.Visible = bluetooth && (limits is not null || busy || !string.IsNullOrEmpty(view.Erg?.Message));
        if (limits != shownLimits && limits is not null)
        {
            ergWatts.MinValue = limits.Minimum;
            ergWatts.MaxValue = limits.Maximum;
            ergWatts.Step = limits.Increment;
        }
        shownLimits = limits;
        arm.Disabled = !view.Riding || busy || limits is null || view.Trainer?.CadenceRpm is not (>= 50 and <= 250);
        release.Disabled = !busy;
        ergState.Text = view.Erg?.Applied is {} w && busy && view.Erg.Message != "Arrêt en cours…"
            ? $"{w} W acquittés" : view.Erg?.Message ?? "";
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
