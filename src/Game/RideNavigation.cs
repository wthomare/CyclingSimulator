using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Godot;
using static RideStyle;

public partial class RideScreen
{
    private readonly CircuitMap mini=new(){Name="MiniMap",ClipContents=true,MouseFilter=MouseFilterEnum.Ignore};
    private readonly CircuitMap overview=new(){ClipContents=true,Preview=true,CustomMinimumSize=new(0,200)};
    private readonly RouteProfile preview=new(){Preview=true,CustomMinimumSize=new(0,68)};
    private readonly OptionButton routeMenu=new(){Name="Routes",FitToLongestItem=false};
    private readonly Label forecast=new();
    private readonly Button turn=new(){Text="Demi-tour   U",Name="DemiTour"};
    private readonly Button[] exits=new Button[7];
    private readonly Label routeName=new(),routeInfo=new(),roadTitle=new(),roadInfo=new(),length=new(),gain=new();
    private readonly Label forkHint=new(){HorizontalAlignment=HorizontalAlignment.Center};
    private readonly PanelContainer fork=new(){Name="JunctionChoices"};
    private Way? proposed;
    private readonly PanelContainer climbCard=new(){Name="ClimbCard",Visible=false,MouseFilter=MouseFilterEnum.Ignore};
    private readonly Label summitLeft=new(),effort=new(),ramp=new();
    private readonly RouteProfile summitChart=new(){Climb=true,CustomMinimumSize=new(255,60),MouseFilter=MouseFilterEnum.Ignore};

    private void BuildRouteMenu(Container guide)
    {
        var card=Card(guide,"PARCOURS");
        int i=0;
        foreach(var route in RoadBook.Routes)
        {
            routeMenu.AddItem($"{++i:00}    {route.Name}{(route.Links[0] is 11 or 26 ? " · Cristal" : "")}    ·    {route.Length/1000:F1} km");
        }
        routeMenu.ItemSelected+=index=>controller.Enqueue((ride,_)=>ride.SelectRoute((int)index));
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
        Place(stage,climbCard,LayoutPreset.TopLeft,24,107,286,166);
        climbCard.AddThemeStyleboxOverride("panel",Box(new("#071426e6"),13,9,true));
        var details=new VBoxContainer{MouseFilter=MouseFilterEnum.Ignore};
        climbCard.AddChild(details);
        Format(summitLeft,22,Lime,Digits);
        Format(effort,17,Paper,Digits);
        Format(ramp,16,Muted,Digits);
        details.AddChild(summitLeft);
        details.AddChild(summitChart);
        details.AddChild(effort);
        details.AddChild(ramp);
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
            var button=exits[i]=new Button { Name="Exit"+i,CustomMinimumSize=new(116,38),ToggleMode=true,FocusMode=FocusModeEnum.None };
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
            controller.Enqueue((ride,_)=>ride.TurnAround());
    }
    private void Pick(int option)
    {
        if(fork.Visible && proposed is {} way && exits[option].Visible)
            controller.Enqueue((ride,_)=>ride.ChooseExit(way,option));
    }
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if(pageIndex!=0 || e is not InputEventKey {Pressed:true,Echo:false} k ||
            k.CtrlPressed || k.AltPressed || k.MetaPressed || GetViewport().GuiGetFocusOwner() is LineEdit) return;
        int choice=(int)k.Keycode-(int)Key.Key1;
        if(k.Keycode==Key.F11 || (immersive && k.Keycode==Key.Escape)) SetImmersion(!immersive);
        else if(k.Keycode==Key.F3) diagnostics.Visible=!diagnostics.Visible;
        else if(k.Keycode==Key.F4) circuit.CycleAnatomy();
        else if(k.Keycode==Key.U) Reverse();
        else if(k.Keycode==Key.B) circuit.Drink();
        else if(k.Keycode==Key.V) circuit.EditFace();
        else if(fork.Visible && choice>=0 && choice<exits.Length) Pick(choice);
        else return;
        GetViewport().SetInputAsHandled();
    }

    private void ShowRoute(RideView view)
    {
        chrono.Observe(view.Timing,immersive);
        var pos=view.Circuit;
        ShowPhysics(view);
        slope.Text=pos.Slope().ToString("+0.0;−0.0;0");
        elevation.Observe(pos);
        navigation[3].Disabled=pos.Path==null;
        forecast.Text="";
        climbCard.Visible=false;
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
        if(mountain && p.Sign>0)
        {
            climbCard.Visible=true;
            summitChart.Observe(pos);
            double rise=road.Gain-road.AscentTo(p.Offset);
            summitLeft.Text=$"{p.Remaining()/1000:F2} km   /   +{rise:F0} m";
            double avg=pos.ClimbSamples==0 ? 0 : pos.ClimbWatts/pos.ClimbSamples;
            var kg=Volatile.Read(ref savedProfile)?.MassKg;
            effort.Text=pos.ClimbSamples==0 ? "Moyenne en montée   —" : $"Moy.   {avg:F0} W    ·    "+(kg is >0 ? $"{avg/kg:F2} W/kg" : "masse à saisir");
            double span=Math.Min(500,p.Remaining());
            double slopeAhead=100*(road.At(p.Offset+span).Centre.Y-p.Height())/Math.Max(.1,span);
            ramp.Text=$"Sur {span:F0} m    {slopeAhead:+0.0;-0.0;0} %";
            ramp.AddThemeColorOverride("font_color",CircuitMap.Tint(slopeAhead));
        }
        roadInfo.Text=mountain ? $"{(p.Sign>0 ? "ASCENSION" : "DESCENTE")}    /    ALT. {road.Datum+p.Height():F0} M"
            : road.IsClimb ? "LIAISON    /    PIED DU COL" : $"PARCOURS    /    {route.Name.ToUpperInvariant()}";
        double travelled=road.Length-p.Remaining();
        if(p.Link==UrbanRoads.Skyline)
        {
            string district=travelled<UrbanRoads.Summit ? "ASCENSION" :
                p.Remaining()<UrbanRoads.Summit ? "DESCENTE" : "JARDINS SUSPENDUS";
            roadInfo.Text=$"{district}    /    +{p.Height()-road[0].Centre.Y:F0} M";
        }
        if(p.Goal is int goal) roadInfo.Text+="    /    ENSUITE   "+RoadBook.Roads[goal].Name.ToUpperInvariant();
        double left=mountain && p.Sign<0 ? p.Offset-road.Base : road.IsClimb && p.Sign>0 && !mountain ? road.Base-p.Offset : p.Remaining();
        string end=mountain ? p.Sign>0 ? "SOMMET" : "PIED" : road.IsClimb && p.Sign>0 ? "MONTÉE" : "JONCTION";
        if(p.Link==UrbanRoads.Skyline && travelled<UrbanRoads.Summit)
        {
            end="SOMMET";
            left=UrbanRoads.Summit-travelled;
        }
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
