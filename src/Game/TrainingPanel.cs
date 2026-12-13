using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Godot;
using System.Net;
using System.Text;
using System.Text.Json;
using System.Runtime.InteropServices.WindowsRuntime;
using Windows.Security.Cryptography.DataProtection;
using IO = System.IO;

public partial class TrainingPanel : VBoxContainer
{
    internal static string Folder => System.Environment.GetEnvironmentVariable("CYCLINGSIMULATOR_DATA_DIR") ??
        IO.Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.LocalApplicationData),"CyclingSimulator");
    private readonly CancellationTokenSource stop = new();
    internal static readonly System.Net.Http.HttpClient Http = new(new HttpClientHandler { AllowAutoRedirect=false, UseCookies=false })
        { Timeout=TimeSpan.FromSeconds(20), MaxResponseContentBufferSize=4*1024*1024 };
    private readonly OptionButton plans = new(){Name="Workouts"};
    private readonly LineEdit secret = new() { Secret=true, PlaceholderText="Jeton personnel Tredict", CustomMinimumSize=new(230,0) };
    private readonly Label info = new(), preview = new() { AutowrapMode=TextServer.AutowrapMode.WordSmart };
    private readonly VBoxContainer settings = new();
    private readonly IntervalChart chart=new() { CustomMinimumSize=new(0,44), Visible=false };
    private readonly LineEdit date = new() { CustomMinimumSize=new(120,0), PlaceholderText="AAAA-MM-JJ" };
    private TredictReadProbe.Entry[] entries = [];
    private TredictReadProbe.Entry[] downloaded = [];
    private TredictReadProbe.Entry[] choices = [];
    private readonly TredictReadProbe api = new(Http);
    private string? token;
    public string? Token => Volatile.Read(ref token);
    public int Ftp { get; set; }
    public event Action<TrainingPlan?>? Selected;
    private Button load = null!, refresh = null!;
    private bool busy, locked;
    internal bool Preparing { get; private set; }
    private DateTime today,confirmedDay;
    private EntryChoice? todayChoice;
    private sealed record EntryChoice(TredictReadProbe.Entry Entry,bool Cached);
    internal readonly Button Today=new(){Name="Today",Text="Séance du jour",CustomMinimumSize=new(255,38),ClipText=true};
    internal readonly Label TodayStatus=new(){AutowrapMode=TextServer.AutowrapMode.WordSmart};
    internal void OpenConnection()
    {
        if(!locked) connection.Visible=true;
    }
    private readonly VBoxContainer connection=new(){Visible=false};
    private void ShowToday()
    {
        today=DateTime.Today;
        var item=(confirmedDay==today ? entries : choices).FirstOrDefault(e=>e.Date.LocalDateTime.Date==today && string.IsNullOrEmpty(e.ExecutedId)
            && !entries.Any(current=>current.Id==e.Id && (current.Revision!=e.Revision || !string.IsNullOrEmpty(current.ExecutedId))));
        todayChoice=item==null ? null : new(item,downloaded.Contains(item));
        Today.Text=item==null ? Token==null ? "Configurer Tredict" : "Actualiser la journée" :
            $"Aujourd’hui   ·   {item.Name}";
        Today.TooltipText=item==null ? "Séance du jour" : Today.Text;
        TodayStatus.Text=item==null ? Token==null ? "Connecte Tredict dans Préparation." : "Aucune séance à préparer dans le calendrier local." :
            $"{item.Date.LocalDateTime:HH:mm}   ·   {item.Name}"+(todayChoice!.Cached ? "   ·   hors ligne" : "");
    }
    internal void LoadToday(Action settingsPage)
    {
        if(busy || locked) return;
        ShowToday();
        if(Ftp<=0 && (todayChoice!=null || Token!=null))
        {
            settingsPage();
            info.Text="Renseigne ta FTP dans le profil avant de préparer une séance.";
            return;
        }
        if(todayChoice==null && Token!=null)
        {
            _=Execute(async()=>{ await FetchToday(); if(todayChoice!=null) await PrepareToday(); else settingsPage(); });
            return;
        }
        if(todayChoice==null || (!todayChoice.Cached && Token==null)) { settingsPage(); OpenConnection(); return; }
        _=Execute(PrepareToday);
    }
    private async Task PrepareToday()
    {
        if(todayChoice==null || locked) return;
        plans.Select(4+Array.IndexOf(choices,todayChoice.Entry));
        await Prepare();
    }
    private async Task FetchToday()
    {
        if(Token is not {} key) return;
        var day=DateTime.Today;
        using var timeout=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        timeout.CancelAfter(TimeSpan.FromSeconds(5));
        var list=await api.Calendar(key,day,day.AddDays(1),timeout.Token);
        confirmedDay=day;
        entries=list.Concat(entries.Where(e=>e.Date.LocalDateTime.Date!=day)).DistinctBy(e=>e.Id).OrderBy(e=>e.Date).ToArray();
        await Save(IO.Path.Combine(Cache,"calendar.json"),JsonSerializer.SerializeToUtf8Bytes(entries));
        Populate();
    }
    private static string Cache => IO.Path.Combine(Folder,"workouts");
    private static string Credential => IO.Path.Combine(Folder,"tredict-user.bin");

    public override void _Ready()
    {
        AddChild(settings);
        var row = new HBoxContainer();
        settings.AddChild(row);
        row.AddChild(plans);
        plans.FitToLongestItem=false;
        plans.CustomMinimumSize=new(235,0);
        load = Button(row,"Préparer la séance",() => _ = Execute(Prepare));
        load.Name="PrepareWorkout";
        var toggle = new Button {Text="Calendrier Tredict"};
        row.AddChild(toggle);
        settings.AddChild(connection);
        toggle.Pressed += () => connection.Visible = !connection.Visible;
        var auth = new HBoxContainer();
        connection.AddChild(auth);
        auth.AddChild(secret);
        Button(auth,"Enregistrer le jeton",() => _ = Execute(SaveToken));
        date.Text=DateTime.Today.ToString("yyyy-MM-dd");
        auth.AddChild(date);
        refresh=Button(auth,"Charger 3 semaines",() => _ = Execute(Refresh));
        settings.AddChild(info);
        AddChild(preview);
        AddChild(chart);
        Populate();
        _ = Execute(Restore);
    }
    private static Button Button(Container row,string text,Action action)
    {
        var b = new Button { Text=text };
        b.Pressed+=action;
        row.AddChild(b);
        return b;
    }
    private async Task Execute(Func<Task> action)
    {
        if (busy) return;
        busy=true;
        try { await action(); }
        catch (Exception e) when (!stop.IsCancellationRequested)
        {
            info.Text=e switch {
                HttpRequestException { StatusCode: HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden } => "Tredict refuse le jeton. Vérifie le droit de lecture.",
                HttpRequestException or TaskCanceledException => "Tredict indisponible. Les séances déjà téléchargées restent accessibles.",
                InvalidDataException => e.Message,
                _ => "Lecture impossible. Vérifie le jeton, la date et les fichiers locaux." };
            TodayStatus.Text=info.Text;
            Today.TooltipText=info.Text;
        }
        catch (Exception) when (stop.IsCancellationRequested) { }
        finally { busy=false; }
    }
    private async Task Restore()
    {
        IO.Directory.CreateDirectory(Cache);
        var file=IO.Path.Combine(Cache,"calendar.json");
        if (IO.File.Exists(file)) entries=JsonSerializer.Deserialize<TredictReadProbe.Entry[]>(await IO.File.ReadAllBytesAsync(file,stop.Token)) ?? [];
        var saved=IO.Path.Combine(Cache,"downloaded.json");
        if (IO.File.Exists(saved)) downloaded=JsonSerializer.Deserialize<TredictReadProbe.Entry[]>(await IO.File.ReadAllBytesAsync(saved,stop.Token)) ?? [];
        Populate();
        if (IO.File.Exists(Credential))
        {
            byte[] encrypted = await IO.File.ReadAllBytesAsync(Credential,stop.Token);
            var plain = await new DataProtectionProvider().UnprotectAsync(encrypted.AsBuffer()).AsTask(stop.Token);
            Volatile.Write(ref token,Encoding.UTF8.GetString(plain.ToArray()));
            ShowToday();
            await FetchToday();
        }
    }
    private async Task SaveToken()
    {
        string input=secret.Text.Trim();
        if (input.Length==0) { info.Text="Saisis ton jeton personnel dans le champ masqué."; return; }
        var encrypted=await new DataProtectionProvider("LOCAL=user").ProtectAsync(Encoding.UTF8.GetBytes(input).AsBuffer()).AsTask(stop.Token);
        await Save(Credential,encrypted.ToArray());
        Volatile.Write(ref token,input);
        secret.Clear();
        info.Text="Jeton protégé sur ce PC.";
        await FetchToday();
    }
    private async Task Save(string path,byte[] data)
    {
        string temp=path+"."+Guid.NewGuid().ToString("N")+".tmp";
        try { await IO.File.WriteAllBytesAsync(temp,data,stop.Token); IO.File.Move(temp,path,true); }
        finally { if (IO.File.Exists(temp)) IO.File.Delete(temp); }
    }
    private void Populate()
    {
        int previous=plans.Selected;
        var selected=previous>=4 ? choices.ElementAtOrDefault(previous-4) : null;
        plans.Clear();
        plans.AddItem("Sortie libre");
        plans.AddItem("Séance locale · 3 × 10 min");
        plans.AddItem("Test FTP · 20 minutes");
        plans.AddItem("Test FTP · rampe");
        choices=entries.Concat(downloaded).DistinctBy(e=>(e.Id,e.Revision)).ToArray();
        foreach (var e in choices) plans.AddItem($"{e.Date.LocalDateTime:dd/MM HH:mm} · {e.Name}"+(downloaded.Contains(e) ? " · hors ligne" : ""));
        if(selected!=null && Array.IndexOf(choices,selected) is int index && index>=0) plans.Select(index+4);
        else if(previous>=0 && previous<4) plans.Select(previous);
        ShowToday();
    }
    private async Task Refresh()
    {
        if (Token is not {} key) { info.Text="Enregistre un jeton Tredict pour charger le calendrier."; return; }
        if (!DateOnly.TryParseExact(date.Text,"yyyy-MM-dd",out var day)) { info.Text="Date attendue au format AAAA-MM-JJ."; return; }
        var start=day.ToDateTime(TimeOnly.MinValue,DateTimeKind.Local);
        var fetched=await api.Calendar(key,start,start.AddDays(21),stop.Token);
        await Save(IO.Path.Combine(Cache,"calendar.json"),JsonSerializer.SerializeToUtf8Bytes(fetched));
        entries=fetched;
        confirmedDay=start<=DateTime.Today && DateTime.Today<start.AddDays(21) ? DateTime.Today : default;
        Populate();
        if (entries.Length>0) plans.Select(4);
        info.Text=$"{entries.Length} séance(s) cycliste(s). Sélectionne une séance puis prépare-la.";
    }
    private async Task Prepare()
    {
        Preparing=true;
        try { await ReadPlan(); }
        finally { Preparing=false; }
    }
    private async Task ReadPlan()
    {
        if (locked) return;
        int choice=plans.Selected;
        if (choice==0) { Selected?.Invoke(null); info.Text="Sortie libre prête."; return; }
        if (Ftp<=0) { info.Text="Renseigne ta FTP dans le profil avant de préparer une séance."; return; }
        int ftp=Ftp;
        TrainingPlan plan;
        if (choice==1) plan=TrainingPlan.Example(ftp);
        else if(choice is 2 or 3) plan=Fitness.Protocol(ftp,choice==2 ? FtpTest.Twenty : FtpTest.Ramp);
        else
        {
            var entry=choices[choice-4];
            string digest=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(Encoding.UTF8.GetBytes(entry.Id+"|"+entry.Revision)));
            string path=IO.Path.Combine(Cache,digest+".fit");
            byte[] bytes;
            if (IO.File.Exists(path)) bytes=await IO.File.ReadAllBytesAsync(path,stop.Token);
            else
            {
                if (Token is not {} key) { info.Text="Jeton requis pour le premier téléchargement."; return; }
                bytes=await api.Download(key,entry.Id,stop.Token);
            }
            plan=(await Task.Run(()=>WorkoutPlanReader.Read(bytes,entry.Name,ftp),stop.Token)) with {TredictId=entry.Id};
            if (!IO.File.Exists(path)) await Save(path,bytes);
            if (!downloaded.Contains(entry))
            {
                var saved=downloaded.Append(entry).ToArray();
                await Save(IO.Path.Combine(Cache,"downloaded.json"),JsonSerializer.SerializeToUtf8Bytes(saved));
                downloaded=saved;
                Populate();
                plans.Select(choice);
            }
        }
        if (locked) return;
        Selected?.Invoke(plan);
        info.Text=plan.Test switch {
            FtpTest.Twenty=>"20 min libres après échauffement. Garde une puissance continue.",
            FtpTest.Ramp=>"Paliers de 1 min. Termine à l’arrêt de ton effort. ERG facultatif.",
            _=>"Séance prête. Démarre quand tu veux." };
    }
    public void ShowRide(RideView view)
    {
        locked=view.HasRide;
        if(today!=DateTime.Today) ShowToday();
        Today.Disabled=busy || locked;
        settings.Visible=!locked;
        load.Disabled=busy;
        refresh.Disabled=busy;
        var plan=view.Plan;
        chart.Observe(plan,view.Training,view.Riding ? view.Trainer?.Watts : null);
        if (plan is null) { preview.Text=""; preview.Visible=false; return; }
        preview.Visible=true;
        var progress=view.Training;
        string Describe(Interval step) => step.Name + " · " + (step.Distance ? $"{step.Length:0} m" : TimeSpan.FromSeconds(step.Length).ToString(@"h\:mm\:ss")) +
            (step.Watts is {} w ? $" · {w} W" : "") + (step.Cadence is {} c ? $" · {c} tr/min" : "");
        if (!view.HasRide) preview.Text=plan.Name+" · FTP "+plan.Ftp+" W · "+(plan.Steps.Any(s=>s.Distance) ? "durée selon distance" :
            TimeSpan.FromSeconds(plan.Steps.Sum(s=>s.Length)).ToString(@"h\:mm\:ss"))+"\n"+string.Join("   →   ",plan.Steps.Take(16).Select(Describe))+
            (plan.Steps.Length>16 ? $"   … ({plan.Steps.Length} étapes)" : "");
        else if (progress.Index==plan.Steps.Length) preview.Text=$"Séance terminée · {progress.Passed}/{progress.Scored} intervalles réussis · sortie libre";
        else
        {
            var step=plan.Steps[progress.Index];
            string remaining=step.Distance ? $"{step.Length-progress.Progress:0} m" : TimeSpan.FromSeconds(step.Length-progress.Progress).ToString(@"h\:mm\:ss");
            string target=progress.Target(plan) is {} w ? $"{w} W" : "Libre";
            preview.Text=$"{progress.Index+1}/{plan.Steps.Length}   {step.Name}   ·   {target}   ·   {remaining} restants   ·   {progress.Intensity} %"+
                (step.Cadence is {} c ? $"   ·   {c} tr/min" : "")+"\nEnsuite   "+(progress.Index+1<plan.Steps.Length ? Describe(plan.Steps[progress.Index+1]) : "Sortie libre");
        }
    }
    public override void _ExitTree() => stop.Cancel();
}
