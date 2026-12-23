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
    private AnatomyMesh? anatomy;
    private int view;
    public Vector3 FibreState(int index)
    {
        var f=body.Dynamics.Fibres[index];
        return new(f.Start.DistanceTo(f.End),f.Radius,f.Tension);
    }

    public void CycleAnatomy()
    {
        view=(view+1)%3;
        anatomy??=new(this);
        SetFirstPerson(_firstPerson);
    }
    private double _phase;
    private Skeleton3D rig=null!;
    private BodyRig tree=null!;
    private MeshInstance3D sleeves=null!;
    private int shoulders,pelvis,neck,head,lumbar,thoracic,cervicalMid,cervicalUpper;
    private readonly int[] blades=new int[2];
    private readonly int[] eyes=new int[2];
    internal ShaderMaterial? Fabric {get;set;}
    internal Vector4 Expression=>torso.Expression;
    internal Vector4 Secondary=>torso.Secondary;
    private static readonly StringName LeftLeg="left_leg",RightLeg="right_leg",Trunk="trunk";
    public Vector4 MuscleLoad(bool right)=>torso.Leg(right ? 1 : 0);
    public Vector4 RespiratoryLoad()=>torso.Breathing;
    private readonly int[] hinges=new int[2];
    private readonly int[] humerus=new int[2];
    private readonly int[] glutes=new int[2];
    private readonly int[] deltoids=new int[2];
    private readonly int[] clavicles=new int[2];
    private RiderBiomechanics body=new();
    private RiderKinematics torso=>body.Torso;
    private readonly RiderBottle bottle=new();
    private readonly RiderPortrait face=new();
    private static readonly StringName Airflow="airflow";
    private float airSpeed,airPhase;
    public float Fatigue=>torso.Fatigue;
    public bool Drinking=>body.Support.Drinking;
    public bool DrinkQueued=>body.Support.Pending;
    internal float Stand=>torso.Stand;
    public float StandingAmount=>Stand;
    internal void Express(CyclingSimulator.Core.RideExpression motion)
    {
        torso.Surge=(float)motion.Surge;
        torso.Sprint=(float)motion.Sprint;
        torso.Impact=(float)motion.Impact;
        torso.Stretch=Drinking ? 0 : (float)motion.Stretch;
    }
    internal void ResetEffort(){ body.Dispose(); body=new RiderBiomechanics(); }
    public override void _ExitTree()=>body.Dispose();
    public float Roll=>body.Bank;
    internal float Bank(float target){ body.BankTarget=target; return body.Bank; }
    public void RequestDrink()=>body.Support.Request();

    internal bool EditingFace=>face.Visible;
    internal Transform3D HeadPose=>torso.Head;
    public void EditFace()=>face.Toggle(this);
    private readonly int[] legs=new int[6];
    private readonly int[] arms=new int[6];
    private readonly int[] fingers=new int[2];
    public float Effort {get;set;}
    internal void Drive(double watts,double kg)
    {
        Effort=double.IsFinite(watts) ? (float)Math.Clamp(watts/400,0,7.5) : 0;
        torso.RiderMass=double.IsFinite(kg) ? (float)Math.Clamp(kg,25,300) : 75;
    }
    public float Bend {get;set;}
    public bool Pedalling {get;set;}
    internal void LookAhead(Navigation? path,double speed)=>torso.LookAhead(path,speed);

    public override void _Ready()
    {
        var model = GD.Load<PackedScene>("res://rider/peloton.glb").Instantiate<Node3D>();
        AddChild(model);
        rig=(Skeleton3D)model.FindChild("Skeleton3D",true,false);
        sleeves=(MeshInstance3D)model.FindChild("RoadArms",true,false);
        for(int i=0;i<2;i++) hinges[i]=rig.AddBone(i==0 ? "L_Hinge" : "R_Hinge");
        GloveMotion.Attach(sleeves,rig,hinges);
        shoulders=rig.FindBone("Shoulders");
        pelvis=rig.FindBone("Pelvis");
        neck=rig.FindBone("Neck");
        head=rig.FindBone("Head");
        lumbar=rig.FindBone("Lumbar");
        thoracic=rig.FindBone("Thoracic");
        cervicalMid=rig.FindBone("CervicalMid");
        cervicalUpper=rig.FindBone("CervicalUpper");
        glutes[0]=rig.FindBone("L_Glute");
        glutes[1]=rig.FindBone("R_Glute");
        deltoids[0]=rig.FindBone("L_Deltoid");
        deltoids[1]=rig.FindBone("R_Deltoid");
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
        tree=new(rig);
        SetFirstPerson(_firstPerson);
        bottle.Mount(this);
        face.Bind(_body[2]);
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
        airSpeed=riding ? Mathf.Clamp((float)speed,0,30) : 0;
        bool rest=torso.Stretch>.18f && !standing && Math.Abs(grade)<1 && !Drinking && !DrinkQueued;
        body.Support.Observe(rest ? 2.1 : grade,speed,riding,standing,Bend,Effort,!_firstPerson,delta);
    }

    private void PlaceBone(int bone,Transform3D transform,Vector3 bind=default)
    {
        tree.Set(bone,transform,bind);
    }

    public void Animate(double phase,double standing,double aerodynamic,double delta)
    {
        // The procedural pose supplies all leg and spine tracks itself.
        _phase=phase;
        float dt=(float)Math.Clamp(delta,0,.1);
        body.Advance(new(phase,standing,aerodynamic,Effort,Bend,Pedalling,delta));
        bottle.Apply(body.Bottle);
        if(view!=0 && !_firstPerson) anatomy?.Update(body,view==2);
        airPhase=(airPhase+dt*(6+1.6f*airSpeed))%(Mathf.Tau*25);
        Fabric?.SetShaderParameter(Airflow,new Vector2(Mathf.SmoothStep(2,17,airSpeed),airPhase));
        Fabric?.SetShaderParameter(LeftLeg,torso.Leg(0));
        Fabric?.SetShaderParameter(RightLeg,torso.Leg(1));
        Fabric?.SetShaderParameter(Trunk,torso.Breathing);
        Fabric?.SetShaderParameter("left_arm",body.Dynamics.ArmLoad(0));
        Fabric?.SetShaderParameter("right_arm",body.Dynamics.ArmLoad(1));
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
            PlaceBone(eyes[j/3],torso.Eye(side));
            int index=j/3;
            var arm=body.Arm(index);
            var hand=arm.Hand;
            PlaceBone(clavicles[index],arm.Clavicle);
            PlaceBone(blades[index],arm.Scapula);
            PlaceBone(deltoids[index],arm.Deltoid);
            PlaceBone(hinges[index],arm.Hinge);
            PlaceBone(humerus[index],arm.Upper);
            PlaceBone(arms[j],arm.Forearm);
            PlaceBone(arms[j+1],arm.Cuff);
            PlaceBone(arms[j+2],hand.Palm);
            rig.SetBonePoseScale(fingers[index],hand.FingerScale);
            PlaceBone(fingers[index],hand.Index);
            sleeves.SetBlendShapeValue(index,hand.Wrap);
            sleeves.SetBlendShapeValue(index+2,hand.Open);
            GloveMotion.Flex(sleeves,index,hand,body.Support.Reach,body.Dynamics);
            var leg=body.Leg(index);
            // The broad proximal fibres follow the pelvis while the distal
            // attachment turns with the femur. Compression lifts the fabric.
            var pivot=new Vector3(.105f*side,1.005f,.148f);
            var fibres=torso.Pelvis.Basis.Slerp(new Basis(leg.Thigh),.19f+.05f*torso.Stand);
            var lift=torso.Pelvis.Basis*new Vector3(side*.003f,.009f,-.004f)*torso.Leg(index).Y;
            PlaceBone(glutes[index],new Transform3D(fibres,leg.Hip+lift-fibres*pivot));
            PlaceBone(legs[j],new Transform3D(new Basis(leg.Thigh),leg.Hip));
            rig.SetBonePoseRotation(legs[j+1],leg.Shin);
            rig.SetBonePoseRotation(legs[j+2],leg.Shoe);
        }
    }

    public void SetFirstPerson(bool enabled)
    {
        _firstPerson = enabled;
        foreach (var mesh in _body)
            mesh.Visible = !enabled && view==0;
        sleeves.Visible=enabled || view==0;
        anatomy?.Show(!enabled && view!=0);
    }
}
