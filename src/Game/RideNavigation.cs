using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Godot;
using static RideStyle;

public partial class RideScreen
{
    private readonly CircuitMap mini=new(){ClipContents=true,MouseFilter=MouseFilterEnum.Ignore};
    private readonly CircuitMap overview=new(){ClipContents=true,Preview=true,CustomMinimumSize=new(0,200)};
    private readonly RouteProfile preview=new(){Preview=true,CustomMinimumSize=new(0,68)};
    private readonly OptionButton routeMenu=new(){Name="Routes",FitToLongestItem=false};
    private readonly Label forecast=new();
    private readonly Button turn=new(){Text="Demi-tour   U",Name="DemiTour"};
    private readonly Button[] exits=new Button[6];
    private readonly Label routeName=new(),routeInfo=new(),roadTitle=new(),roadInfo=new(),length=new(),gain=new();
    private readonly Label forkHint=new(){HorizontalAlignment=HorizontalAlignment.Center};
    private readonly PanelContainer fork=new();
    private Way? proposed;

    private void BuildRouteMenu(Container guide)
    {
        var card=Card(guide,"PARCOURS");
        int i=0;
        foreach(var route in RoadBook.Routes)
        {
            routeMenu.AddItem($"{++i:00}    {route.Name}    ·    {route.Length/1000:F1} km");
        }
        routeMenu.ItemSelected+=index=>commands.Enqueue((ride,_)=>ride.SelectRoute((int)index));
        card.AddChild(routeMenu);
        Format(routeInfo,16,Muted);
        routeInfo.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        card.AddChild(routeInfo);
        card.AddChild(overview);
        var row=Strip(card);
        Stat(row,"Distance",length,"km");
        Stat(row,"Dénivelé",gain,"m");
        card.AddChild(preview);
        Format(routeName,15,Muted);
        routeName.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        card.AddChild(routeName);

        turn.Pressed+=Reverse;
    }

    private void BuildGuidance(Control stage,VBoxContainer top)
    {
        Format(roadInfo,17,Paper,Digits);
        roadTitle.Name="RoadTitle";
        Format(roadTitle,42,Paper,Display);
        top.AddChild(roadInfo);
        top.AddChild(roadTitle);
        stage.AddChild(mini);
        mini.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
        mini.OffsetLeft=-250;mini.OffsetRight=-20;mini.OffsetTop=71;mini.OffsetBottom=225;
        stage.AddChild(fork);
        fork.AddThemeStyleboxOverride("panel",Box(new("#101726ee"),9,9,true));
        fork.SetAnchorsAndOffsetsPreset(LayoutPreset.CenterBottom);
        fork.OffsetLeft=-457;fork.OffsetRight=457;fork.OffsetTop=-91;fork.OffsetBottom=-6;
        var col=new VBoxContainer();
        col.AddThemeConstantOverride("separation",6);
        fork.AddChild(col);
        Format(forkHint,18,Paper,Digits);
        col.AddChild(forkHint);
        var row=Strip(col);
        row.Alignment=BoxContainer.AlignmentMode.Center;
        for(int i=0;i<exits.Length;i++)
        {
            int id=i;
            var button=exits[i]=new Button { Name="Exit"+i,CustomMinimumSize=new(131,38),ToggleMode=true,FocusMode=FocusModeEnum.None };
            button.AddThemeStyleboxOverride("pressed",Box(Lime,12));
            button.AddThemeColorOverride("font_pressed_color",Ink);
            button.AddThemeColorOverride("font_hover_pressed_color",Ink);
            button.AddThemeStyleboxOverride("hover_pressed",Box(Lime,12));
            button.Pressed+=()=>Pick(id);
            row.AddChild(button);
        }
        fork.Hide();
    }

    private void Reverse()
    {
        if(displayed is {HasRide:true,Circuit.Path:not null})
            commands.Enqueue((ride,_)=>ride.TurnAround());
    }
    private void Pick(int option)
    {
        if(fork.Visible && proposed is {} way && exits[option].Visible)
            commands.Enqueue((ride,_)=>ride.ChooseExit(way,option));
    }
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if(pageIndex!=0 || e is not InputEventKey {Pressed:true,Echo:false} k ||
            k.CtrlPressed || k.AltPressed || k.MetaPressed || GetViewport().GuiGetFocusOwner() is LineEdit) return;
        int choice=(int)k.Keycode-(int)Key.Key1;
        if(k.Keycode==Key.F11 || (immersive && k.Keycode==Key.Escape)) SetImmersion(!immersive);
        else if(k.Keycode==Key.U) Reverse();
        else if(fork.Visible && choice>=0 && choice<exits.Length) Pick(choice);
        else return;
        GetViewport().SetInputAsHandled();
    }

    private void ShowRoute(RideView view)
    {
        var pos=view.Circuit;
        slope.Text=pos.Slope().ToString("+0.0;−0.0;0");
        elevation.Observe(pos);
        navigation[3].Disabled=pos.Path==null;
        forecast.Text="";
        turn.Visible=pageIndex==0 && view.HasRide && pos.Path!=null;
        routeMenu.Disabled=view.HasRide;
        mini.Visible=pos.Path!=null;
        if(pos.Path is not {} p)
        {
            roadTitle.Text="L’ANNEAU";
            roadInfo.Text="SORTIE REPRISE   /   0.3";
            lap.Text=$"TOUR  {1+(long)(pos.Metres/CircuitPosition.Length):00}";
            fork.Hide();
            overview.Hide(); preview.Hide();routeMenu.Hide();
            routeInfo.Text="Reprise sur l’anneau d’origine";
            length.Text="0,69";gain.Text="8";
            return;
        }
        overview.Show(); preview.Show();routeMenu.Show();
        var route=RoadBook.Routes[p.Route];
        var road=p.Way().Road;
        routeMenu.Select(p.Route);
        UpdateCatalogue(view,p);
        var future=p.Travel(250).Grade();
        forecast.Text="À 250 m   "+future.ToString("+0.0;−0.0;0")+" %";
        forecast.AddThemeColorOverride("font_color",CircuitMap.Tint(future));
        overview.Observe(p);
        mini.Observe(p);
        preview.Observe(pos);
        routeInfo.Text=route.Detail;
        length.Text=$"{route.Length/1000:F2}";
        gain.Text=$"{route.Gain:F0}";
        routeName.Text=RoadBook.Roads[route.Links[0]].IsClimb
            ? "Montée seule · descente automatique au sommet.\nTracé et altitude © IGN BD TOPO® 2026"
            : p.Route>=10 ? "Boucle continue · départ direct sur la route choisie."
            : "Boucle · 130 m d’approche avant le départ.\nLes carrefours permettent de quitter le tracé.";
        roadTitle.Text=road.Name.ToUpperInvariant();
        bool mountain=road.IsClimb && p.Offset>=road.Base;
        roadInfo.Text=mountain ? $"{(p.Sign>0 ? "ASCENSION" : "DESCENTE")}    /    ALT. {road.Datum+p.Height():F0} M"
            : road.IsClimb ? "LIAISON    /    PIED DU COL" : $"PARCOURS    /    {route.Name.ToUpperInvariant()}";
        if(p.Goal is int goal) roadInfo.Text+="    /    ENSUITE   "+RoadBook.Roads[goal].Name.ToUpperInvariant();
        double left=mountain && p.Sign<0 ? p.Offset-road.Base : road.IsClimb && p.Sign>0 && !mountain ? road.Base-p.Offset : p.Remaining();
        string end=mountain ? p.Sign>0 ? "SOMMET" : "PIED" : road.IsClimb && p.Sign>0 ? "MONTÉE" : "JONCTION";
        lap.Text=$"{end}   {(left>=1000 ? $"{left/1000:F2} km" : $"{left:F0} m")}";
        fork.Visible=view.HasRide && !p.Summit() && p.Remaining()<=250;
        if(!fork.Visible) return;
        proposed=p.Way();
        forkHint.Text=$"DANS {p.Remaining():F0} M     /     {(p.Choice<0 ? "PAR DÉFAUT" : "DIRECTION")}    ·    {p.Next().Road.Name.ToUpperInvariant()}";
        for(int j=0;j<exits.Length;j++)
        {
            var button=exits[j];
            button.Visible=j<p.Options();
            if(!button.Visible) continue;
            var exit=p.Exit(j);
            button.Text=$"{j+1}   {exit.Road.Name}";
            button.SetPressedNoSignal(exit==p.Next());
        }
    }
}
