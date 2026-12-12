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
    private HBoxContainer stats=null!;
    private readonly Label guidance=new();
    private readonly Button cancelGoal=new() {Text="Annuler",Name="CancelGoal"};
    private readonly Button cockpitLink=new() {Text="Retour au cockpit",Name="ReturnRide"};
    private readonly VBoxContainer optionsList=new() {CustomMinimumSize=new(700,0)};
    private readonly VBoxContainer rideMapInfo=new() {CustomMinimumSize=new(442,0)};
    private readonly Label currentRoad=new(),directionDetail=new();

    private void BuildCatalogue()
    {
        catalogue.AddThemeConstantOverride("separation",18);
        var list=optionsList;
        list.AddThemeConstantOverride("separation",4);
        catalogue.AddChild(list);
        var group=new ButtonGroup();
        foreach(int i in new[]{10,11,12,13,14,6,7,8,9,0,1,2,3,4,5})
        {
            var route=RoadBook.Routes[i];
            if(i is 0 or 6 or 10)
                list.AddChild(Text(i switch {0=>"BOUCLES    /    RÉSEAU CENTRAL",6=>"ASCENSIONS    /    PROFILS IGN",_=>"VALLÉES    /    LONGUE DISTANCE"},16,Muted,Digits));
            int id=i;
            var button=picks[i]=new Button {Name="Route"+id,ToggleMode=true,ButtonGroup=group,SizeFlagsVertical=SizeFlags.ExpandFill,CustomMinimumSize=new(0,34)};
            button.Pressed+=()=>commands.Enqueue((ride,_)=>ride.SelectRoute(id));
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
        card.AddChild(poster);
        stats=Strip(card);
        Stat(stats,"Distance",detailLength,"km",32);
        Stat(stats,"Dénivelé positif",detailGain,"m",32);
        Stat(stats,"Pente maximale",detailGrade,"%",32);
        card.AddChild(silhouette);
        card.AddChild(detailLabel);
        Separator(card);
        Format(guidance,18,Lime,Digits);
        card.AddChild(guidance);
        var rowGoals=Strip(card);
        for(int j=0;j<4;j++)
        {
            int id=8+j;
            var goal=goals[j]=new Button { Name="Goal"+id,Text=RoadBook.Roads[id].Name,ToggleMode=true,
                SizeFlagsHorizontal=SizeFlags.ExpandFill,CustomMinimumSize=new(0,39) };
            goal.AddThemeStyleboxOverride("pressed",Box(Lime,12));
            goal.AddThemeColorOverride("font_pressed_color",Ink);
            goal.Pressed+=()=>commands.Enqueue((ride,_)=>ride.GuideTo(id));
            rowGoals.AddChild(goal);
        }
        rowGoals.AddChild(cancelGoal);
        cancelGoal.Pressed+=()=>commands.Enqueue((ride,_)=>ride.GuideTo(null));
    }

    private void UpdateCatalogue(RideView view,Navigation path)
    {
        for(int j=0;j<goals.Length;j++)
        {
            goals[j].Disabled=j+8==path.Link;
            goals[j].SetPressedNoSignal(j+8==path.Goal);
        }
        cancelGoal.Disabled=path.Goal==null;
        guidance.Text=path.Goal is int goal ? $"CAP SUR   /   {RoadBook.Roads[goal].Name.ToUpperInvariant()}     ·     {path.DistanceToSummit()/1000:F1} km jusqu’au sommet"
            : "ENCHAÎNER    /    Choisir le prochain col";
        poster.ObserveWorld(path,view.HasRide);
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
        detailName.Text=view.HasRide ? "CARTE DU MONDE" : route.Name.ToUpperInvariant();
        detailStart.Text=view.HasRide ? "Position en direct   /   "+route.Name : route.Detail;
        stats.Visible=!view.HasRide;
        silhouette.Visible=detailLabel.Visible=!view.HasRide;
        detailLength.Text=$"{route.Length/1000:F2}";
        detailGain.Text=$"{route.Gain:F0}";
        detailGrade.Text=$"{route.Links.Max(i=>RoadBook.Roads[i].PeakGrade):F1}";
        detailLabel.Text=road.IsClimb ? $"Départ {road.Datum:F0} m    /    Sommet {road.Datum+road.At(road.Length).Centre.Y:F0} m    /    Descente automatique    ·    © IGN 2026"
            : path.Route>=10 ? "Boucle continue    /    Départ direct    /    Sorties à chaque jonction"
            : "Boucle continue    /    130 m d’approche    /    Choix à chaque carrefour";
        silhouette.Observe(new(Path:Navigation.Start(path.Route)));
    }
}
