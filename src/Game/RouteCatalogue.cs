using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Godot;
using static RideStyle;

public partial class RideScreen
{
    private readonly HBoxContainer catalogue=new() {SizeFlagsVertical=SizeFlags.ExpandFill};
    private readonly Button[] picks=new Button[RoadBook.Routes.Count];
    private readonly Label detailName=new(),detailStart=new(),detailLength=new(),detailGain=new(),detailGrade=new(),detailLabel=new();
    private readonly CircuitMap poster=new(){Preview=true,ClipContents=true,SizeFlagsVertical=SizeFlags.ExpandFill};
    private readonly RouteProfile silhouette=new(){Preview=true,CustomMinimumSize=new(0,82)};
    private (int,bool)? lastRoute;
    private readonly Button[] goals=new Button[4];
    private readonly Button undoGoal=new(){Name="UndoGoal",Text="Retirer le dernier"};
    private readonly Label estimate=new(){Name="Estimate"};
    private readonly HBoxContainer predictionBar=new();
    private readonly OptionButton paceChoice=new(){Name="ForecastWatts",FitToLongestItem=false,CustomMinimumSize=new(170,0),
        TooltipText="Effort constant simulé pour estimer le temps. Aucune commande au home trainer."};
    private (Navigation,int,double,double,double,BikeKit)? lastEstimate;
    private Task<Expedition>? routeForecast;
    private HBoxContainer stats=null!;
    private readonly Label guidance=new();
    private readonly Button cancelGoal=new() {Text="Annuler",Name="CancelGoal"};
    private readonly Button cockpitLink=new() {Text="Retour au cockpit",Name="ReturnRide"};
    private readonly ScrollContainer optionsList=new() {CustomMinimumSize=new(718,0),
        HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled,FollowFocus=true};
    private readonly VBoxContainer rideMapInfo=new() {CustomMinimumSize=new(442,0)};
    private readonly Label currentRoad=new(),directionDetail=new();

    private readonly Button worldMap=new(){Name="WorldMap",Text="Carte du monde",ToggleMode=true};

    private void BuildCatalogue()
    {
        catalogue.AddThemeConstantOverride("separation",18);
        var list=ScrollPage(optionsList);
        list.AddThemeConstantOverride("separation",4);
        catalogue.AddChild(optionsList);
        var group=new ButtonGroup();
        foreach(int i in new[]{20,21,22,23,15,16,17,18,19,10,11,12,13,14,6,7,8,9,0,1,2,3,4,5})
        {
            var route=RoadBook.Routes[i];
            if(i==20) list.AddChild(Text("NÉOPOLIS    /    CIRCUITS URBAINS",16,Lime,Digits));
            if(i==15) list.AddChild(Text("HORIZONS    /    NOUVEAUX CIRCUITS",16,Lime,Digits));
            if(i is 0 or 6 or 10)
                list.AddChild(Text(i switch {0=>"BOUCLES    /    RÉSEAU CENTRAL",6=>"ASCENSIONS    /    PROFILS IGN",_=>"VALLÉES    /    LONGUE DISTANCE"},16,Muted,Digits));
            int id=i;
            var button=picks[i]=new Button {Name="Route"+id,ToggleMode=true,ButtonGroup=group,SizeFlagsVertical=SizeFlags.ExpandFill,CustomMinimumSize=new(0,34)};
            button.Pressed+=()=>controller.Enqueue((ride,_)=>ride.SelectRoute(id));
            button.AddThemeStyleboxOverride("normal",Box(RideStyle.Panel,0,6));
            button.AddThemeStyleboxOverride("hover",Box(new("#273143"),0,6));
            foreach(string state in new[]{"pressed","hover_pressed"})
            {
                var style=Box(new("#29342d"),0,6,true);
                style.BorderColor=Lime;
                button.AddThemeStyleboxOverride(state,style);
            }
            list.AddChild(button);
            var row=new HBoxContainer {MouseFilter=Control.MouseFilterEnum.Ignore};
            button.AddChild(row);
            row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
            row.OffsetLeft=18;
            row.OffsetRight=-16;
            row.AddChild(Text($"{i+1:00}",17,Muted,Digits));
            var name=Text(route.Name,23,Paper,Digits);
            name.SizeFlagsHorizontal=SizeFlags.ExpandFill;
            row.AddChild(name);
            var chart=new RouteProfile {Preview=true,Compact=true,CustomMinimumSize=new(171,30),
                SizeFlagsVertical=SizeFlags.ShrinkCenter,MouseFilter=Control.MouseFilterEnum.Ignore};
            row.AddChild(chart);
            chart.Observe(new(Path:Navigation.Start(id)));
            var distanceLabel=Text($"{route.Length/1000:F2} km",20,Paper,Digits);
            distanceLabel.HorizontalAlignment=HorizontalAlignment.Right;
            distanceLabel.CustomMinimumSize=new(96,0);
            row.AddChild(distanceLabel);
            var gainLabel=Text($"+ {route.Gain:F0} m",20,Lime,Digits);
            gainLabel.HorizontalAlignment=HorizontalAlignment.Right;
            gainLabel.CustomMinimumSize=new(90,0);
            row.AddChild(gainLabel);
        }
        catalogue.AddChild(rideMapInfo);
        var info=Card(rideMapInfo,"EN SELLE");
        info.AddChild(Text("Tracés dorés    /    Horizons",20,new("#ffe08c"),Digits));
        Format(currentRoad,34,Paper,Display);
        info.AddChild(currentRoad);
        Format(directionDetail,18,Muted);
        directionDetail.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        info.AddChild(directionDetail);
        info.AddChild(Text("Les Salines     /     29 km de plat",20,new("#6fdff4"),Digits));
        info.AddChild(Text("Les Vallons     /     8 ondulations",20,new("#81e2ad"),Digits));
        info.AddChild(Text("Cinq Cols     /     5 montées courtes",20,new("#ffae65"),Digits));
        info.AddChild(Text("Les Balcons     /     parcours mixte",20,new("#c29dfb"),Digits));
        cockpitLink.Pressed+=()=>Navigate(0);
        Accent(cockpitLink);
        rideMapInfo.AddChild(cockpitLink);
        var detail=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};
        catalogue.AddChild(detail);
        var card=Card(detail,"");
        card.GetParent<PanelContainer>().SizeFlagsVertical=SizeFlags.ExpandFill;
        Format(detailName,42,Paper,Display);
        Format(detailStart,18,Muted);
        Format(detailLabel,16,Muted);
        var title=Strip(card);
        title.AddChild(detailName);
        title.AddChild(Spacer());
        title.AddChild(detailStart);
        title.AddChild(worldMap);
        worldMap.Toggled+=on=>{
            worldMap.Text=on ? "Voir le parcours" : "Carte du monde";
            lastRoute=null;
        };
        card.AddChild(poster);
        stats=Strip(card);
        Stat(stats,"Distance",detailLength,"km",32);
        Stat(stats,"Dénivelé positif",detailGain,"m",32);
        Stat(stats,"Pente maximale",detailGrade,"%",32);
        card.AddChild(silhouette);
        card.AddChild(detailLabel);
        Separator(card);
        Format(guidance,18,Lime,Digits);
        var planRow=Strip(card);
        planRow.AddChild(guidance);
        planRow.AddChild(Spacer());
        planRow.AddChild(undoGoal);
        undoGoal.Pressed+=()=>controller.Enqueue((ride,_)=>ride.GuideTo(null,undo:true));
        Format(estimate,17,Paper,Digits);
        card.AddChild(predictionBar);
        predictionBar.AddChild(estimate);
        predictionBar.AddChild(Spacer());
        predictionBar.AddChild(paceChoice);
        paceChoice.AddItem("Auto",0);
        for(int w=50;w<=450;w+=10) paceChoice.AddItem($"{w} W",w);
        var rowGoals=Strip(card);
        for(int j=0;j<4;j++)
        {
            int id=8+j;
            var goal=goals[j]=new Button { Name="Goal"+id,Text=RoadBook.Roads[id].Name,ToggleMode=true,
                SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new(0,39) };
            goal.AddThemeStyleboxOverride("pressed",Box(Lime,12));
            goal.AddThemeColorOverride("font_pressed_color",Ink);
            goal.Pressed+=()=>controller.Enqueue((ride,_)=>ride.GuideTo(id,append:true));
            rowGoals.AddChild(goal);
        }
        rowGoals.AddChild(cancelGoal);
        cancelGoal.Pressed+=()=>controller.Enqueue((ride,_)=>ride.GuideTo(null));
    }

    private void UpdateCatalogue(RideView view,Navigation path)
    {
        for(int j=0;j<goals.Length;j++)
        {
            bool chosen=j+8==path.Goal || path.Stops.Contains((char)('0'+j));
            goals[j].Disabled=j+8==path.Link || chosen;
            goals[j].SetPressedNoSignal(chosen);
        }
        cancelGoal.Disabled=path.Goal==null;
        undoGoal.Visible=predictionBar.Visible=path.Goal!=null;
        if(path.Goal is int goal)
        {
            var names=path.Stops.Select(c=>RoadBook.Roads[8+c-'0'].Name).Prepend(RoadBook.Roads[goal].Name);
            guidance.Text=string.Join("   ›   ",names);
            var athlete=Volatile.Read(ref savedProfile);
            int automatic=athlete is null ? 160 : (int)Math.Clamp(Math.Round(athlete.FtpWatts*.7),1,3000);
            string autoLabel=$"Auto · {automatic} W";
            if(paceChoice.GetItemText(0)!=autoLabel) paceChoice.SetItemText(0,autoLabel);
            int watts=paceChoice.Selected<=0 ? automatic : paceChoice.GetSelectedId();
            double kg=athlete?.MassKg ?? 75;
            double height=athlete?.HeightCm ?? 175;
            double speed=view.Circuit.Speed;
            var kit=view.HasRide ? view.Circuit.Kit : (BikeKit)bikeKit.Selected;
            if(routeForecast is {IsCompleted:true} done)
            {
                routeForecast=null;
                if(done.IsCompletedSuccessfully)
                {
                    var e=done.Result;
                    string time=e.Duration==TimeSpan.MaxValue ? "Durée indisponible" :
                        $"≈ {(int)e.Duration.TotalHours} h {e.Duration.Minutes:00}";
                    estimate.Text=$"Dernier sommet    {e.Metres/1000:F1} km    ·    +{e.Ascent:F0} m    ·    {time}";
                }
                else { _=done.Exception; estimate.Text="Estimation indisponible"; }
            }
            if(pageIndex==3 && lastEstimate!=(path,watts,kg,height,speed,kit) && routeForecast is null)
            {
                if(lastEstimate is not {} old || old.Item1.Goal!=path.Goal || old.Item1.Stops!=path.Stops ||
                    old.Item1.Route!=path.Route || old.Item2!=watts)
                    estimate.Text="Calcul du parcours…";
                lastEstimate=(path,watts,kg,height,speed,kit);
                var token=stop.Token;
                routeForecast=Task.Run(()=>Expedition.Estimate(path,watts,kg,height,speed,token,kit),token);
            }
        }
        else guidance.Text="ENCHAÎNER    /    Ajouter les cols dans l’ordre souhaité";
        worldMap.Visible=!view.HasRide && path.Goal==null;
        poster.ObserveWorld(path,view.HasRide || worldMap.ButtonPressed);
        currentRoad.Text=path.Way().Road.Name.ToUpperInvariant();
        directionDetail.Text=path.Goal is {} destination
            ? $"Direction {RoadBook.Roads[destination].Name}. Les bifurcations sont automatiques. Un demi-tour ou un autre choix annule le guidage."
            : "Choisis le prochain col sous la carte. Tu gardes la main à chaque bifurcation.";
        if(lastRoute==(path.Route,view.HasRide)) return;
        optionsList.Visible=!view.HasRide;
        rideMapInfo.Visible=view.HasRide;
        lastRoute=(path.Route,view.HasRide);
        for(int i=0;i<picks.Length;i++)
        {
            picks[i].Disabled=view.HasRide;
            picks[i].SetPressedNoSignal(i==path.Route);
        }
        var route=RoadBook.Routes[path.Route];
        var road=RoadBook.Roads[route.Links[0]];
        bool overview=view.HasRide || worldMap.ButtonPressed;
        detailName.Text=overview ? "CARTE DU MONDE" : route.Name.ToUpperInvariant();
        detailStart.Text=view.HasRide ? "Position en direct   /   "+route.Name : overview ? route.Name : route.Detail;
        stats.Visible=!overview;
        silhouette.Visible=detailLabel.Visible=!overview;
        detailLength.Text=$"{route.Length/1000:F2}";
        detailGain.Text=$"{route.Gain:F0}";
        detailGrade.Text=$"{route.Links.Max(i=>RoadBook.Roads[i].PeakGrade):F1}";
        detailLabel.Text=road.IsClimb ? $"Départ {road.Datum:F0} m    /    Sommet {road.Datum+road.At(road.Length).Centre.Y:F0} m    /    Descente automatique    ·    © IGN 2026"
            : route.Links[0]==UrbanRoads.Skyline ? "Montée chronométrée de 1,75 km   /   Jardins à +150 m   /   Retour sur la place"
            : path.Route>=10 ? "Boucle continue    /    Départ direct    /    Sorties à chaque jonction"
            : "Boucle continue    /    130 m d’approche    /    Choix à chaque carrefour";
        silhouette.Observe(new(Path:Navigation.Start(path.Route)));
    }
}
