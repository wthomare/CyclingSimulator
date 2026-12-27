using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Godot;
using static RideStyle;

public partial class RideScreen
{
    private readonly ScrollContainer performance=new();
    private readonly OptionButton period=new(), sessionChoice=new(){Name="Efforts",FitToLongestItem=false,CustomMinimumSize=new(360,0)};
    private readonly CheckButton simulationStats=new(){Name="SimulationStats",Text="Simulation"};
    private readonly Button importHistory=new(){Text="Importer depuis Tredict"}, proposal=new();
    private readonly Label analysisMessage=new(), totalsInfo=new(), detailInfo=new();
    private readonly Label insightTitle=new(),insightNote=new();
    private readonly Label[] insights=[new(),new(),new(),new(),new(),new()];
    private readonly Label[] captions=[new(),new(),new(),new(),new(),new()];
    private readonly Label[] totals=[new(),new(),new(),new(),new()];
    private readonly EffortChart curve=new(){CustomMinimumSize=new(0,135)};
    private readonly GridContainer zones=new(){Columns=2};
    private Activity[] activities=[], selection=[];
    private AthleteProfile? analysedProfile;
    private CancellationTokenSource? importing;
    private CancellationTokenSource? analysis;
    private PerformanceCache? cachedEfforts;
    private int? suggested;

    private void BuildPerformance(Container page)
    {
        page.AddChild(performance);
        var col=ScrollPage(performance);
        var filters=Strip(col);
        foreach(var name in new[]{"Cette semaine","Ce mois","Cette année","Tout l’historique","30 derniers jours","90 derniers jours","365 derniers jours"}) period.AddItem(name);
        filters.AddChild(period);
        filters.AddChild(simulationStats);
        filters.AddChild(Spacer());
        filters.AddChild(analysisMessage);
        Format(analysisMessage,16,Muted);
        filters.AddChild(importHistory);
        importHistory.Pressed+=ImportActivities;
        period.ItemSelected+=_=>FilterActivities();
        simulationStats.Toggled+=_=>FilterActivities();
        var summary=Card(col,"");
        var line=Strip(summary);
        Stat(line,"Sorties",totals[0],"");
        Stat(line,"Temps actif   h / min / s",totals[1],"");
        Stat(line,"Distance",totals[2],"km");
        Stat(line,"Dénivelé positif",totals[3],"m");
        Stat(line,"Charge",totals[4],"TSS");
        Format(totalsInfo,16,Muted);
        summary.AddChild(totalsInfo);
        var efforts=Card(col,"PUISSANCE MAXIMALE MOYENNE   /   W");
        var picker=Strip(efforts);
        picker.AddChild(sessionChoice);
        sessionChoice.ItemSelected+=_=>DrawEffort();
        picker.AddChild(detailInfo);
        Format(detailInfo,20,Paper,Digits);
        picker.AddChild(Spacer());
        Accent(proposal);
        proposal.Visible=false;
        proposal.Pressed+=ApplyEstimate;
        picker.AddChild(proposal);
        efforts.AddChild(curve);
        var insightsPanel=Card(col,"");
        insightTitle.Name="AnalysisTitle";
        Format(insightTitle,19,Lime,Digits);
        insightsPanel.AddChild(insightTitle);
        var metrics=Strip(insightsPanel);
        for(int i=0;i<insights.Length;i++)
        {
            var cell=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};
            metrics.AddChild(cell);
            Format(captions[i],16,Muted);
            Format(insights[i],30,Paper,Digits);
            cell.AddChild(captions[i]);
            cell.AddChild(insights[i]);
        }
        Format(insightNote,16,Muted);
        insightNote.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        insightsPanel.AddChild(insightNote);
        var split=Card(col,"TEMPS PAR ZONE   /   PROFIL ACTUEL");
        split.AddChild(zones);
        zones.AddThemeConstantOverride("h_separation",24);
        zones.AddThemeConstantOverride("v_separation",3);
        split.AddChild(Text("Puissance en % de FTP   ·   Fréquence cardiaque en % de réserve   ·   — donnée absente",15,Muted));
    }

    private async void ImportActivities()
    {
        if(importing!=null) { importing.Cancel(); return; }
        if(training.Token is not {} key) { analysisMessage.Text="Enregistre le jeton dans Préparation."; return; }
        if(displayed?.HasRide!=false) { analysisMessage.Text="Termine la sortie avant l’import."; return; }
        using var source=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        importing=source;
        importHistory.Text="Annuler l’import";
        analysisMessage.Text="Lecture de Tredict…";
        var progress=new Progress<int>(n=>{if(importing==source && !source.IsCancellationRequested) analysisMessage.Text=$"{n} sorties importées…";});
        string report;
        try
        {
            var result=await Task.Run(()=>new TredictReadProbe(TrainingPanel.Http).ImportHistory(key,TrainingPanel.Folder,source.Token,progress));
            report=$"{result.Added} ajoutée(s) · {result.Skipped} ignorée(s)";
        }
        catch(OperationCanceledException) when(source.IsCancellationRequested) { report="Import arrêté. Sorties déjà reçues conservées."; }
        catch(HttpRequestException e) when((int?)e.StatusCode is 401 or 403) { report="Accès refusé. Vérifie le droit activityRead."; }
        catch(Exception) { report="Import interrompu. Relance pour continuer."; }
        importing=null;
        if(stop.IsCancellationRequested) return;
        importHistory.Text="Importer depuis Tredict";
        RefreshPerformance(report);
    }

    private async void RefreshPerformance(string message="")
    {
        analysis?.Cancel();
        using var request=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        analysis=request;
        var athlete=Volatile.Read(ref savedProfile);
        var cancel=request.Token;
        if(importing==null) analysisMessage.Text="Analyse locale…";
        try
        {
            string folder=TrainingPanel.Folder;
            if(cachedEfforts?.Matches(folder,athlete)!=true) cachedEfforts=new(folder,athlete);
            var cache=cachedEfforts;
            var (loaded,unreadable)=await Task.Run(()=>RideStore.ReadPerformance(folder,athlete,cancel,cache),cancel);
            if(cancel.IsCancellationRequested || request!=analysis) return;
            activities=loaded;
            analysedProfile=athlete;
            FilterActivities();
            if(importing==null) analysisMessage.Text=unreadable==0 ? message :
                $"{message}  ·  Imports illisibles conservés sur ce PC ({unreadable})".TrimStart(' ','·');
        }
        catch(Exception)
        {
            if(!cancel.IsCancellationRequested && request==analysis) analysisMessage.Text="Historique illisible. Données conservées.";
        }
        finally { if(analysis==request) analysis=null; }
    }

    private void FilterActivities()
    {
        DateTime from=Fitness.Since(DateTime.Today,(Period)period.Selected);
        selection=activities.Where(r=>r.Simulated==simulationStats.ButtonPressed && r.Start.LocalDateTime>=from &&
            r.Start.LocalDateTime<DateTime.Today.AddDays(1)).ToArray();
        totals[0].Text=selection.Length.ToString();
        totals[1].Text=selection.Length==0 ? "—" : Hours(selection.Sum(r=>(long)r.Results.Seconds));
        string Total(Func<Activity,double?> get,double scale=1,string format="N0")=>
            selection.Any(a=>get(a)!=null) ? (selection.Sum(get)!.Value/scale).ToString(format) : "—";
        totals[2].Text=Total(a=>a.Metres,1000,"N1");
        totals[3].Text=Total(a=>a.Ascent);
        totals[4].Text=Total(a=>a.Results.Stress);
        totalsInfo.Text=selection.Length==0 ? "Aucune sortie sur cette période. Les simulations sont séparées." :
            (simulationStats.ButtonPressed ? "Simulation" : "Bluetooth et Tredict")+
            $"   ·   Distance disponible sur {selection.Count(a=>a.Metres!=null)}/{selection.Length}   ·   D+ sur {selection.Count(a=>a.Ascent!=null)}/{selection.Length}   ·   TSS sur {selection.Count(a=>a.Results.Stress!=null)}/{selection.Length}";
        sessionChoice.Clear();
        sessionChoice.AddItem("Toutes les sorties de la période");
        foreach(var a in selection) sessionChoice.AddItem($"{a.Start.LocalDateTime:dd/MM/yy HH:mm}   ·   {a.Name}");
        DrawEffort();
    }

    private static string Hours(long seconds)=>$"{seconds/3600:00}:{seconds/60%60:00}:{seconds%60:00}";
    private void DrawEffort()
    {
        var single=sessionChoice.Selected>0 ? selection[sessionChoice.Selected-1].Results : null;
        DrawInsights(single?.Quality);
        Effort[] group=single!=null ? [single] : selection.Select(a=>a.Results).ToArray();
        curve.Watts=Enumerable.Range(0,Fitness.Durations.Length).Select(i=>group.Max(e=>e.Curve[i])).ToArray();
        curve.QueueRedraw();
        detailInfo.Text=single==null ? "Choisis une sortie pour voir NP, IF et TSS" :
            $"NP   {single.Normalized?.ToString("0")??"—"} W     IF   {single.Intensity?.ToString("0.00")??"—"}     TSS   {single.Stress?.ToString("0")??"—"}";
        suggested=single!=null ? single.Proposal : period.Selected==(int)Period.Days30 ?
            Fitness.Trend(selection,DateTime.Today,analysedProfile?.FtpWatts??0) : null;
        if(suggested.HasValue)
        {
            if(single==null) detailInfo.Text="Progression sur 5 et 20 min · 2 jours sur 30";
            proposal.TooltipText=single==null ? "Estimation indicative sur deux sorties libres. Une confirmation actualise le profil local." :
                "Estimation indicative du test. Une confirmation actualise le profil local.";
        }
        proposal.Visible=suggested!=null && suggested!=analysedProfile?.FtpWatts && analysedProfile!=null && !simulationStats.ButtonPressed && displayed?.HasRide==false;
        proposal.Text=$"Appliquer la FTP de {suggested} W";
        foreach(var child in zones.GetChildren()) {zones.RemoveChild(child);child.QueueFree();}
        for(int i=0;i<7;i++)
        {
            ZoneRow("Puissance",i,group.Sum(e=>e.PowerZones[i]),group.Sum(e=>e.PowerZones.Sum()));
            if(i<5) ZoneRow("FC",i,group.Sum(e=>e.HeartZones[i]),group.Sum(e=>e.HeartZones.Sum()));
            else zones.AddChild(Spacer());
        }
    }
    private void DrawInsights(RideQuality? quality)
    {
        static string Number(double? n,string unit,string format="0.#") =>
            n.HasValue ? n.Value.ToString(format)+unit : "—";
        void Metric(int i,string title,string value)
        {
            captions[i].Text=title;
            insights[i].Text=value;
        }
        if(quality is {} q)
        {
            insightTitle.Text="RÉGULARITÉ ET RENDEMENT   /   SORTIE SÉLECTIONNÉE";
            Metric(0,"Variation de puissance",Number(q.VariationPercent," %"));
            Metric(1,"Dans la cible ERG",q.ErgSeconds>0 ? Number(100d*q.ErgHits/q.ErgSeconds," %") : "—");
            Metric(2,"Temps en ERG",q.ErgSeconds>0 ? Hours(q.ErgSeconds) : "—");
            Metric(3,"Watts / bpm",Number(q.WattsPerBeat,"","0.00"));
            Metric(4,"Puissance et FC",q.PairedSeconds>0 ? Hours(q.PairedSeconds) : "—");
            Metric(5,"Dérive sur 20 min",Number(q.DriftPercent," %","+0.0;-0.0;0.0"));
            insightNote.Text="ERG à ±10 % de la consigne enregistrée. "+
                (q.DriftStart is int start ? $"Bloc stable de {Hours(start)} à {Hours(start+1200)}. Une dérive positive indique moins de watts par bpm en seconde moitié."
                : "Dérive disponible après 5 min puis 20 min stables et continues avec puissance et fréquence cardiaque.");
            return;
        }
        var report=TrainingInsights.Calculate(activities,DateTime.Today,simulationStats.ButtonPressed);
        insightTitle.Text="CHARGE ET FATIGUE   /   7 JOURS     ·     PROGRESSION   /   28 JOURS CONTRE LES 28 PRÉCÉDENTS";
        Metric(0,"Charge sur 7 jours",Number(report.WeekStress," TSS","0"));
        Metric(1,"Moy. des 4 sem. avant",Number(report.PreviousWeeklyStress," TSS","0"));
        Metric(2,"Ressenti moyen",Number(report.MeanRpe," / 10"));
        int[] spans=[1,5,20];
        for(int i=0;i<3;i++)
            Metric(3+i,$"Meilleur effort · {spans[i]} min",Number(report.Changes[i]," %","+0.0;-0.0;0.0"));
        string delta=Number(report.LoadDifference," TSS","+0;-0;0");
        insightNote.Text=$"Écart à la charge habituelle   {delta}    ·    {report.ActiveDays} j actifs    ·    charge connue sur {report.Known}/{report.Rides} sorties    ·    {report.Ratings} ressenti(s). "+
            "Ces repères de fatigue restent indicatifs. Fenêtres indépendantes du filtre de période. Sélectionne une sortie pour son bilan.";
    }

    private void ZoneRow(string name,int i,int count,int total)
    {
        string[] colors=["#7794bb","#63dae7","#9ae194","#d9f36b","#f1bd61","#ff8774","#fc74b5"];
        var row=Strip(zones);
        row.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        string[] bounds=name=="FC" ? ["≤60","60–70","70–80","80–90",">90"] : ["≤55","55–75","75–90","90–105","105–120","120–150",">150"];
        var title=Text($"{name}   Z{i+1}     {bounds[i]} %",16,Paper,Digits);
        title.CustomMinimumSize=new(154,0);
        row.AddChild(title);
        var track=new ColorRect{Color=Edge,CustomMinimumSize=new(0,8),SizeFlagsHorizontal=SizeFlags.ExpandFill,SizeFlagsVertical=SizeFlags.ShrinkCenter};
        row.AddChild(track);
        track.AddChild(new ColorRect{Color=new(colors[i]),AnchorRight=total>0 ? (float)count/total : 0,AnchorBottom=1});
        var time=Text(total==0 ? "—" : (Hours(count)),16,Muted,Digits);
        time.CustomMinimumSize=new(74,0);
        row.AddChild(time);
    }
    private void ApplyEstimate()
    {
        if(analysedProfile is not {} current || suggested is not int value || simulationStats.ButtonPressed) return;
        proposal.Visible=false;
        controller.Enqueue((ride,store)=>{
            if(ride.View.HasRide || store.LoadProfile()!=current) return;
            var updated=current with {FtpWatts=value};
            store.SaveProfile(updated);
            ride.Choose(null);
            Volatile.Write(ref savedProfile,updated);
            Interlocked.Increment(ref profileRevision);
        });
    }
}
