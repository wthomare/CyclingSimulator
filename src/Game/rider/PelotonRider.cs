using System;
using System.Linq;
using Godot;

/// <summary>Visual road cyclist fitted to the metre-scale contact points of the bicycle.</summary>
public partial class PelotonRider : Node3D
{
    private AnimationPlayer? _pedalling;
    private MeshInstance3D[] _body = Array.Empty<MeshInstance3D>();
    private bool _firstPerson;
    private double _phase;
    private Skeleton3D rig=null!;
    private int shoulders,pelvis;
    private readonly int[] legs=new int[6];
    private float stand,aero;

    public override void _Ready()
    {
        var model = GD.Load<PackedScene>("res://rider/peloton.glb").Instantiate<Node3D>();
        AddChild(model);
        rig=(Skeleton3D)model.FindChild("Skeleton3D",true,false);
        shoulders=rig.FindBone("Shoulders");
        pelvis=rig.FindBone("Pelvis");
        string[] names=["L_Thigh","L_Shin","L_Foot","R_Thigh","R_Shin","R_Foot"];
        for(int i=0;i<legs.Length;i++) legs[i]=rig.FindBone(names[i]);
        _body = new[] { "RoadUpper", "RoadLower", "Portrait", "Eyes", "Eyewear" }
            .Select(name => model.FindChild(name, true, false) as MeshInstance3D
                ?? throw new InvalidOperationException($"Maillage cycliste absent : {name}."))
            .ToArray();
        SetFirstPerson(_firstPerson);
        _pedalling = model.FindChild("AnimationPlayer", true, false) as AnimationPlayer
            ?? throw new InvalidOperationException("AnimationPlayer absent du modèle cycliste.");
        _pedalling.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        _pedalling.Play("Pedalling");
        Pedal(_phase);
    }

    /// <summary>Drives the authored cycle. Phase zero places the right pedal at the top.</summary>
    public void Pedal(double radians)
    {
        _phase = radians;
        double turns = radians / Math.Tau;
        _pedalling?.Seek(turns - Math.Floor(turns), update: true);
    }

    public void Animate(double phase,double standing,double aerodynamic,double delta)
    {
        float step=(float)delta*.88f;
        float next=Mathf.MoveToward(stand,Mathf.Clamp((float)standing,0,1),step);
        float tuck=Mathf.MoveToward(aero,Mathf.Clamp((float)aerodynamic,0,1),step);
        if(phase==_phase && next==stand && tuck==aero) return;
        stand=next;
        aero=tuck;
        Pedal(phase);
        // Keep the gloves on the independent hood anchor. The shoulder transform
        // bends the torso around the pelvis, with weighted elbows in the skin.
        var shift=new Vector3(0,.069f,-.104f)*stand;
        rig.SetBonePosePosition(pelvis,shift);
        rig.SetBonePosePosition(shoulders,Vector3.Up+shift);
        var roll=.022f*(1+1.6f*stand)*Mathf.Sin((float)phase);
        rig.SetBonePoseRotation(shoulders,new Quaternion(Vector3.Right,.15f*stand-.235f*aero)*new Quaternion(Vector3.Back,roll));
        for(int j=0;j<6;j+=3)
        {
            int side=j==0 ? -1 : 1;
            var hip=new Vector3(side*.105f,1.005f,.148f)+shift;
            rig.SetBonePosePosition(legs[j],hip);
            if(stand==0) continue;
            var pedal=new Vector3(side*.105f,.31f+side*.17f*(float)Math.Cos(phase),-side*.17f*(float)Math.Sin(phase));
            float pitch=side*.095f*(float)Math.Sin(phase)-.045f-.32f*stand;
            var ankle=pedal+new Vector3(0,.077f,.105f).Rotated(Vector3.Right,pitch);
            var axis=ankle-hip;
            float bend=Mathf.Sqrt(Mathf.Max(0,.417f*.417f-axis.LengthSquared()*.25f));
            var knee=hip+axis*.5f+new Vector3(0,-axis.Z,axis.Y).Normalized()*bend;
            static float Angle(Vector3 v)=>Mathf.Atan2(-v.Z,-v.Y);
            float thigh=Angle(knee-hip)-Mathf.Asin(.6f);
            float shin=Angle(ankle-knee)+Mathf.Acos(.95f);
            rig.SetBonePoseRotation(legs[j],new Quaternion(Vector3.Right,thigh));
            rig.SetBonePoseRotation(legs[j+1],new Quaternion(Vector3.Right,shin-thigh));
            rig.SetBonePoseRotation(legs[j+2],new Quaternion(Vector3.Right,pitch+.045f-shin));
        }
    }

    public void SetFirstPerson(bool enabled)
    {
        _firstPerson = enabled;
        foreach (var mesh in _body)
            mesh.Visible = !enabled;
    }
}
