using Godot;

internal static class RideStyle
{
    internal static readonly Color Ink = new("#11151c"), Panel = new("#1b2029"), Edge = new("#343b46"),
        Paper = new("#f0f2ec"), Muted = new("#b1bbc5"), Lime = new("#d9f36b"), Coral = new("#ffa69a");
    internal static Font Display => GD.Load<Font>("res://fonts/BarlowCondensed-BoldItalic.ttf");
    internal static Font Digits => GD.Load<Font>("res://fonts/BarlowCondensed-SemiBold.ttf");

    internal static StyleBoxFlat Box(Color fill, int pad = 12, int radius = 5, bool border = false)
    {
        var box=new StyleBoxFlat { BgColor=fill, BorderColor=Edge,
            ContentMarginLeft=pad,ContentMarginRight=pad,ContentMarginTop=pad/2f,ContentMarginBottom=pad/2f };
        box.SetCornerRadiusAll(radius);
        if (border) box.SetBorderWidthAll(1);
        return box;
    }
    internal static Theme Create()
    {
        var theme=new Theme {DefaultFont=GD.Load<Font>("res://fonts/Barlow-Medium.ttf"), DefaultFontSize=17};
        var focus=Box(Colors.Transparent,0);
        focus.SetBorderWidthAll(2); focus.BorderColor=Lime;
        foreach (var type in new[]{"Button","OptionButton","LineEdit","PopupMenu"})
        {
            theme.SetStylebox("normal",type,Box(new("#2a3039"),14,5,true));
            theme.SetStylebox("hover",type,Box(new("#39414b"),14));
            theme.SetStylebox("pressed",type,Box(new("#424c54"),14));
            theme.SetStylebox("disabled",type,Box(new("#232831"),14));
            theme.SetStylebox("focus",type,focus);
            theme.SetColor("font_color",type,Paper);
            theme.SetColor("font_disabled_color",type,new("#90979f"));
        }
        theme.SetStylebox("panel","PopupMenu",Box(Panel,12,5,true));
        theme.SetColor("font_color","Label",Paper);
        theme.SetConstant("separation","VBoxContainer",10);
        theme.SetConstant("separation","HBoxContainer",10);
        return theme;
    }
    internal static Label Text(string text,int size,Color color, Font? font=null)
    {
        var label=new Label {Text=text, MouseFilter=Control.MouseFilterEnum.Ignore};
        Format(label,size,color,font);
        return label;
    }
    internal static void Format(Label label,int size,Color color,Font? font=null)
    {
        label.AddThemeFontSizeOverride("font_size",size);
        label.AddThemeColorOverride("font_color",color);
        if(font!=null) label.AddThemeFontOverride("font",font);
    }
    internal static void Accent(Button button)
    {
        button.AddThemeStyleboxOverride("normal",Box(Lime,22));
        button.AddThemeStyleboxOverride("hover",Box(new("#eafa9b"),22));
        button.AddThemeStyleboxOverride("pressed",Box(new("#b4ce50"),22));
        foreach(var state in new[]{"font_color","font_hover_color","font_pressed_color","font_focus_color"})
            button.AddThemeColorOverride(state,Ink);
    }
    internal static VBoxContainer Card(Container parent,string title)
    {
        var panel=new PanelContainer();
        panel.AddThemeStyleboxOverride("panel",Box(Panel,22,8,true));
        parent.AddChild(panel);
        var col=new VBoxContainer();
        panel.AddChild(col);
        if(title.Length>0) col.AddChild(Text(title,19,Paper,Digits));
        return col;
    }
    internal static Control Spacer() => new() { SizeFlagsHorizontal=Control.SizeFlags.ExpandFill, MouseFilter=Control.MouseFilterEnum.Ignore };
}
