using Godot;

// Rebuild the local, skinned portrait only on edits. Never edit the imported
// mesh or its shared materials, since several avatars may use the same GLB.
internal sealed class RiderPortrait
{
    private static readonly string[] Keys=["jaw","chin","cheeks","nose"];
    private static readonly string[] Captions=["Largeur de la mâchoire","Longueur du menton","Volume des joues","Profil du nez"];
    private readonly float[] values=new float[4];
    private readonly HSlider[] sliders=new HSlider[4];
    private readonly ConfigFile settings=new();
    private readonly string path=System.IO.Path.Combine(TrainingPanel.Folder,"visage.cfg");
    private MeshInstance3D portrait=null!;
    private Mesh source=null!;
    private CanvasLayer? layer;
    private Label status=null!;
    private bool writable;

    public void Bind(MeshInstance3D mesh)
    {
        portrait=mesh;
        source=mesh.Mesh;
        writable=settings.Load(path) is Error.Ok or Error.FileNotFound;
        if(!writable) return;
        for(int i=0;i<values.Length;i++)
        {
            float value=settings.GetValue("visage",Keys[i],0f).AsSingle();
            values[i]=float.IsFinite(value) ? Mathf.Clamp(value,-1,1) : 0;
        }
        Apply();
    }

    private void Apply()
    {
        if(values.All(v=>v==0))
        {
            portrait.Mesh=source;
            return;
        }
        var result=new ArrayMesh();
        for(int surface=0;surface<source.GetSurfaceCount();surface++)
        {
            var data=source.SurfaceGetArrays(surface);
            var material=source.SurfaceGetMaterial(surface);
            if(material.ResourceName=="Portrait / Bronze skin")
            {
                var vertices=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
                for(int i=0;i<vertices.Length;i++)
                {
                    var p=vertices[i];
                    float f=Mathf.SmoothStep(.292f,.359f,-p.Z);
                    float x=Mathf.Abs(p.X);
                    float jaw=Bell(p.Y-1.42f,.055f);
                    float cheek=Bell(p.Y-1.452f,.036f)*Bell(x-.046f,.037f);
                    float nose=Bell(p.Y-1.465f,.028f)*Bell(x,.022f);
                    p.X+=f*p.X*(.128f*jaw*values[0]+.114f*cheek*values[2]);
                    p.Y-=f*.009f*Bell(p.Y-1.389f,.035f)*values[1];
                    p.Z-=f*(.005f*cheek*values[2]+.008f*nose*values[3]);
                    vertices[i]=p;
                }
                data[(int)Mesh.ArrayType.Vertex]=vertices;
            }
            result.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data);
            result.SurfaceSetMaterial(surface,material);
        }
        portrait.Mesh=result;
    }

    private static float Bell(float offset,float radius)
    {
        float a=Mathf.Max(0,1-offset*offset/(radius*radius));
        return a*a;
    }

    internal bool Visible=>layer?.Visible==true;
    internal void Toggle(Node owner)
    {
        if(layer!=null)
        {
            layer.Visible=!layer.Visible;
            if(layer.Visible) sliders[0].GrabFocus();
            return;
        }
        // UI belongs to the main viewport, even if the 3D view is scaled.
        if(owner.GetViewport().GetParent() is not SubViewportContainer view) return;
        var overlay=new CanvasLayer{Name="Visage",Layer=7};
        layer=overlay;
        status=new Label{Text="Aperçu local · V pour fermer"};
        view.AddChild(overlay);
        view.VisibilityChanged+=()=>{if(!view.IsVisibleInTree()) overlay.Hide();};
        var panel=new PanelContainer {Position=new(28,114),CustomMinimumSize=new(295,0)};
        panel.AddThemeStyleboxOverride("panel",RideStyle.Box(new("#071426fc"),6,12,true));
        overlay.AddChild(panel);
        var margin=new MarginContainer();
        panel.AddChild(margin);
        foreach(string side in new[]{"left","right","top","bottom"})
            margin.AddThemeConstantOverride("margin_"+side,14);
        var box=new VBoxContainer();
        margin.AddChild(box);
        var title=new Label{Text="Visage du cycliste",Modulate=new("#64edff")};
        title.AddThemeFontSizeOverride("font_size",21);
        box.AddChild(title);
        for(int i=0;i<sliders.Length;i++)
        {
            int index=i;
            var caption=new Label();
            box.AddChild(caption);
            var slider=new HSlider{MinValue=-100,MaxValue=100,Step=5,Value=values[i]*100,SizeFlagsHorizontal=Control.SizeFlags.ExpandFill};
            sliders[i]=slider;
            box.AddChild(slider);
            void ShowValue()=>caption.Text=$"{Captions[index]}  {slider.Value:+0;-0;0}";
            ShowValue();
            slider.ValueChanged+=v=>{
                values[index]=(float)v*.01f;
                ShowValue();
                Apply();
                status.Text="Aperçu · enregistrer pour conserver";
            };
        }
        var actions=new HBoxContainer();
        box.AddChild(actions);
        var reset=new Button{Text="Neutre"};
        reset.Pressed+=()=>{foreach(var s in sliders) s.Value=0;};
        var save=new Button{Text="Enregistrer"};
        save.Pressed+=Save;
        var close=new Button{Text="Fermer"};
        close.Pressed+=overlay.Hide;
        actions.AddChild(reset);
        actions.AddChild(save);
        actions.AddChild(close);
        box.AddChild(status);
        sliders[0].GrabFocus();
    }

    private void Save()
    {
        for(int i=0;i<values.Length;i++) settings.SetValue("visage",Keys[i],values[i]);
        var folder=DirAccess.MakeDirRecursiveAbsolute(TrainingPanel.Folder);
        status.Text=writable && folder==Error.Ok && settings.Save(path)==Error.Ok ?
            "Visage enregistré sur ce PC" : "Écriture impossible · aperçu seul";
    }
}
