using CyclingSimulator.Infrastructure;
using Godot;

public partial class RideSensorPanel : VBoxContainer
{
    public event Action<BluetoothFeed?>? InputChanged;
    public event Action<PairedSensors?>? PairChanged;
    private readonly Button scan = new() { Text = "Rechercher les capteurs", Name = "Scan" };
    private readonly Button connect = new() { Text = "Connecter", Disabled = true };
    private readonly Button forget = new() { Text = "Oublier les capteurs", Visible = false };
    private readonly OptionButton trainer = new() { Name = "TrainerList" }, strap = new();
    private readonly Label info = new();
    private readonly CancellationTokenSource lifetime = new();
    private CancellationTokenSource? link;
    private Task? followers;
    private Task<SensorChoice[]>? scanning;
    private SensorChoice[] choices = [];
    private sealed class LinkStatus { public string Bike = "Connexion…", Heart = "Sans ceinture"; }
    private LinkStatus? current;
    private bool riding;
    private PairedSensors? remembered;

    public override void _Ready()
    {
        var row = new HBoxContainer();
        row.AddThemeConstantOverride("separation", 10);
        AddChild(row);
        row.AddChild(scan);
        trainer.AddItem("Choisir le home trainer");
        trainer.FitToLongestItem=false;
        trainer.CustomMinimumSize=new(198,0);
        strap.FitToLongestItem=false;
        strap.CustomMinimumSize=new(145,0);
        strap.AddItem("Sans ceinture");
        row.AddChild(trainer);
        row.AddChild(strap);
        row.AddChild(connect);
        row.AddChild(forget);
        forget.Pressed += () =>
        {
            StopLinks();
            remembered = null;
            forget.Visible = false;
            PairChanged?.Invoke(null);
        };
        AddChild(info);
        info.Text = "Réveille le Tacx en pédalant, puis recherche les capteurs.";
        scan.Pressed += () =>
        {
            if (scanning is not null) return;
            scanning = Task.Run(() => WindowsRideSensors.Scan(lifetime.Token));
            info.Text = "Recherche Bluetooth en cours…";
            UpdateControls();
        };
        trainer.ItemSelected += _ => UpdateControls();
        strap.ItemSelected += _ => UpdateControls();
        connect.Pressed += Connect;
    }

    private void Connect()
    {
        if (trainer.Selected < 1 || trainer.Selected == strap.Selected || riding) return;
        var bike = choices[trainer.Selected - 1];
        var heart = strap.Selected > 0 ? choices[strap.Selected - 1] : null;
        var pair = new PairedSensors(bike.Id, bike.Name, heart?.Id, heart?.Name);
        PairChanged?.Invoke(pair);
        Restore(pair, true);
    }

    public void Restore(PairedSensors? pair, bool connectNow)
    {
        remembered = pair;
        forget.Visible = pair is not null;
        if (pair is null || !connectNow) return;
        StopLinks();
        var input = new BluetoothFeed(TimeProvider.System);
        var state = current = new LinkStatus();
        link = CancellationTokenSource.CreateLinkedTokenSource(lifetime.Token);
        var token = link.Token;
        var bike = Task.Run(() => WindowsRideSensors.Follow(pair.TrainerId, false, input,
            s => Volatile.Write(ref state.Bike, s), token));
        Task hr = Task.CompletedTask;
        if (pair.HeartId is {} hrId)
        {
            hr = Task.Run(() => WindowsRideSensors.Follow(hrId, true, input,
                s => Volatile.Write(ref state.Heart, s), token));
        }
        followers = Task.WhenAll(bike, hr);
        InputChanged?.Invoke(input);
    }

    public void ReconnectRemembered() => Restore(remembered, true);

    public void StopLinks()
    {
        current = null;
        if (link is not {} old) return;
        old.Cancel();
        _ = followers!.ContinueWith(task => { _ = task.Exception; old.Dispose(); }, TaskScheduler.Default);
        link = null;
        followers = null;
        info.Text = "Capteurs déconnectés";
        InputChanged?.Invoke(null);
    }

    public void SetRiding(bool active)
    {
        if (riding == active) return;
        riding = active;
        UpdateControls();
    }

    private void UpdateControls()
    {
        scan.Disabled = riding || scanning is not null;
        trainer.Disabled = strap.Disabled = scan.Disabled;
        forget.Disabled = riding;
        connect.Disabled = scan.Disabled || trainer.Selected < 1 || trainer.Selected == strap.Selected;
    }

    public override void _Process(double delta)
    {
        if (scanning is { IsCompleted: true } result)
        {
            scanning = null;
            try
            {
                choices = result.GetAwaiter().GetResult();
                SetMeta("scan_ok", true);
                trainer.Clear(); strap.Clear();
                trainer.AddItem("Choisir le home trainer"); strap.AddItem("Sans ceinture");
                foreach (var choice in choices)
                {
                    trainer.AddItem(choice.Name); strap.AddItem(choice.Name);
                }
                info.Text = choices.Length == 0 ? "Aucun appareil détecté. Réveille les capteurs puis réessaie."
                    : "Choisis le home trainer et, si tu la portes, ta ceinture.";
            }
            catch (Exception ex) { info.Text = ex is IOException ? ex.Message : "Recherche impossible. Vérifie le Bluetooth de Windows."; }
            UpdateControls();
        }
        if (current is {} state && scanning is null)
            info.Text = $"{remembered?.TrainerName} · {Volatile.Read(ref state.Bike)}     {remembered?.HeartName ?? "FC"} · {Volatile.Read(ref state.Heart)}";
    }

    public override void _ExitTree()
    {
        StopLinks();
        lifetime.Cancel();
        if (scanning is {} task) _ = task.ContinueWith(t => { _ = t.Exception; lifetime.Dispose(); }, TaskScheduler.Default);
        else lifetime.Dispose();
    }
}
