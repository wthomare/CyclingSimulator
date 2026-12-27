using Godot;
using CyclingSimulator.Infrastructure;
using static RideStyle;

public partial class RideScreen
{
    private readonly ScrollContainer connections=new();
    private readonly StravaSession strava=new();
    private readonly LineEdit clientId=new(){PlaceholderText="Client ID",CustomMinimumSize=new(125,0)};
    private readonly LineEdit clientSecret=new(){Secret=true,PlaceholderText="Client Secret",SizeFlagsHorizontal=SizeFlags.ExpandFill};
    private readonly Label stravaInfo=new(),tredictInfo=new(),queueInfo=new(),delivery=new();
    private readonly Button linkStrava=new(){Text="Autoriser",Name="AuthorizeStrava"},forgetStrava=new(){Text="Déconnecter ce PC"};
    private readonly Button sendStrava=new(){Text="Envoyer à Strava",Name="SendStrava"};
    private readonly Button sendTredict=new(){Text="Envoyer à Tredict",Name="SendTredict"};
    private readonly Button openStrava=new(){Text="Voir sur Strava",Name="ViewStrava"};
    private readonly CheckButton automatic=new(){Text="Envoi automatique des prochaines sorties Bluetooth",Name="AutoStrava"};
    private readonly CheckBox verified=new(){Text="J’ai vérifié que cette sortie est absente de Strava."};
    private readonly OptionButton syncChoice=new(){Name="DeliveryRide",FitToLongestItem=false,SizeFlagsHorizontal=SizeFlags.ExpandFill};
    private readonly Label destinationA=new(),destinationB=new();
    private readonly GridContainer syncTable=new(){Columns=4};
    private long autoOwner;
    private bool authBusy=true;
    private CancellationTokenSource? connecting;
    private string? latestSync;
    private CompletedRide? Chosen=>shownRows?.ElementAtOrDefault(syncChoice.Selected);

    private void BuildConnections(Container page)
    {
        page.AddChild(connections);
        var col=ScrollPage(connections);
        var line=Strip(col);
        line.AddThemeConstantOverride("separation",16);
        VBoxContainer Column()
        {
            var c=new VBoxContainer{SizeFlagsHorizontal=SizeFlags.ExpandFill};
            line.AddChild(c);
            return c;
        }
        var trainingBox=Card(Column(),"TREDICT    /    PLANIFICATION");
        Format(tredictInfo,23,Lime,Digits);
        trainingBox.AddChild(tredictInfo);
        trainingBox.AddChild(training.TodayStatus);
        var options=Strip(trainingBox);
        var setup=new Button{Text="Calendrier et jeton"};
        setup.Pressed+=()=>{Navigate(1);training.OpenConnection();};
        options.AddChild(setup);
        var import=new Button{Text="Historique Tredict"};
        import.Pressed+=()=>Navigate(4);
        options.AddChild(import);
        var help=new Button{Text="ChatGPT et Tredict ↗"};
        help.Pressed+=()=>OS.ShellOpen("https://www.tredict.com/faq/connect-chatgpt-with-tredict/");
        options.AddChild(help);
        var publish=Card(Column(),"STRAVA    /    ACTIVITÉS");
        var state=Strip(publish);
        Format(stravaInfo,20,Paper,Digits);
        state.AddChild(stravaInfo);
        state.AddChild(Spacer());
        var register=new Button{Text="Créer mon application ↗"};
        register.Pressed+=()=>OS.ShellOpen("https://www.strava.com/settings/api");
        state.AddChild(register);
        var inputs=Strip(publish);
        inputs.AddChild(clientId);
        inputs.AddChild(clientSecret);
        inputs.AddChild(linkStrava);
        inputs.AddChild(forgetStrava);
        publish.AddChild(automatic);
        automatic.Toggled+=enabled=>{
            long account=enabled ? strava.Athlete : 0;
            controller.Enqueue((_,store)=>{store.SetAutoOwner(account);Interlocked.Exchange(ref autoOwner,account);});
        };
        linkStrava.Pressed+=()=>Authorize(false);
        forgetStrava.Pressed+=()=>Authorize(true);
        var send=Card(col,"DESTINATIONS    /    SORTIE TERMINÉE");
        var pick=Strip(send);
        pick.AddChild(syncChoice);
        syncChoice.ItemSelected+=_=>verified.ButtonPressed=false;
        var back=new Button{Text="Voir le bilan"};
        back.Pressed+=()=>{if(Chosen!=null) {completed.Select(syncChoice.Selected);ShowRating();} Navigate(2);};
        pick.AddChild(back);
        var actions=Strip(send);
        Format(destinationA,19,Paper,Digits); Format(destinationB,19,Paper,Digits);
        actions.AddChild(destinationA);
        actions.AddChild(sendTredict);
        actions.AddChild(Spacer());
        actions.AddChild(destinationB);
        actions.AddChild(sendStrava);
        actions.AddChild(openStrava);
        send.AddChild(verified);
        Format(queueInfo,16,Muted);
        send.AddChild(queueInfo);
        sendTredict.Pressed+=()=>RequestDelivery(false);
        sendStrava.Pressed+=()=>RequestDelivery(true);
        openStrava.AddThemeColorOverride("font_color",new Color("#ff8050"));
        openStrava.Pressed+=()=>{ if(Strava.ActivityUrl(Chosen?.StravaId) is {} url) OS.ShellOpen(url); };
        var recent=Card(col,"SUIVI DES ENVOIS");
        Format(delivery,18,Lime,Digits);
        recent.AddChild(delivery);
        syncTable.AddThemeConstantOverride("h_separation",24);
        syncTable.AddThemeConstantOverride("v_separation",6);
        recent.AddChild(syncTable);
        _=RestoreStrava();
    }

    private async Task RestoreStrava()
    {
        stravaInfo.Text="Lecture des autorisations…";
        try
        {
            await strava.Load(stop.Token);
            if(!stop.IsCancellationRequested) stravaInfo.Text=strava.Athlete>0 ? "Compte autorisé" : "Non connecté · retour local";
        }
        catch(Exception) { if(!stop.IsCancellationRequested) stravaInfo.Text="Accès local illisible. Reconnecte Strava."; }
        finally {authBusy=false;}
    }

    private async void Authorize(bool forget)
    {
        if(connecting!=null) { connecting.Cancel(); return; }
        if(authBusy || displayed?.HasRide!=false) return;
        authBusy=true;
        using var request=CancellationTokenSource.CreateLinkedTokenSource(stop.Token);
        connecting=request;
        try
        {
            if(forget)
            {
                await strava.Forget(request.Token);
                controller.Enqueue((_,store)=>{store.SetAutoOwner(0);Interlocked.Exchange(ref autoOwner,0);});
            }
            else
            {
                stravaInfo.Text="Confirme dans ton navigateur…";
                string secret=clientSecret.Text.Trim();
                clientSecret.Clear();
                await strava.Connect(clientId.Text.Trim(),secret,url=>{
                    if(OS.ShellOpen(url)!=Error.Ok) throw new InvalidOperationException();
                },request.Token);
            }
            if(!stop.IsCancellationRequested) stravaInfo.Text=forget ? "Déconnecté sur ce PC" : "Compte autorisé";
        }
        catch(Exception ex)
        {
            if(!stop.IsCancellationRequested) stravaInfo.Text=ex switch {
                OperationCanceledException=>"Autorisation annulée ou expirée",
                InvalidDataException=>"Vérifie les identifiants et le droit d’envoi.",
                _=>"Connexion impossible. Vérifie le réseau et les identifiants."};
        }
        finally { authBusy=false;connecting=null; }
    }

    private void RequestDelivery(bool toStrava)
    {
        if(Chosen is not {} choice || displayed?.Riding!=false) return;
        long owner=strava.Athlete;
        bool confirmed=verified.ButtonPressed;
        verified.ButtonPressed=false;
        controller.Enqueue((ride,store)=>{
            if(ride.View.Riding) return;
            try
            {
                if(toStrava) store.QueueStrava(choice.Id,owner,confirmed);
                else store.Queue(choice.Id);
                Volatile.Write(ref transferError,null);
            }
            catch(InvalidDataException e) { Volatile.Write(ref transferError,e.Message); }
            Volatile.Write(ref completedRows,store.Finished());
        });
    }

    private void ListDeliveries(List<CompletedRide> records)
    {
        string? selected=shownRows?.FirstOrDefault()?.Id==records.FirstOrDefault()?.Id ? Chosen?.Id : null;
        syncChoice.Clear();
        foreach(var item in records) syncChoice.AddItem(item.Caption);
        if(records.Count>0) syncChoice.Select(Math.Max(0,records.FindIndex(x=>x.Id==selected)));
        verified.ButtonPressed=false;
        foreach(var old in syncTable.GetChildren()) {syncTable.RemoveChild(old);old.QueueFree();}
        void Cell(string value,Color color,int width)
        {
            var l=Text(value,18,color,Digits);
            l.CustomMinimumSize=new(width,0);
            l.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
            l.SizeFlagsHorizontal=SizeFlags.ExpandFill;
            syncTable.AddChild(l);
        }
        Cell("Sortie",Muted,540); Cell("Ressenti",Muted,80); Cell("Tredict",Muted,185); Cell("Strava",Muted,185);
        foreach(var item in records.Take(12))
        {
            Cell(item.Caption,Paper,540);
            Cell(item.Rpe?.ToString()??"—",Paper,80);
            Cell(item.Status,StateColor(item.Status),185);
            Cell(item.Simulated ? "Simulation" : item.StravaState,StateColor(item.StravaState),185);
        }
        static Color StateColor(string state)=>state switch {
            "Synchronisée"=>Lime,"Locale"=>Muted,"En attente" or "Envoi en cours"=>Paper,_=>Coral};
    }

    private void UpdateConnections(RideView view)
    {
        if(pageIndex!=5) return;
        var a=Chosen;
        long owner=strava.Athlete;
        bool connected=owner>0;
        bool disabled=view.Riding || a==null;
        tredictInfo.Text=training.Token==null ? "Jeton à configurer" : "Jeton enregistré sur ce PC";
        clientId.Visible=clientSecret.Visible=!connected;
        forgetStrava.Visible=connected;
        linkStrava.Visible=!connected;
        linkStrava.Text=connecting==null ? "Autoriser" : "Annuler";
        linkStrava.Disabled=connecting==null && (authBusy || view.HasRide);
        forgetStrava.Disabled=authBusy || view.HasRide;
        automatic.Disabled=!connected || authBusy || view.HasRide;
        automatic.SetPressedNoSignal(connected && Interlocked.Read(ref autoOwner)==owner);
        destinationA.Text="Tredict    /    "+(a?.Status??"—");
        bool other=connected && a?.Owner is long user && user!=owner;
        destinationB.Text="Strava    /    "+(a==null ? "—" : a.Simulated ? "Simulation" : other ? "Autre compte" : a.StravaState);
        verified.Visible=a?.StravaState=="Réponse à vérifier" && !other;
        sendTredict.Disabled=disabled || a?.Status is not ("Locale" or "Autorisation requise" or "Envoi refusé" or "Fichier refusé" or "Réponse à vérifier");
        sendStrava.Disabled=disabled || !connected || authBusy || other || a!.Simulated ||
            !(a.StravaState is "Locale" or "Autorisation requise" or "Envoi refusé" || verified.Visible && verified.ButtonPressed);
        openStrava.Visible=!other && Strava.ActivityUrl(a?.StravaId)!=null;
        queueInfo.Text=Volatile.Read(ref transferError) ?? (a==null ? "Termine une sortie pour la retrouver ici." :
            a.Status=="Réponse à vérifier" ? "Vérifie si la sortie existe déjà sur Tredict avant de la renvoyer." :
            a.Simulated ? "Simulation · aucun envoi à Strava. Tredict uniquement sur demande." :
            "Les réglages de visibilité du compte Strava s’appliquent. L’envoi inclut les mesures du fichier FIT.");
        int n=shownRows?.Count(x=>x.Status is "En attente" or "Envoi en cours" || x.StravaState is "En attente" or "Envoi en cours")??0;
        delivery.Text=(n switch {0=>"Aucun envoi en attente",1=>"Une sortie en attente",_=>$"{n} sorties en attente"})+
            "    ·    "+(Volatile.Read(ref latestSync)??"Les envois reprennent hors pédalage.");
    }
}
