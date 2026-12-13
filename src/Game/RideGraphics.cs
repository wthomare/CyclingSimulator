using Godot;
using static RideStyle;

public partial class RideScreen
{
    private readonly ScrollContainer graphics=new();
    private readonly OptionButton monitor=new(){Name="Monitor"}, windowMode=new(){Name="WindowMode"},
        preset=new(){Name="GraphicsQuality"}, mapRange=new(){Name="MapRange"}, glow=new(){Name="Glow"};
    private readonly Label graphicsMessage=new();
    private readonly ConfigFile video=new();
    private string? graphicsPath;
    private string qualityKey="quality";
    private bool graphicsTest;
    private int displayMode;

    private void ConfigureGraphics(bool forward)
    {
        var args=OS.GetCmdlineUserArgs();
        graphicsTest=DisplayServer.GetName()=="headless" || args.Any(a=>a.EndsWith("-smoke",StringComparison.Ordinal));
        if(!graphicsTest) graphicsPath="user://graphics.cfg";
        else if(DisplayServer.GetName()!="headless" && args.Contains("--display-test") &&
                System.Environment.GetEnvironmentVariable("CYCLINGSIMULATOR_DATA_DIR") is {Length:>0} folder &&
                System.IO.File.Exists(System.IO.Path.Combine(folder,"isolated-ui-test")))
        {
            graphicsPath=System.IO.Path.Combine(folder,"graphics.cfg");
            graphicsTest=false;
        }
        if(graphicsPath!=null && video.Load(graphicsPath) is not (Error.Ok or Error.FileNotFound))
        {
            video.Clear();
            graphicsPath=null;
        }
        qualityKey=forward ? "quality_forward" : "quality";
        quality.Select(Setting(qualityKey,forward ? 2 : 3,3));
        quality.ItemSelected+=index=>{
            circuit.Quality((int)index);
            video.SetValue("video",qualityKey,(int)index);
            if(!SaveGraphics()) quality.TooltipText="Réglage temporaire · sauvegarde indisponible";
        };
        displayMode=Setting("mode",0,2);
        RenderPreferences();
        if(graphicsTest) return;
        var window=GetWindow();
        if(video.HasSectionKey("video","screen"))
            PlaceWindow(Setting("screen",DisplayServer.GetPrimaryScreen(),DisplayServer.GetScreenCount()-1));
        else if(window.Mode==Window.ModeEnum.Windowed)
        {
            var usable=DisplayServer.ScreenGetUsableRect(window.CurrentScreen).Size;
            if(window.Size.X>=usable.X || window.Size.Y>=usable.Y) PlaceWindow(window.CurrentScreen);
        }
    }

    private int Setting(string key,int fallback,int max)
    {
        int value=video.GetValue("video",key,fallback).AsInt32();
        return value>=0 && value<=max ? value : fallback;
    }

    private bool SaveGraphics()=>graphicsTest || (graphicsPath!=null && video.Save(graphicsPath)==Error.Ok);

    private void RenderPreferences()
    {
        circuit.Quality(quality.Selected);
        circuit.Glow(Setting("glow",1,1)==1);
        mini.SetRange(Setting("map",1,2));
    }

    private void BuildGraphics(Container page)
    {
        page.AddChild(graphics);
        var body=ScrollPage(graphics);
        void Row(Container card,string caption,string hint,OptionButton choice,params string[] items)
        {
            var row=Strip(card);
            var col=new VBoxContainer {SizeFlagsHorizontal=SizeFlags.ExpandFill};
            col.AddThemeConstantOverride("separation",2);
            row.AddChild(col);
            col.AddChild(Text(caption,23,Paper,Digits));
            col.AddChild(Text(hint,17,Muted));
            choice.CustomMinimumSize=new(395,45);
            choice.SizeFlagsVertical=SizeFlags.ShrinkCenter;
            foreach(string item in items) choice.AddItem(item);
            row.AddChild(choice);
        }
        var screen=Card(body,"01    /    ÉCRAN ET FENÊTRE");
        Row(screen,"Moniteur","Choisis l’écran du jeu. L’autre écran reste disponible pour la vidéo.",monitor);
        Separator(screen);
        Row(screen,"Mode d’affichage","F11 bascule entre cockpit et immersion. En mode fenêtré, la fenêtre reste redimensionnable.",windowMode,
            "Plein écran en immersion uniquement","Fenêtré","Plein écran");
        var rendering=Card(body,"02    /    IMAGE ET NAVIGATION");
        Row(rendering,"Qualité graphique","Auto adapte la résolution 3D pour viser 60 images par seconde.",preset,
            Enumerable.Range(0,quality.ItemCount).Select(quality.GetItemText).ToArray());
        Separator(rendering);
        Row(rendering,"Halos lumineux","Adoucis les contours des néons et des portiques.",glow,"Désactivés","Activés");
        Separator(rendering);
        Row(rendering,"Mini-carte","Hauteur de terrain visible en course. La carte générale conserve son échelle.",mapRange,
            "Proche   ·   650 m","Large   ·   1,3 km","Panoramique   ·   2,6 km");
        var actionsRow=Strip(body);
        Format(graphicsMessage,18,Lime);
        actionsRow.AddChild(graphicsMessage);
        actionsRow.AddChild(Spacer());
        var back=new Button {Text="Retour au cockpit"};
        back.Pressed+=()=>Navigate(0);
        actionsRow.AddChild(back);
        var apply=new Button {Text="Appliquer",Name="ApplyGraphics",CustomMinimumSize=new(175,46)};
        Accent(apply);
        apply.Pressed+=ApplyGraphics;
        actionsRow.AddChild(apply);
    }

    private void ShowGraphics()
    {
        monitor.Clear();
        for(int i=0;i<DisplayServer.GetScreenCount();i++)
        {
            var size=DisplayServer.ScreenGetSize(i);
            string primary=i==DisplayServer.GetPrimaryScreen() ? "   ·   Principal" : "";
            monitor.AddItem($"Écran {i+1}   ·   {size.X} × {size.Y}{primary}");
        }
        monitor.Select(Math.Max(0,GetWindow().CurrentScreen));
        windowMode.Select(displayMode);
        preset.Select(quality.Selected);
        glow.Select(Setting("glow",1,1));
        mapRange.Select(Setting("map",1,2));
        graphicsMessage.Text="";
    }

    private void ApplyGraphics()
    {
        if(monitor.ItemCount!=DisplayServer.GetScreenCount() || monitor.Selected<0)
        {
            ShowGraphics();
            graphicsMessage.Text="Écrans modifiés · vérifie la sélection.";
            return;
        }
        displayMode=windowMode.Selected;
        quality.Select(preset.Selected);
        video.SetValue("video",qualityKey,quality.Selected);
        video.SetValue("video","map",mapRange.Selected);
        video.SetValue("video","glow",glow.Selected);
        video.SetValue("video","mode",displayMode);
        video.SetValue("video","screen",monitor.Selected);
        RenderPreferences();
        if(!graphicsTest && (GetWindow().CurrentScreen!=monitor.Selected ||
            (GetWindow().Mode==Window.ModeEnum.Fullscreen)!=(displayMode==2)))
            PlaceWindow(monitor.Selected);
        graphicsMessage.Text=SaveGraphics() ? "Réglages appliqués" : "Réglages temporaires · sauvegarde indisponible";
    }

    private void PlaceWindow(int screen)
    {
        var area=DisplayServer.ScreenGetUsableRect(screen);
        if(area.Size.X<=0 || area.Size.Y<=0) return;
        var window=GetWindow();
        window.Mode=Window.ModeEnum.Windowed;
        window.CurrentScreen=screen;
        int unit=Math.Min(120,Math.Min(area.Size.X*9/160,area.Size.Y/10));
        window.Size=new Vector2I(16*unit,9*unit);
        window.Position=area.Position+(area.Size-window.Size)/2;
        if(displayMode==2) window.Mode=Window.ModeEnum.Fullscreen;
    }
}
