using Godot;
using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using static RideStyle;

public partial class RideScreen
{
    private bool immersive;
    private Window.ModeEnum previousWindow;
    private Vector2I previousResolution;
    private readonly List<Control> dashboardParts=[];
    private readonly List<(Control Item,Node Parent,int Index)> moved=[];
    private readonly Button immersion=new(){Name="Immersion",Text="Immersion   F11",FocusMode=FocusModeEnum.None};
    private readonly OptionButton quality=new(){Name="Quality",FitToLongestItem=false,FocusMode=FocusModeEnum.None};
    private readonly Control overlay=new(){Name="RideOverlay",Visible=false,MouseFilter=MouseFilterEnum.Ignore};
    private readonly HBoxContainer actions=new();
    private Label powerUnit=null!;
    private readonly FrameReadout diagnostics=new(){ Name="FrameReadout",Visible=false,MouseFilter=MouseFilterEnum.Ignore };
    private readonly Label[] metrics=Enumerable.Range(0,8).Select(_=>new Label()).ToArray();
    private readonly Label overlayState=new(),overlayInterval=new();
    private readonly RouteProfile nextKm=new();
    private readonly Label overlayForecast=new();
    private readonly SectionDisplay chrono=new(){Name="SectionWatch",Visible=false,MouseFilter=MouseFilterEnum.Ignore};
    private readonly PanelContainer award=new(){Visible=false,Name="Milestone",MouseFilter=MouseFilterEnum.Ignore};
    private readonly Label awardTitle=new(){HorizontalAlignment=HorizontalAlignment.Center,MouseFilter=MouseFilterEnum.Ignore};
    private Tween? celebration;
    private void Announce(RideView? previous,RideView current)
    {
        if(!current.Riding) {award.Hide();return;}
        if(previous is not {Riding:true} || pageIndex!=0) return;
        var kind=RideMilestones.Crossed(previous.Circuit,current.Circuit,previous.Training.Index,
            current.Training.Index,current.Plan?.Steps.Length??0);
        if(kind==Milestone.None) return;
        if(kind==Milestone.Summit && current.Circuit.Path is {} path) circuit.Summit(path.Link);
        awardTitle.Text=kind switch {
            Milestone.Summit=>"SOMMET    /    "+current.Circuit.Path?.Way().Road.Name.ToUpperInvariant(),
            Milestone.Workout when current.Training.Scored==0=>"SÉANCE TERMINÉE",
            Milestone.Workout=>$"SÉANCE TERMINÉE    /    {current.Training.Passed} SUR {current.Training.Scored} RÉUSSIS",
            Milestone.Interval=>$"INTERVALLE {current.Training.Index}    /    "+
                (current.Training.Passed>previous.Training.Passed ? "RÉUSSI" :
                 current.Training.Scored>previous.Training.Scored ? "HORS CIBLE" : "TERMINÉ"),
            _=>$"{(int)(current.Circuit.Metres/1000)} KM    /    +{current.Circuit.Ascent:0} M"};
        celebration?.Kill();
        award.Show();
        award.Modulate=new Color(1,1,1,0);
        float y=immersive ? 187 : 105;
        award.Position=new(award.Position.X,y+20);
        celebration=CreateTween();
        celebration.TweenProperty(award,"position:y",y,.36).SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out);
        celebration.Parallel().TweenProperty(award,"modulate:a",1f,.26);
        celebration.TweenInterval(kind==Milestone.Summit ? 4 : 1.65);
        celebration.TweenProperty(award,"modulate:a",0f,.45);
        celebration.TweenCallback(Callable.From(award.Hide));
    }

    private static void Place(Control parent,Control child,LayoutPreset preset,int x,int y,int width,int height)
    {
        parent.AddChild(child);
        child.SetAnchorsAndOffsetsPreset(preset);
        child.OffsetLeft=x;
        child.OffsetTop=y;
        child.OffsetRight=x+width;
        child.OffsetBottom=y+height;
    }

    private void PlaceDiagnostics()
    {
        float bottom=fork.Visible ? fork.OffsetTop-10 : immersive ? -91 : -14;
        diagnostics.OffsetTop=bottom-94;
        diagnostics.OffsetBottom=bottom;
    }

    private void BuildImmersion(Control stage)
    {
        var glass=Box(new("#071222dc"),16,12,true);
        glass.BorderColor=new("#284259");
        Place(stage,immersion,LayoutPreset.TopRight,-324,20,164,37);
        immersion.AddThemeStyleboxOverride("normal",glass);
        immersion.Pressed+=()=>SetImmersion(!immersive);
        Place(stage,quality,LayoutPreset.TopRight,-473,20,139,37);
        quality.AddThemeStyleboxOverride("normal",glass);
        quality.AddItem("Performance");
        quality.AddItem("Élevé");
        quality.AddItem("Ultra");
        quality.AddItem("Auto · 60");
        bool forward=RenderingServer.GetCurrentRenderingMethod()=="forward_plus";
        quality.TooltipText=forward ? "Forward+  ·  Ultra active les reflets et l’occlusion ambiante" :
            "Qualité graphique  ·  Pour les reflets avancés, utiliser le raccourci Ultra du menu Démarrer.";
        ConfigureGraphics(forward);
        stage.AddChild(overlay);
        Place(stage,chrono,LayoutPreset.TopLeft,24,111,286,122);
        diagnostics.Source=circuit;
        diagnostics.Controller=controller;
        Place(stage,diagnostics,LayoutPreset.CenterBottom,-340,-131,680,94);
        fork.VisibilityChanged+=PlaceDiagnostics;
        diagnostics.VisibilityChanged+=PlaceDiagnostics;
        overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        HBoxContainer Floating(int x,int width,Color hue)
        {
            var data=new PanelContainer { MouseFilter=MouseFilterEnum.Ignore };
            var shell=Box(new("#081326e5"),18,13,true);
            shell.BorderWidthTop=3;
            shell.BorderColor=new(hue,.62f);
            shell.ShadowSize=10;
            shell.ShadowColor=new("#02081255");
            data.AddThemeStyleboxOverride("panel",shell);
            Place(overlay,data,LayoutPreset.CenterTop,x,18,width,92);
            var contents=Strip(data);
            contents.AddThemeConstantOverride("separation",14);
            return contents;
        }
        var watts=Floating(-457,345,Lime);
        var road=Floating(-96,553,new("#55d8ff"));
        string[] units=["WATTS","TR/MIN","BPM","KM/H","KM","PENTE %","D+ M","TEMPS"];
        for(int i=0;i<units.Length;i++)
        {
            var col=new VBoxContainer { SizeFlagsHorizontal=SizeFlags.ExpandFill };
            col.AddThemeConstantOverride("separation",0);
            if(i==7) col.CustomMinimumSize=new(126,0);
            (i<3 ? watts : road).AddChild(col);
            var unit=Text(units[i],16,i<3 ? new("#c2d8ab") : new("#a8d7f0"),Digits);
            if(i==0) powerUnit=unit;
            col.AddChild(unit);
            Format(metrics[i],i==0 ? 45 : 36,i switch {0=>Lime,2=>new("#ff98a4"),3=>new("#72ecff"),_=>Paper},i==0 ? Display : Digits);
            col.AddChild(metrics[i]);
        }
        var badge=Box(new("#081727ee"),18,15,true);
        badge.BorderColor=new("#5defff");
        badge.BorderWidthLeft=badge.BorderWidthRight=5;
        badge.ShadowColor=new("#2edaff36");
        badge.ShadowSize=12;
        award.AddThemeStyleboxOverride("panel",badge);
        Format(awardTitle,27,Paper,Display);
        award.AddChild(awardTitle);
        Place(stage,award,LayoutPreset.CenterTop,-224,114,448,53);
        var cue=new PanelContainer();
        cue.AddThemeStyleboxOverride("panel",glass);
        Place(overlay,cue,LayoutPreset.TopLeft,24,302,286,92);
        var ascent=new VBoxContainer();
        cue.AddChild(ascent);
        Format(overlayForecast,17,Paper,Digits);
        ascent.AddChild(overlayForecast);
        nextKm.CustomMinimumSize=new(210,60);
        ascent.AddChild(nextKm);
        Format(overlayInterval,23,Lime,Digits);
        overlayInterval.HorizontalAlignment=HorizontalAlignment.Center;
        overlayInterval.AddThemeConstantOverride("outline_size",6);
        overlayInterval.AddThemeColorOverride("font_outline_color",Ink);
        overlayInterval.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        Place(overlay,overlayInterval,LayoutPreset.CenterTop,-455,114,910,60);
        var panel=new PanelContainer { SizeFlagsHorizontal=SizeFlags.ShrinkEnd };
        panel.AddThemeStyleboxOverride("panel",glass);
        var dock=new HBoxContainer { Alignment=BoxContainer.AlignmentMode.End,MouseFilter=MouseFilterEnum.Ignore };
        overlay.AddChild(dock);
        dock.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        dock.OffsetLeft=18;dock.OffsetRight=-18;dock.OffsetTop=-81;dock.OffsetBottom=-15;
        var message=new PanelContainer {CustomMinimumSize=new(495,0)};
        message.AddThemeStyleboxOverride("panel",glass);
        dock.AddChild(message);
        dock.AddChild(Spacer());
        dock.AddChild(panel);
        panel.AddChild(actions);
        Format(overlayState,18,Paper,Digits);
        overlayState.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        overlayState.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        message.GrowVertical=GrowDirection.Begin;
        dock.GrowVertical=GrowDirection.Begin;
        message.AddChild(overlayState);
        var map=new Button { Name="OverlayMap",Text="Parcours" };
        map.Pressed+=()=>Navigate(3);
        map.AddThemeStyleboxOverride("normal",glass);
        Place(overlay,map,LayoutPreset.TopRight,-310,289,138,39);
        var display=new Button { Name="OverlayDisplay",Text="Affichage" };
        display.Pressed+=()=>Navigate(6);
        display.AddThemeStyleboxOverride("normal",glass);
        Place(overlay,display,LayoutPreset.TopRight,-162,289,138,39);
    }
    private void SetImmersion(bool enabled)
    {
        if(enabled==immersive || pageIndex!=0) return;
        immersive=enabled;
        chrono.Observe(displayed?.Timing,enabled);
        overlay.Visible=enabled;
        immersion.Text=enabled ? "Cockpit   Échap" : "Immersion   F11";
        mini.OffsetLeft=enabled ? -310 : -250;
        mini.OffsetRight=enabled ? -24 : -20;
        mini.OffsetTop=enabled ? 107 : 71;
        mini.OffsetBottom=enabled ? 280 : 225;
        foreach(var part in dashboardParts) part.Visible=!enabled;
        foreach(var side in new[]{"left","right","top","bottom"})
            AddThemeConstantOverride("margin_"+side,enabled ? 0 : side switch {"top"=>8,"bottom"=>10,_=>26});
        int shift=enabled ? 90 : -90;
        fork.OffsetTop-=shift;
        fork.OffsetBottom-=shift;
        PlaceDiagnostics();
        lap.OffsetTop-=shift;
        lap.OffsetBottom-=shift;
        bool switchMode=displayMode==0 && !graphicsTest;
        if(enabled)
        {
            // Keep the original controls and callbacks, including immediate cancellation of the BLE command.
            foreach(var item in new Control[]{turn,adjustments,grade,release,buttons})
            {
                moved.Add((item,item.GetParent(),item.GetIndex()));
                item.Reparent(actions,false);
            }
            previousWindow=GetWindow().Mode;
            previousResolution=GetWindow().ContentScaleSize;
            GetWindow().ContentScaleSize=new(1920,1080);
            if(switchMode) GetWindow().Mode=Window.ModeEnum.Fullscreen;
            UpdateImmersion();
        }
        else
        {
            for(int i=moved.Count-1;i>=0;i--)
            {
                var (item,parent,index)=moved[i];
                item.Reparent(parent,false);
                parent.MoveChild(item,index);
            }
            moved.Clear();
            GetWindow().ContentScaleSize=previousResolution;
            if(switchMode) GetWindow().Mode=previousWindow;
        }
    }

    private void UpdateImmersion()
    {
        if(!immersive || displayed is not {} view) return;
        metrics[0].Text=view.Power3s?.ToString("0") ?? power.Text;
        powerUnit.Text=view.Power3s.HasValue ? "WATTS 3 S" : "WATTS";
        metrics[1].Text=cadence.Text;
        metrics[2].Text=pulse.Text;
        metrics[3].Text=speed.Text;
        metrics[4].Text=distance.Text;
        metrics[5].Text=slope.Text;
        metrics[5].AddThemeColorOverride("font_color",CircuitMap.Tint(view.Circuit.Slope()));
        metrics[6].Text=climb.Text;
        metrics[7].Text=duration.Text;
        overlayForecast.Text="1 KM    /    "+forecast.Text;
        overlayForecast.AddThemeColorOverride("font_color",forecast.GetThemeColor("font_color"));
        nextKm.Observe(view.Circuit);
        string state=ergRow.Visible ? ergState.Text : "";
        overlayState.Text=string.Join("    /    ",new[]{linkState.Text,status.Text,state}.Where(t=>t.Length>0));
        overlayInterval.Text=view.Plan==null ? "" : intervalLine.Text+"    ·    "+nextLine.Text;
    }
}
