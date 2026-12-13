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
    private MeshInstance3D sleeves=null!;
    private int shoulders,pelvis,neck,head,lumbar,thoracic,cervicalMid,cervicalUpper;
    private readonly int[] blades=new int[2];
    private readonly int[] eyes=new int[2];
    internal ShaderMaterial? Fabric {get;set;}
    private static readonly StringName LeftLeg="left_leg",RightLeg="right_leg",Trunk="trunk";
    public Vector4 MuscleLoad(bool right)=>torso.Leg(right ? 1 : 0);
    public Vector4 RespiratoryLoad()=>torso.Breathing;
    private readonly int[] humerus=new int[2];
    private readonly int[] clavicles=new int[2];
    private readonly RiderKinematics torso=new();
    private readonly Vector3[] wristShift=new Vector3[2];
    private readonly Quaternion[] gripRotation=[Quaternion.Identity,Quaternion.Identity];
    private readonly int[] legs=new int[6];
    private readonly HandPlacement hands=new();
    private readonly int[] arms=new int[6];
    private readonly int[] fingers=new int[2];
    private double leftGrip,rightGrip;
    private float stand;
    public float Effort {get;set;}
    public float Bend {get;set;}
    public bool Pedalling {get;set;}
    internal void LookAhead(Navigation? path,double speed)=>torso.LookAhead(path,speed);

    public override void _Ready()
    {
        var model = GD.Load<PackedScene>("res://rider/peloton.glb").Instantiate<Node3D>();
        AddChild(model);
        rig=(Skeleton3D)model.FindChild("Skeleton3D",true,false);
        sleeves=(MeshInstance3D)model.FindChild("RoadArms",true,false);
        shoulders=rig.FindBone("Shoulders");
        pelvis=rig.FindBone("Pelvis");
        neck=rig.FindBone("Neck");
        head=rig.FindBone("Head");
        lumbar=rig.FindBone("Lumbar");
        thoracic=rig.FindBone("Thoracic");
        cervicalMid=rig.FindBone("CervicalMid");
        cervicalUpper=rig.FindBone("CervicalUpper");
        blades[0]=rig.FindBone("L_Scapula");
        blades[1]=rig.FindBone("R_Scapula");
        eyes[0]=rig.FindBone("L_Eye");
        eyes[1]=rig.FindBone("R_Eye");
        humerus[0]=rig.FindBone("L_UpperArm");
        humerus[1]=rig.FindBone("R_UpperArm");
        clavicles[0]=rig.FindBone("L_Clavicle");
        clavicles[1]=rig.FindBone("R_Clavicle");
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
        // Change from a hood grip to a pronated open palm over the flat wing.
        // Both shapes share topology. Keep the glove and cuff in the same frame.
        float open=high ? Mathf.SmoothStep(0,.40f,t) : 0;
        float wrap=high ? Mathf.SmoothStep(.61f,1,t) : 0;
        sleeves.SetBlendShapeValue(i/3,wrap);
        sleeves.SetBlendShapeValue(i/3+2,open-wrap);
        var rotation=high ? Quaternion.Identity : new Quaternion(Vector3.Up,-side*.15f*t)*new Quaternion(Vector3.Right,.28f*t);
        var palm=pivot.Lerp(grip,t)+arc*clear-rotation*pivot;
        rig.SetBonePoseRotation(arms[i+2],rotation);
        rig.SetBonePosePosition(arms[i+2],palm);

        // The finger follows the brake blade on the drops. The tops use
        // the sculpted shape of each finger, including the opposing thumb.
        var knuckle=new Vector3(side*.211f,.937f,-.530f);
        var bend=high ? Quaternion.Identity : rotation*new Quaternion(Vector3.Right,-.43f*t);
        var fingerScale=high ? Vector3.One : Vector3.One.Lerp(new(.96f,.86f,.76f),t);
        int finger=fingers[i/3];
        rig.SetBonePoseScale(finger,fingerScale);
        rig.SetBonePoseRotation(finger,bend);
        rig.SetBonePosePosition(finger,palm+rotation*knuckle-bend*(knuckle*fingerScale));
        var shift=palm+rotation*wrist-wrist;
        gripRotation[i/3]=rotation;
        wristShift[i/3]=shift;
    }

    private void PlaceBone(int bone,Transform3D transform,Vector3 bind=default)
    {
        rig.SetBonePosePosition(bone,transform*bind);
        rig.SetBonePoseRotation(bone,transform.Basis.GetRotationQuaternion());
    }

    public void Animate(double phase,double standing,double aerodynamic,double delta)
    {
        // The procedural pose supplies all leg and spine tracks itself.
        _phase=phase;
        torso.Advance(phase,standing,aerodynamic,delta,Effort,Bend,Pedalling,(float)leftGrip,(float)rightGrip);
        stand=torso.Stand;
        Fabric?.SetShaderParameter(LeftLeg,torso.Leg(0));
        Fabric?.SetShaderParameter(RightLeg,torso.Leg(1));
        Fabric?.SetShaderParameter(Trunk,torso.Breathing);
        PlaceBone(pelvis,torso.Pelvis);
        PlaceBone(lumbar,torso.Lumbar);
        PlaceBone(thoracic,torso.Thoracic);
        PlaceBone(shoulders,torso.Chest,Vector3.Up);
        PlaceBone(neck,torso.Neck);
        PlaceBone(cervicalMid,torso.CervicalMid);
        PlaceBone(cervicalUpper,torso.CervicalUpper);
        PlaceBone(head,torso.Head);
        for(int j=0;j<6;j+=3)
        {
            int side=j==0 ? -1 : 1;
            PlaceBone(blades[j/3],torso.Blade(j/3));
            PlaceBone(eyes[j/3],torso.Eye(side));
            var (clavicle,arm,forearm)=torso.Arm(side,wristShift[j/3]);
            PlaceBone(clavicles[j/3],clavicle);
            PlaceBone(humerus[j/3],arm);
            PlaceBone(arms[j],forearm);
            // Blend the gauntlet into the forearm about the wrist joint.
            // The hand remains fixed to the bar while the elbow can flex.
            var wrist=new Vector3(side*.201f,.953f,-.451f);
            var cuff=gripRotation[j/3].Slerp(forearm.Basis.GetRotationQuaternion(),.70f);
            rig.SetBonePoseRotation(arms[j+1],cuff);
            rig.SetBonePosePosition(arms[j+1],wrist+wristShift[j/3]-cuff*wrist);
            var hip=torso.Pelvis*new Vector3(side*.105f,1.005f,.148f);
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
            // A lateral hip shift makes a sagittal-plane solve insufficient.
            // Align each rigid segment in 3D before applying the common twist.
            var thigh=new Quaternion(new Vector3(0,-.8f,-.6f),(knee-hip).Normalized());
            var shin=new Quaternion(new Vector3(0,-.95f,Mathf.Sqrt(1-.95f*.95f)),(ankle-knee).Normalized());
            var twist=new Quaternion(axis.Normalized(),side*(.018f+.025f*stand)*(.5f+.5f*side*(float)Math.Cos(phase)));
            rig.SetBonePoseRotation(legs[j],twist*thigh);
            rig.SetBonePoseRotation(legs[j+1],thigh.Inverse()*shin);
            rig.SetBonePoseRotation(legs[j+2],shin.Inverse()*twist.Inverse()*new Quaternion(Vector3.Right,pitch+.045f));
        }
    }

    public void SetFirstPerson(bool enabled)
    {
        _firstPerson = enabled;
        foreach (var mesh in _body)
            mesh.Visible = !enabled;
    }
}
