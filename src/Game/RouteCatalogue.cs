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

    private void BuildCatalogue()
    {
        catalogue.AddThemeConstantOverride("separation",18);
        var list=new VBoxContainer {CustomMinimumSize=new(730,0)};
        list.AddThemeConstantOverride("separation",6);
        catalogue.AddChild(list);
        var group=new ButtonGroup();
        for(int i=0;i<picks.Length;i++)
        {
            var route=RoadBook.Routes[i];
            if(i is 0 or 6)
                list.AddChild(Text(i==0 ? "BOUCLES    /    RÉSEAU CENTRAL" : "ASCENSIONS    /    PROFILS IGN",18,Muted,Digits));
            int id=i;
            var button=picks[i]=new Button {Name="Route"+id,ToggleMode=true,ButtonGroup=group,SizeFlagsVertical=SizeFlags.ExpandFill,CustomMinimumSize=new(0,45)};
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
            var chart=new RouteProfile {Preview=true,Compact=true,CustomMinimumSize=new(171,35),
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
        var stats=Strip(card);
        Stat(stats,"Distance",detailLength,"km",32);
        Stat(stats,"Dénivelé positif",detailGain,"m",32);
        Stat(stats,"Pente maximale",detailGrade,"%",32);
        card.AddChild(silhouette);
        card.AddChild(detailLabel);
    }

    private void UpdateCatalogue(RideView view,Navigation path)
    {
        if(lastRoute==(path.Route,view.HasRide)) return;
        lastRoute=(path.Route,view.HasRide);
        for(int i=0;i<picks.Length;i++)
        {
            picks[i].Disabled=view.HasRide;
            picks[i].SetPressedNoSignal(i==path.Route);
        }
        var route=RoadBook.Routes[path.Route];
        var road=RoadBook.Roads[route.Links[0]];
        detailName.Text=route.Name.ToUpperInvariant();
        detailStart.Text=route.Detail;
        detailLength.Text=$"{route.Length/1000:F2}";
        detailGain.Text=$"{route.Gain:F0}";
        detailGrade.Text=$"{route.Links.Max(i=>RoadBook.Roads[i].PeakGrade):F1}";
        detailLabel.Text=road.IsClimb ? $"Départ {road.Datum:F0} m    /    Sommet {road.Datum+road.At(road.Length).Centre.Y:F0} m    /    Descente automatique    ·    © IGN 2026"
            : "Boucle continue    /    130 m d’approche    /    Choix à chaque carrefour";
        poster.Observe(Navigation.Start(path.Route));
        silhouette.Observe(new(Path:Navigation.Start(path.Route)));
    }
}
