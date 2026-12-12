using Godot;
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
    private readonly Label[] metrics=Enumerable.Range(0,8).Select(_=>new Label()).ToArray();
    private readonly Label overlayState=new(),overlayInterval=new();
    private readonly RouteProfile nextKm=new();
    private readonly Label overlayForecast=new();

    private static void Place(Control parent,Control child,LayoutPreset preset,int x,int y,int width,int height)
    {
        parent.AddChild(child);
        child.SetAnchorsAndOffsetsPreset(preset);
        child.OffsetLeft=x;
        child.OffsetTop=y;
        child.OffsetRight=x+width;
        child.OffsetBottom=y+height;
    }

    private void BuildImmersion(Control stage)
    {
        var glass=Box(new("#081321e6"),16,9,true);
        glass.BorderColor=new("#284259");
        Place(stage,immersion,LayoutPreset.TopRight,-324,20,164,37);
        immersion.AddThemeStyleboxOverride("normal",glass);
        immersion.Pressed+=()=>SetImmersion(!immersive);
        Place(stage,quality,LayoutPreset.TopRight,-473,20,139,37);
        quality.AddThemeStyleboxOverride("normal",glass);
        quality.AddItem("Performance");
        quality.AddItem("Élevé");
        quality.AddItem("Ultra");
        bool forward=RenderingServer.GetCurrentRenderingMethod()=="forward_plus";
        quality.TooltipText=forward ? "Forward+  ·  Ultra active les reflets et l’occlusion ambiante" :
            "Qualité graphique  ·  Pour les reflets avancés, utiliser le raccourci Ultra du menu Démarrer.";
        int level=forward ? 2 : 1;
        string configPath="user://graphics.cfg";
        bool persist=!OS.GetCmdlineUserArgs().Any(a=>a.EndsWith("-smoke",StringComparison.Ordinal));
        var settings=new ConfigFile();
        if(persist && !forward && settings.Load(configPath)==Error.Ok)
            level=Math.Clamp(settings.GetValue("video","quality",1).AsInt32(),0,2);
        quality.Select(level);
        circuit.Quality(level);
        quality.ItemSelected+=index=>{
            circuit.Quality((int)index);
            if(!persist || forward) return;
            settings.SetValue("video","quality",(int)index);
            if(settings.Save(configPath)!=Error.Ok) quality.TooltipText="Réglage temporaire · sauvegarde indisponible";
        };
        stage.AddChild(overlay);
        overlay.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var data=new PanelContainer();
        data.AddThemeStyleboxOverride("panel",glass);
        Place(overlay,data,LayoutPreset.CenterTop,-382,18,764,86);
        var row=Strip(data);
        row.AddThemeConstantOverride("separation",8);
        string[] units=["WATTS","TR/MIN","BPM","KM/H","KM","PENTE %","D+ M","TEMPS"];
        for(int i=0;i<units.Length;i++)
        {
            var col=new VBoxContainer { SizeFlagsHorizontal=SizeFlags.ExpandFill };
            col.AddThemeConstantOverride("separation",0);
            if(i==7) col.CustomMinimumSize=new(112,0);
            row.AddChild(col);
            col.AddChild(Text(units[i],15,Muted,Digits));
            Format(metrics[i],i==0 ? 39 : 33,i==0 ? Lime : Paper,i==0 ? Display : Digits);
            col.AddChild(metrics[i]);
        }
        var cue=new PanelContainer();
        cue.AddThemeStyleboxOverride("panel",glass);
        Place(overlay,cue,LayoutPreset.TopLeft,24,270,244,92);
        var ascent=new VBoxContainer();
        cue.AddChild(ascent);
        Format(overlayForecast,17,Paper,Digits);
        ascent.AddChild(overlayForecast);
        nextKm.CustomMinimumSize=new(210,44);
        ascent.AddChild(nextKm);
        Format(overlayInterval,23,Lime,Digits);
        overlayInterval.HorizontalAlignment=HorizontalAlignment.Center;
        overlayInterval.AddThemeConstantOverride("outline_size",6);
        overlayInterval.AddThemeColorOverride("font_outline_color",Ink);
        overlayInterval.TextOverrunBehavior=TextServer.OverrunBehavior.TrimEllipsis;
        Place(overlay,overlayInterval,LayoutPreset.CenterTop,-455,114,910,60);
        var panel=new PanelContainer();
        panel.AddThemeStyleboxOverride("panel",glass);
        overlay.AddChild(panel);
        panel.SetAnchorsAndOffsetsPreset(LayoutPreset.BottomWide);
        panel.OffsetLeft=18;panel.OffsetRight=-18;panel.OffsetTop=-83;panel.OffsetBottom=-15;
        panel.AddChild(actions);
        Format(overlayState,18,Paper,Digits);
        overlayState.SizeFlagsHorizontal=SizeFlags.ExpandFill;
        overlayState.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        actions.AddChild(overlayState);
        var map=new Button { Name="OverlayMap",Text="Parcours" };
        map.Pressed+=()=>Navigate(3);
        actions.AddChild(map);
    }
    private void SetImmersion(bool enabled)
    {
        if(enabled==immersive || pageIndex!=0) return;
        immersive=enabled;
        overlay.Visible=enabled;
        immersion.Text=enabled ? "Cockpit   Échap" : "Immersion   F11";
        mini.SetAnchorsAndOffsetsPreset(enabled ? LayoutPreset.TopLeft : LayoutPreset.TopRight);
        mini.OffsetLeft=enabled ? 24 : -250;
        mini.OffsetRight=enabled ? 268 : -20;
        mini.OffsetTop=enabled ? 104 : 71;
        mini.OffsetBottom=enabled ? 260 : 225;
        foreach(var part in dashboardParts) part.Visible=!enabled;
        foreach(var side in new[]{"left","right","top","bottom"})
            AddThemeConstantOverride("margin_"+side,enabled ? 0 : side switch {"top"=>8,"bottom"=>10,_=>26});
        int shift=enabled ? 90 : -90;
        fork.OffsetTop-=shift;
        fork.OffsetBottom-=shift;
        lap.OffsetTop-=shift;
        lap.OffsetBottom-=shift;
        bool windowedTest=DisplayServer.GetName()=="headless" || OS.GetCmdlineUserArgs().Contains("--ride-smoke");
        if(enabled)
        {
            // Keep the original controls and callbacks, including immediate cancellation of the BLE command.
            foreach(var item in new Control[]{turn,adjustments,release,buttons})
            {
                moved.Add((item,item.GetParent(),item.GetIndex()));
                item.Reparent(actions,false);
            }
            previousWindow=GetWindow().Mode;
            previousResolution=GetWindow().ContentScaleSize;
            GetWindow().ContentScaleSize=new(1920,1080);
            if(!windowedTest) GetWindow().Mode=Window.ModeEnum.Fullscreen;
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
            release.Show();
            GetWindow().ContentScaleSize=previousResolution;
            if(!windowedTest) GetWindow().Mode=previousWindow;
        }
    }

    private void UpdateImmersion()
    {
        if(!immersive || displayed is not {} view) return;
        metrics[0].Text=power.Text;
        metrics[1].Text=cadence.Text;
        metrics[2].Text=pulse.Text;
        metrics[3].Text=speed.Text;
        metrics[4].Text=distance.Text;
        metrics[5].Text=slope.Text;
        metrics[6].Text=climb.Text;
        metrics[7].Text=duration.Text;
        overlayForecast.Text=forecast.Text;
        nextKm.Observe(view.Circuit);
        release.Visible=ergRow.Visible || !release.Disabled;
        string state=ergRow.Visible ? ergState.Text : "";
        overlayState.Text=string.Join("    /    ",new[]{linkState.Text,status.Text,state}.Where(t=>t.Length>0));
        overlayInterval.Text=view.Plan==null ? "" : intervalLine.Text+"    ·    "+nextLine.Text;
    }
}
