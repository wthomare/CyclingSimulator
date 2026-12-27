using Godot;

internal partial class NightStructures
{
    private readonly List<(Transform3D Pose,Color Tint)> windows=[],projections=[];
    private QuadMesh? windowMesh,displayMesh;

    private void FlushDisplays(Vector3 origin)
    {
        void Draw(List<(Transform3D Pose,Color Tint)> list,ref QuadMesh? mesh,string shader,int reach)
        {
            if(list.Count==0) return;
            mesh ??=new QuadMesh { Material=new ShaderMaterial{Shader=GD.Load<Shader>($"res://neopolis/{shader}.gdshader")} };
            pieces.AddRange(list);
            list.Clear();
            Flush(origin,mesh,reach);
        }
        Draw(windows,ref windowMesh,"workshop",122);
        Draw(projections,ref displayMesh,"projection",116);
    }

    private void Beacon(Transform3D frame,int side,bool east,int block)
    {
        var baseFrame=frame.TranslatedLocal(new(side*8.15f,0,0));
        Color hue=east ? new(.88f,.076f,.26f) : new(.042f,.63f,.99f);
        Panel(baseFrame,new(0,-5.7f,0),new(2.33f,14.8f,1.31f),Carbon);
        Panel(baseFrame,new(0,2.72f,0),new(4.66f,.55f,1.66f),Carbon);
        Panel(baseFrame,new(0,3.05f,0),new(4.65f,.14f,1.58f),hue);
        var sign=baseFrame.TranslatedLocal(new(0,2.12f,0));
        Panel(sign,Vector3.Zero,new(4.53f,.91f,.44f),Carbon);
        string label=east ? block%2==0 ? "O N D E" : "N A C R E" : block%2==0 ? "A X E" : "O R B I T E";
        Caption(sign,label,.011f);
        var pose=baseFrame.TranslatedLocal(new(0,5.72f,0));
        projections.Add((new(pose.Basis.ScaledLocal(new(6.34f,6.34f,1)),pose.Origin),hue));
        Flush(baseFrame.Origin,range:178);
        FlushDisplays(baseFrame.Origin);
    }

    private void Projector(Transform3D frame,int side,bool east,bool indoor)
    {
        float y=indoor ? 4.65f : 5.17f;
        var hub=frame.TranslatedLocal(new(side*5.31f,y,-1.7f));
        Color hue=east ? new(.96f,.108f,.34f) : new(.06f,.76f,.91f);
        Panel(hub,new(0,-1.19f,0),new(2.07f,.18f,.72f),Carbon);
        Panel(hub,new(0,-1.07f,0),new(1.87f,.07f,.57f),hue);
        projections.Add((new(hub.Basis.ScaledLocal(new(3.14f,3.03f,1)),hub.Origin),hue));
    }
}
