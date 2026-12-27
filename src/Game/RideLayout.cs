using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Godot;
using static RideStyle;

public partial class RideScreen
{
    private readonly VBoxContainer cockpit=new();
    private readonly ScrollContainer preparation=new(), journal=new();
    private readonly Label heading=new(), power=new(), cadence=new(), pulse=new(), speed=new(), distance=new(), climb=new(), lap=new(), slope=new(), trainerSpeed=new();
    private readonly Label intervalLine=new(), nextLine=new(), linkState=new();
    private readonly RouteProfile elevation=new();
    private readonly IntervalChart workoutChart=new();
    private readonly Button[] navigation=new Button[7];
    private readonly Button camera=new(){Name="RideCamera",Text="Vue guidon",ToggleMode=true};
    private readonly Button setupLink=new(){Text="Choisir les capteurs"};
    private readonly HBoxContainer buttons=new(), sendRow=new();
    private readonly VBoxContainer intervalBox=new();
    private readonly PanelContainer workoutCard=new();
    private readonly GridContainer recentTable=new() { Columns=8 };
    private readonly Label shortPower=new();
    private int pageIndex;

    private void Navigate(int index)
    {
        if(index!=0 && immersive) SetImmersion(false);
        if(index!=4) analysis?.Cancel();
        pageIndex=index;
        training.Today.Visible=index==0 && displayed is {HasRide:false,Plan:null};
        if(index==2) LoadReview();
        cockpit.Visible=index==0;
        preparation.Visible=index==1;
        journal.Visible=index==2;
        catalogue.Visible=index==3;
        performance.Visible=index==4;
        connections.Visible=index==5;
        graphics.Visible=index==6;
        if(index==6) ShowGraphics();
        if(index==4) RefreshPerformance();
        for(int i=0;i<navigation.Length;i++)
        {
            var btn=navigation[i];
            btn.SetPressedNoSignal(i==index);
            btn.AddThemeColorOverride("font_pressed_color",Lime);
        }
        heading.Text=index switch {1=>"Préparation",2=>"Historique",3=>"Parcours",4=>"Performance",5=>"Synchronisation",6=>"Affichage",_=>displayed?.Plan?.Name ?? "Sortie libre"};
    }
    private static VBoxContainer ScrollPage(ScrollContainer scroll)
    {
        scroll.SizeFlagsVertical=SizeFlags.ExpandFill;
        scroll.HorizontalScrollMode=ScrollContainer.ScrollMode.Disabled;
        var body=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};
        body.AddThemeConstantOverride("separation",14);
        scroll.AddChild(body);
        return body;
    }
    private static HBoxContainer Strip(Container parent)
    {
        var row=new HBoxContainer();
        parent.AddChild(row);
        return row;
    }
    private static void Stat(Container row,string caption,Label number,string unit,int size=35)
    {
        var cell=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};
        cell.AddThemeConstantOverride("separation",0);
        row.AddChild(cell);
        cell.AddChild(Text(caption,15,Muted));
        var values=Strip(cell);
        values.AddThemeConstantOverride("separation",5);
        Format(number,size,Paper,Digits);
        values.AddChild(number);
        values.AddChild(Text(unit,15,Muted));
    }
    private static Control Separator(Container box)
    {
        var line=new ColorRect { Color=Edge,CustomMinimumSize=new(0,1),MouseFilter=Control.MouseFilterEnum.Ignore };
        box.AddChild(line);
        return line;
    }
    private void BuildDashboard()
    {
        Theme=RideStyle.Create();
        var page=new VBoxContainer();
        page.AddThemeConstantOverride("separation",12);
        AddChild(page);
        var nav=Strip(page);
        nav.CustomMinimumSize=new(0,56);
        nav.AddChild(new TextureRect {Texture=GD.Load<Texture2D>("res://cycling.svg"),
            CustomMinimumSize=new(37,37),ExpandMode=TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode=TextureRect.StretchModeEnum.KeepAspectCentered,SizeFlagsVertical=SizeFlags.ShrinkCenter});
        nav.AddChild(Text("CyclingSimulator",26,Paper,Display));
        nav.AddChild(Spacer());
        string[] names=["Cockpit","Préparation","Historique","Parcours","Performance","Synchro","Affichage"];
        var group=new ButtonGroup();
        for(int i=0;i<names.Length;i++)
        {
            int tab=i;
            var button=navigation[i]=new Button { Text=names[i],ToggleMode=true,ButtonGroup=group,CustomMinimumSize=new(116,38),
                SizeFlagsVertical=SizeFlags.ShrinkCenter,Name="Nav"+i };
            button.AddThemeStyleboxOverride("normal",Box(Ink,16));
            button.AddThemeStyleboxOverride("pressed",Box(new("#29322b"),16));
            button.Pressed+=()=>Navigate(tab);
            nav.AddChild(button);
        }
        nav.AddChild(Spacer());
        Format(duration,25,Paper,Digits);
        nav.AddChild(Text("TEMPS ACTIF",14,Muted,Digits));
        nav.AddChild(duration);
        dashboardParts.Add(Separator(page));
        var title=Strip(page);
        Format(heading,36,Paper,Display);
        heading.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        heading.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        title.AddChild(heading);
        training.Today.CustomMinimumSize=new(365,38);
        title.AddChild(training.Today);
        training.Today.Pressed+=()=>training.LoadToday(()=>Navigate(1));
        Format(status,17,Lime);
        title.AddChild(status);
        page.AddChild(cockpit);
        cockpit.SizeFlagsVertical=SizeFlags.ExpandFill;
        page.AddChild(preparation);
        page.AddChild(journal);
        page.AddChild(catalogue);
        BuildCatalogue();
        BuildPerformance(page);
        BuildConnections(page);
        var body=Strip(cockpit);
        body.SizeFlagsVertical=SizeFlags.ExpandFill;
        body.AddThemeConstantOverride("separation",16);
        BuildStage(body);
        BuildGraphics(page);
        BuildTelemetry(body);

        var controls=Strip(cockpit);
        controls.AddChild(targetRow);
        controls.AddChild(ergRow);
        controls.AddChild(Spacer());
        controls.AddChild(adjustments);

        var config=ScrollPage(preparation);
        var configRow=Strip(config);
        configRow.AddThemeConstantOverride("separation",16);
        var fields=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};
        configRow.AddChild(fields);
        var equipment=Card(fields,"Matériel");
        equipment.AddChild(source);
        equipment.AddChild(sensors);
        var effort=Strip(equipment);
        effort.AddChild(Text("Difficulté de la pente",18,Paper));
        effort.AddChild(difficulty);
        effort.AddChild(Text("Tacx uniquement  ·  ±2 % max",16,Muted));
        BuildBikeOptions(fields);
        var session=Card(fields,"Entraînement");
        session.AddChild(training);
        Card(fields,"Profil cycliste").AddChild(profile);
        BuildStyle(fields);
        var climate=Strip(Card(fields,"Ciel et météo"));
        var solar=new OptionButton{Name="SolarMode"};
        foreach(string name in new[]{"Cycle · 24 min","Aube","Jour","Nuit"}) solar.AddItem(name);
        solar.ItemSelected+=i=>circuit.SolarMode=(int)i;
        climate.AddChild(solar);
        var weather=new OptionButton{Name="WeatherMode"};
        foreach(string name in new[]{"Météo variable","Temps sec","Pluie / neige"}) weather.AddItem(name);
        weather.ItemSelected+=i=>circuit.WeatherMode=(int)i;
        climate.AddChild(weather);
        var guide=new VBoxContainer {CustomMinimumSize=new(360,0)};
        configRow.AddChild(guide);
        BuildRouteMenu(guide);
        var archive=ScrollPage(journal);
        var recent=Card(archive,"Dernières sorties");
        history.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        recent.AddChild(history);
        recentTable.AddThemeConstantOverride("h_separation",24);
        recentTable.AddThemeConstantOverride("v_separation",8);
        recent.AddChild(recentTable);
        var details=new Button {Text="Bilan détaillé et courbe de puissance"};
        recent.AddChild(details);
        details.Pressed+=()=>{ simulationStats.ButtonPressed=displayed?.Source==MeasurementSource.Virtual; Navigate(4); };
        var export=Card(archive,"Ressenti et synchronisation Tredict");
        export.AddChild(completed);
        completed.FitToLongestItem=false;
        export.AddChild(sendRow);
        export.AddChild(transferMessage);
        BuildReview(archive);
        BuildRecords(archive);
        dashboardParts.Add(Separator(page));
        var footer=Strip(page);
        dashboardParts.AddRange([nav,title,controls,footer]);
        footer.CustomMinimumSize=new(0,52);
        Format(linkState,16,Muted);
        footer.AddChild(linkState);
        footer.AddChild(turn);
        footer.AddChild(setupLink);
        setupLink.Pressed+=()=>Navigate(1);
        footer.AddChild(Spacer());
        footer.AddChild(buttons);
        Accent(start);
        Accent(pause);
        Navigate(0);
    }
    private void BuildStyle(Container parent)
    {
        var row=Strip(Card(parent,"Couleurs de nuit"));
        var file=new ConfigFile();
        const string path="user://style.cfg";
        bool persist=!OS.GetCmdlineUserArgs().Any(a=>a.EndsWith("-smoke",StringComparison.Ordinal));
        var state=persist ? file.Load(path) : Error.FileNotFound;
        OptionButton Selector(string key,string label)
        {
            row.AddChild(Text(label,17,Paper));
            var buttons=new OptionButton{Name=key,CustomMinimumSize=new(155,0)};
            row.AddChild(buttons);
            foreach(var item in NightBike.Palettes) buttons.AddItem(item.Name);
            int index=state==Error.Ok ? file.GetValue("night",key,0).AsInt32() : 0;
            buttons.Select(Math.Clamp(index,0,buttons.ItemCount-1));
            return buttons;
        }
        var jersey=Selector("Jersey","Maillot");
        var frame=Selector("Frame","Cadre et roues");
        var note=Text("",15,Coral);
        row.AddChild(note);
        void Paint(long _)
        {
            circuit.Paint(jersey.Selected,frame.Selected);
            if(!persist) return;
            file.SetValue("night","Jersey",jersey.Selected);
            file.SetValue("night","Frame",frame.Selected);
            note.Text=state is Error.Ok or Error.FileNotFound && file.Save(path)==Error.Ok ? "" : "Réglage temporaire";
        }
        circuit.Paint(jersey.Selected,frame.Selected);
        jersey.ItemSelected+=Paint;
        frame.ItemSelected+=Paint;
    }
    private void ShowHistory(IReadOnlyList<RideSummary> rows)
    {
        foreach(var old in recentTable.GetChildren()) {recentTable.RemoveChild(old);old.QueueFree();}
        history.Visible=rows.Count==0;
        history.Text="Aucune sortie terminée.";
        if(rows.Count==0) return;
        foreach(var caption in new[]{"Départ","Source","Durée","Circuit","Capteur","Puiss. moy.","Puiss. max.","FC moy."})
            recentTable.AddChild(Text(caption,16,Muted));
        foreach(var r in rows)
        {
            string Measure(double? n,string format,string unit)=>n is double value ? value.ToString(format)+" "+unit : "—";
            foreach(var value in new[]{r.Started.LocalDateTime.ToString("dd/MM  HH:mm"),
                r.Source==MeasurementSource.Bluetooth ? "Bluetooth" : "Simulation",TimeSpan.FromSeconds(r.Seconds).ToString(@"hh\:mm\:ss"),
                Measure(r.CircuitKm,"0.00","km"),Measure(r.DistanceKm,"0.00","km"),Measure(r.AverageWatts,"0","W"),Measure(r.PeakWatts,"0","W"),Measure(r.AverageBpm,"0","bpm")})
                recentTable.AddChild(Text(value,21,Paper,Digits));
        }
    }
    private void BuildStage(Container parent)
    {
        var card=new PanelContainer { SizeFlagsHorizontal=SizeFlags.ExpandFill };
        card.AddThemeStyleboxOverride("panel",Box(RideStyle.Panel,0,8,true));
        parent.AddChild(card);
        var col=new VBoxContainer();
        col.AddThemeConstantOverride("separation",0);
        card.AddChild(col);
        var stage=new Control { SizeFlagsVertical=SizeFlags.ExpandFill, ClipContents=true };
        col.AddChild(stage);
        stage.AddChild(circuit);
        circuit.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var shade=new ColorRect { MouseFilter=MouseFilterEnum.Ignore,
            Material=new ShaderMaterial {Shader=GD.Load<Shader>("res://stage_shade.gdshader")} };
        stage.AddChild(shade);
        shade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var top=new VBoxContainer {Position=new(25,19),MouseFilter=MouseFilterEnum.Ignore};
        top.AddThemeConstantOverride("separation",0);
        stage.AddChild(top);
        BuildGuidance(stage,top);
        stage.AddChild(camera);
        BuildImmersion(stage);
        BuildPhysicsDisplay(stage);
        camera.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight);
        camera.OffsetLeft=-150;camera.OffsetRight=-20;camera.OffsetTop=20;camera.OffsetBottom=57;
        camera.AddThemeStyleboxOverride("normal",Box(new("#161b26ce"),14));
        const string cameraHint = "Glisser pour tourner. Molette pour zoomer. Double-cliquer pour recentrer.";
        camera.Toggled += on => {
            circuit.FirstPerson = on;
            camera.Text = on ? "Vue arrière" : "Vue guidon";
            camera.TooltipText = on ? "Revenir à la vue arrière" : cameraHint;
        };
        camera.TooltipText = cameraHint;
        stage.GuiInput += input => {
            if (input is InputEventMouseMotion motion && motion.ButtonMask.HasFlag(MouseButtonMask.Left))
                circuit.RotateView(-motion.Relative.X * .008f);
            if (input is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true, DoubleClick: true })
                circuit.CentreView();
            if (input is InputEventMouseButton { Pressed: true } wheel &&
                wheel.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown)
                circuit.ZoomView(wheel.ButtonIndex == MouseButton.WheelUp ? wheel.Factor : -wheel.Factor);
        };
        Format(lap,21,Paper,Digits);
        stage.AddChild(lap);
        lap.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomLeft);
        lap.OffsetLeft=24;lap.OffsetTop=-49;lap.OffsetRight=210;lap.OffsetBottom=-12;
        var foot=new MarginContainer();
        foreach(var side in new[]{"left","right"}) foot.AddThemeConstantOverride("margin_"+side,20);
        foot.AddThemeConstantOverride("margin_top",10);
        foot.AddThemeConstantOverride("margin_bottom",12);
        col.AddChild(foot);
        dashboardParts.Add(foot);
        var row=Strip(foot);
        Stat(row,"Distance",distance,"km");
        Stat(row,"Pente",slope,"%");
        Stat(row,"Dénivelé",climb,"m");
        var profileBox=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};
        row.AddChild(profileBox);
        var hint=Strip(profileBox);
        hint.AddChild(Text("Prochain kilomètre",15,Muted));
        hint.AddChild(Spacer());
        Format(forecast,15,Paper);
        hint.AddChild(forecast);
        elevation.CustomMinimumSize=new(218,42);
        profileBox.AddChild(elevation);
    }
    private void BuildTelemetry(Container parent)
    {
        var side=new VBoxContainer {CustomMinimumSize=new(336,0)};
        dashboardParts.Add(side);
        parent.AddChild(side);
        var telemetry=Card(side,"EFFORT   /   INSTANTANÉ");
        var main=Strip(telemetry);
        Format(power,80,Lime,Display);
        main.AddChild(power);
        main.AddChild(Text("W",31,Lime,Digits));
        main.AddChild(Spacer());
        Format(shortPower,17,Muted,Digits);
        main.AddChild(shortPower);
        Separator(telemetry);
        var pair=Strip(telemetry);
        Stat(pair,"Cadence",cadence,"tr/min");
        Stat(pair,"Fréquence cardiaque",pulse,"bpm");
        Separator(telemetry);
        var velocity=Strip(telemetry);
        Stat(velocity,"Vitesse circuit",speed,"km/h");
        Stat(velocity,"Vitesse capteur",trainerSpeed,"km/h");
        pulse.AddThemeColorOverride("font_color",new Color("#ff98a4"));
        speed.AddThemeColorOverride("font_color",new Color("#72ecff"));
        var graph=Card(side,"PUISSANCE   /   2 MIN");
        graph.AddChild(trace);
        var ticks=Strip(graph);
        ticks.AddChild(Text("−2 min",14,Muted));
        ticks.AddChild(Spacer());
        ticks.AddChild(Text("Maintenant",14,Muted));
        workoutCard.AddThemeStyleboxOverride("panel",Box(RideStyle.Panel,18,6,true));
        side.AddChild(workoutCard);
        workoutCard.AddChild(intervalBox);
        Format(intervalLine,21,Paper,Digits);
        intervalLine.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        Format(nextLine,15,Muted);
        nextLine.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        intervalBox.AddChild(intervalLine);
        intervalBox.AddChild(workoutChart);
        workoutChart.CustomMinimumSize=new(0,26);
        intervalBox.AddChild(nextLine);
    }
    private void UpdateDashboard(RideView view)
    {
        static string Val(double? n,string f="0")=>n?.ToString(f) ?? "—";
        training.Today.Visible=pageIndex==0 && !view.HasRide && view.Plan==null;
        if(pageIndex==0) heading.Text=view.Plan?.Name ?? "Sortie libre";
        power.Text=Val(view.Trainer?.Watts);
        var mass=Volatile.Read(ref savedProfile)?.MassKg;
        shortPower.Text=view.Power3s is double avg
            ? $"3 s   {avg:0} W"+(mass is >0 ? $"\n{avg/mass.Value:0.00} W/kg" : "")
            : "3 s   —";
        cadence.Text=view.Source==MeasurementSource.Virtual && view.Trainer!=null
            ? Val(view.Riding ? circuit.DisplayCadence : 0) : Val(view.Trainer?.CadenceRpm);
        pulse.Text=Val(view.Bpm);
        speed.Text=Val(view.Circuit.Speed*3.6,"0.0");
        trainerSpeed.Text=Val(view.Trainer?.SpeedKph,"0.0");
        distance.Text=Val(view.Circuit.Metres/1000,"0.00");
        climb.Text=Val(view.Circuit.Ascent);
        ShowRoute(view);
        slope.AddThemeColorOverride("font_color",CircuitMap.Tint(view.Circuit.Slope()));
        linkState.Text=view.Source==MeasurementSource.Virtual ? "Home trainer simulé" :
            view.Trainer==null ? "Bluetooth · en attente du home trainer" : "Home trainer Bluetooth";
        setupLink.Visible=!view.Riding && pageIndex!=1;
        start.Visible=!view.Riding;
        pause.Visible=view.Riding;
        finish.Visible=view.HasRide;
        workoutCard.Visible=view.Plan!=null;
        if(view.Plan!=null)
        {
            var p=view.Training;
            workoutChart.Observe(view.Plan,p,view.Trainer?.Watts);
            if(p.Index>=view.Plan.Steps.Length) {intervalLine.Text="Séance terminée";nextLine.Text=$"{p.Passed}/{p.Scored} intervalles réussis";return;}
            var s=view.Plan.Steps[p.Index];
            string left=s.Distance ? $"{s.Length-p.Progress:0} m" : TimeSpan.FromSeconds(Math.Max(0,s.Length-p.Progress)).ToString(@"m\:ss");
            intervalLine.Text=$"{p.Index+1}/{view.Plan.Steps.Length}   {s.Name}   ·   {left}";
            nextLine.Text=(p.Target(view.Plan) is int target ? $"Cible {target} W" : "Effort libre")+$"   ·   {p.Intensity} %"+
                (s.Cadence is int c ? $"   ·   {c} tr/min" : "")+"\nEnsuite   "+(view.Plan.Steps.ElementAtOrDefault(p.Index+1)?.Name ?? "Sortie libre");
        }
    }
}
