using CyclingSimulator.Core;
using CyclingSimulator.Infrastructure;
using Godot;
using static RideStyle;

public partial class RideScreen
{
    private readonly OptionButton bikeKit=new(){Name="BikeKit"};
    private readonly CheckButton pacer=new(){Name="Pacer",Text="Meneur lumineux"};
    private readonly SpinBox paceTarget=new(){Name="PaceTarget",MinValue=5,MaxValue=60,Step=1,Value=30,Suffix="km/h",Editable=false};
    private readonly Label hintBike=Text("",16,Muted);
    private readonly Label physicsInfo=new(){Name="RoadPhysics",HorizontalAlignment=HorizontalAlignment.Right};
    private readonly PanelContainer physicsPanel=new(){MouseFilter=MouseFilterEnum.Ignore};
    private static readonly string[] KitNames=["Route","Montagne","Aéro","Gravel"];

    private void BuildBikeOptions(Container parent)
    {
        var card=Card(parent,"Vélo et aspiration");
        var row=Strip(card);
        foreach(var name in KitNames) bikeKit.AddItem(name);
        row.AddChild(bikeKit);
        row.AddChild(pacer);
        row.AddChild(paceTarget);
        var hint=hintBike;
        hint.AutowrapMode=TextServer.AutowrapMode.WordSmart;
        card.AddChild(hint);
        card.AddChild(Text("En sortie    B   Boire      ·      V   Personnaliser le visage",16,Paper));
        void Configure()
        {
            var kit=(BikeKit)bikeKit.Selected;
            double target=pacer.ButtonPressed ? paceTarget.Value : 0;
            paceTarget.Editable=target>0;
            ShowBikeHint(kit,target);
            controller.Enqueue((ride,_)=>ride.ConfigureBike(kit,target));
        }
        bikeKit.ItemSelected+=_=>Configure();
        pacer.Toggled+=_=>Configure();
        paceTarget.ValueChanged+=_=>Configure();
        Configure();
    }

    private void ShowBikeHint(BikeKit kit,double target)
    {
        hintBike.Text=(kit switch {
                BikeKit.Aero=>"Position profilée sur le roulant.",
                BikeKit.Climbing=>"Vélo allégé pour les ascensions.",
                BikeKit.Gravel=>"Pneus adaptés aux revêtements irréguliers.",
                _=>"Montage polyvalent pour la route."
            })+(target>0 ? "   Allure cible du meneur. Chronos de secteur désactivés." : "   Active le meneur pour rouler dans son sillage.");
    }

    private void BuildPhysicsDisplay(Control stage)
    {
        var glass=Box(new("#06152ade"),12,8);
        glass.BorderWidthRight=3;
        glass.BorderColor=new("#60efff");
        physicsPanel.AddThemeStyleboxOverride("panel",glass);
        Format(physicsInfo,17,Paper,Digits);
        physicsInfo.MouseFilter=MouseFilterEnum.Ignore;
        physicsPanel.AddChild(physicsInfo);
        Place(stage,physicsPanel,LayoutPreset.TopRight,-250,234,230,36);
    }

    private void ShowPhysics(RideView view)
    {
        var p=view.Circuit;
        if(view.HasRide && !bikeKit.Disabled)
        {
            bikeKit.Select((int)p.Kit);
            pacer.SetPressedNoSignal(p.PacerKmh>0);
            if(p.PacerKmh>0) paceTarget.SetValueNoSignal(p.PacerKmh);
            ShowBikeHint(p.Kit,p.PacerKmh);
        }
        pacer.Disabled=bikeKit.Disabled=view.HasRide;
        paceTarget.Editable=!view.HasRide && pacer.ButtonPressed;
        physicsPanel.Visible=view.HasRide && p.Path.HasValue;
        if(!physicsPanel.Visible) return;
        physicsPanel.OffsetTop=immersive ? 339 : 234;
        physicsPanel.OffsetBottom=physicsPanel.OffsetTop+(p.PacerKmh>0 ? 59 : 36);
        var surface=p.Surface() switch {
            RoadSurface.Rough=>"ENROBÉ RUGUEUX",RoadSurface.Cobbles=>"PAVÉS",
            RoadSurface.Gravel=>"GRAVIER",_=>"ASPHALTE"};
        physicsInfo.Text=$"{KitNames[(int)p.Kit].ToUpperInvariant()}   /   {surface}";
        if(p.PacerKmh>0)
            physicsInfo.Text+=$"\n{p.Gap:+0.0;-0.0;0} m    ·    TRAÎNÉE −{100*p.Draft():0} %";
        physicsInfo.AddThemeColorOverride("font_color",p.Draft()>0 ? Lime : new Color("#a3ecff"));
    }
}
