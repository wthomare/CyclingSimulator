using System;
using System.Linq;
using Godot;
using CyclingSimulator.Core;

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
    private readonly HandPlacement hands=new();
    private readonly int[] arms=new int[6];
    private readonly int[] fingers=new int[2];
    private double leftGrip,rightGrip;
    private float stand,aero,breath,load;
    internal float Effort {get;set;}
    internal float Bend {get;set;}
    internal bool Pedalling {get;set;}
    private float stroke;

    public override void _Ready()
    {
        var model = GD.Load<PackedScene>("res://rider/peloton.glb").Instantiate<Node3D>();
        AddChild(model);
        rig=(Skeleton3D)model.FindChild("Skeleton3D",true,false);
        shoulders=rig.FindBone("Shoulders");
        pelvis=rig.FindBone("Pelvis");
        string[] names=["L_Thigh","L_Shin","L_Foot","R_Thigh","R_Shin","R_Foot"];
        for(int i=0;i<legs.Length;i++) legs[i]=rig.FindBone(names[i]);
        string[] anchors=["L_Elbow","L_Cuff","L_Palm","R_Elbow","R_Cuff","R_Palm"];
        for(int i=0;i<arms.Length;i++) arms[i]=rig.FindBone(anchors[i]);
        fingers[0]=rig.FindBone("L_Index");
        fingers[1]=rig.FindBone("R_Index");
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

    public void FollowBars(double grade,double speed,bool riding,bool standing,double delta)
    {
        hands.Advance(grade,speed,riding,standing,delta);
        if(leftGrip!=hands.Left) Reach(0,-1,(float)(leftGrip=hands.Left));
        if(rightGrip!=hands.Right) Reach(3,1,(float)(rightGrip=hands.Right));
    }

    private void Reach(int i,int side,float travel)
    {
        // Joint transforms are relative to the original hood grip. Lift over
        // the hoods for the tops and pass outside the brake lever for the drops.
        float progress=Mathf.Abs(travel);
        float t=progress*progress*(3-2*progress);
        float arc=4*t*(1-t);
        bool high=travel>0;
        var clear=high ? new Vector3(0,.088f,.024f) : new Vector3(side*.068f,.011f,.040f);
        var wrist=new Vector3(side*.201f,.953f,-.451f);
        var pivot=new Vector3(side*.194f,.915f,-.505f);
        var grip=high ? new Vector3(side*.113f,.902f,-.445f) : new Vector3(side*.201f,.814f,-.484f);
        var yaw=new Quaternion(Vector3.Up,side*(high ? 1.38f : -.15f)*t);
        var rotation=yaw*new Quaternion(Vector3.Right,(high ? .03f : .28f)*t);
        var scale=high ? new Vector3(1+.16f*t,1,1) : Vector3.One;
        var palm=pivot.Lerp(grip,t)+arc*clear-rotation*(pivot*scale);
        rig.SetBonePoseScale(arms[i+2],scale);
        rig.SetBonePoseRotation(arms[i+2],rotation);
        rig.SetBonePosePosition(arms[i+2],palm);

        // Curl the index independently so that it follows the brake blade
        // in the drops and wraps around the wing on the tops.
        var knuckle=new Vector3(side*.211f,.937f,-.530f);
        var bend=rotation*new Quaternion(Vector3.Right,(high ? -.52f : -.43f)*t);
        var fingerScale=scale.Lerp(new(.96f,.86f,.76f),t);
        int finger=fingers[i/3];
        rig.SetBonePoseScale(finger,fingerScale);
        rig.SetBonePoseRotation(finger,bend);
        rig.SetBonePosePosition(finger,palm+rotation*(knuckle*scale)-bend*(knuckle*fingerScale));
        var shift=high ? new Vector3(-side*.087f,-.015f,.054f)*t+arc*clear :
            palm+rotation*wrist-wrist;
        var turn=high ? new Quaternion(Vector3.Up,side*.20f*t) : rotation;
        rig.SetBonePoseRotation(arms[i+1],turn);
        rig.SetBonePosePosition(arms[i+1],shift+wrist-turn*wrist);
        // Flex the elbow behind the wrist as the reach shortens. The
        // shoulder retains the independent breathing and steering motion.
        var elbow=shift*.52f+new Vector3(side*.015f,.005f,.053f)*(high ? t : arc);
        rig.SetBonePosePosition(arms[i],elbow);
    }

    public void Animate(double phase,double standing,double aerodynamic,double delta)
    {
        float step=(float)delta*.88f;
        float next=Mathf.MoveToward(stand,Mathf.Clamp((float)standing,0,1),step);
        float tuck=Mathf.MoveToward(aero,Mathf.Clamp((float)aerodynamic,0,1),step);
        // Respiration decays slowly after a surge, independently of crank speed.
        float dt=Math.Min(.1f,(float)delta);
        load=Mathf.Lerp(load,Effort,1-Mathf.Exp(-dt*(Effort>load ? 1.5f : .38f)));
        breath=(breath+dt*Mathf.Tau*(.235f+.43f*load))%Mathf.Tau;
        float inhale=Mathf.Sin(breath);
        stroke=Mathf.MoveToward(stroke,Pedalling ? 1 : 0,dt*4);
        float drive=Mathf.Sin((float)phase)*stroke;
        stand=next;
        aero=tuck;
        Pedal(phase);
        // The shoulder transform bends the torso independently of the grip.
        var shift=new Vector3(0,.069f-.007f*drive*drive,-.104f+.012f*drive*drive)*stand;
        rig.SetBonePosePosition(pelvis,shift);
        // Upper body counterbalances the bike. Transfer weight on each downstroke
        // and absorb the second harmonic at the elbows while the hands stay fixed.
        float push=load*drive;
        float dip=push*drive;
        var ribs=new Vector3(.30f*Bend+.014f*stand*drive+.008f*push,
            inhale*(.003f+.008f*load)-dip*(.006f+.013f*stand),
            -.004f*load*inhale-.017f*dip);
        rig.SetBonePosePosition(shoulders,Vector3.Up+shift+ribs);
        rig.SetBonePoseScale(shoulders,new(1+.012f*load*inhale,1,1));
        var roll=.022f*(1+1.6f*stand+load)*drive-.86f*Bend;
        rig.SetBonePoseRotation(shoulders,new Quaternion(Vector3.Right,.15f*stand-.235f*aero+.011f*load*inhale)*
            new Quaternion(Vector3.Up,(.015f+.043f*stand)*drive+.022f*push+Bend)*new Quaternion(Vector3.Back,roll));
        for(int j=0;j<6;j+=3)
        {
            int side=j==0 ? -1 : 1;
            var hip=new Vector3(side*.105f,1.005f,.148f)+shift;
            rig.SetBonePosePosition(legs[j],hip);
            // Add a small lateral knee excursion around the hip–ankle axis.
            // Undo it at the shoe to keep the cleat fixed on the pedal.
            const float crankLength = .1725f;
            var pedal=new Vector3(side*.105f,.31f+side*crankLength*(float)Math.Cos(phase),-side*crankLength*(float)Math.Sin(phase));
            float pitch=side*.095f*(float)Math.Sin(phase)-.045f-.32f*stand;
            var ankle=pedal+new Vector3(0,.077f,.105f).Rotated(Vector3.Right,pitch);
            var axis=ankle-hip;
            float bend=Mathf.Sqrt(Mathf.Max(0,.417f*.417f-axis.LengthSquared()*.25f));
            var knee=hip+axis*.5f+new Vector3(0,-axis.Z,axis.Y).Normalized()*bend;
            static float Angle(Vector3 v)=>Mathf.Atan2(-v.Z,-v.Y);
            float thigh=Angle(knee-hip)-Mathf.Asin(.6f);
            float shin=Angle(ankle-knee)+Mathf.Acos(.95f);
            var twist=new Quaternion(axis.Normalized(),side*(.018f+.025f*stand)*(.5f+.5f*side*(float)Math.Cos(phase)));
            rig.SetBonePoseRotation(legs[j],twist*new Quaternion(Vector3.Right,thigh));
            rig.SetBonePoseRotation(legs[j+1],new Quaternion(Vector3.Right,shin-thigh));
            rig.SetBonePoseRotation(legs[j+2],new Quaternion(Vector3.Right,-shin)*twist.Inverse()*new Quaternion(Vector3.Right,pitch+.045f));
        }
    }

    public void SetFirstPerson(bool enabled)
    {
        _firstPerson = enabled;
        foreach (var mesh in _body)
            mesh.Visible = !enabled;
    }
}
