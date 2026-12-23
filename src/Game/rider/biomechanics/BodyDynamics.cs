using Godot;

// Normalized fibre tension. Rest lengths and motor gains are tuned to this
// mesh, not physiological measurements. Passive tension resists stretching.
internal struct Muscle
{
    internal Vector3 Start,End;
    internal float Radius,Activation,Tension;
    private float previous;
    internal void Update(Vector3 a,Vector3 b,float rest,float radius,float drive,float dt)
    {
        Start=a; End=b;
        float length=a.DistanceTo(b);
        float rate=previous>0 && dt>0 ? (length-previous)/(dt*rest) : 0;
        previous=length;
        Activation=Mathf.Lerp(Activation,Mathf.Clamp(drive,0,1),
            1-Mathf.Exp(-dt*(drive>Activation ? 27 : 13)));
        float strain=length/rest-1;
        float active=Activation*Mathf.Exp(-3*strain*strain)*Mathf.Clamp(1+.085f*rate,.55f,1.3f);
        float passive=Mathf.Max(0,strain-.12f);
        Tension=Mathf.Clamp(active+4*passive*passive,0,1);
        Radius=radius*Mathf.Clamp(Mathf.Sqrt(rest/Mathf.Max(length,.01f)),.8f,1.2f)*(1+.12f*Tension);
    }
}

internal sealed class BodyDynamics
{
    internal readonly Muscle[] Fibres=new Muscle[42];
    internal Vector3 Balance {get;private set;}
    internal Vector3 Centre {get;private set;}
    internal Vector4 ArmLoad(int side)
    {
        int i=side*16;
        return new(Fibres[i].Tension,Fibres[i+1].Tension,Fibres[i+2].Tension,Fibres[i+3].Tension);
    }

    // Both arms and both legs close onto the same torso. Recalculate load
    // and muscle lengths after contact projection; react on the next substep.
    internal void Solve(RiderBiomechanics rider,float dt)
    {
        var t=rider.Torso;
        var support=rider.Support;
        var pelvis=t.Pelvis*new Vector3(0,1.005f,.148f);
        var neck=t.Chest*new Vector3(0,1.346f,-.224f);
        var chest=t.Thoracic*new Vector3(0,1.215f,-.085f);
        var head=t.Head*new Vector3(0,1.45f,-.26f);
        var centre=.44f*chest+.08f*head+.08f*pelvis;
        float restoring=0;
        for(int i=0;i<2;i++)
        {
            int s=i*2-1;
            var arm=rider.Arm(i);
            var leg=rider.Leg(i);
            var shoulder=arm.Hinge*new Vector3(s*.18f,1.306f,-.239f);
            var elbow=arm.Hinge*new Vector3(s*.218f,1.055f,-.182f);
            var wrist=arm.Hand.Palm*RiderLimbs.Wrist(s);
            var hip=leg.Hip;
            var knee=leg.Knee;
            var ankle=leg.Ankle;
            var foot=leg.Pedal;
            centre+=.03f*shoulder.Lerp(elbow,.62f)+.02f*elbow.Lerp(wrist,.6f)
                +.10f*hip.Lerp(knee,.44f)+.04f*knee.Lerp(ankle,.46f)+.01f*foot;
            var back=t.Chest*new Vector3(s*.08f,1.27f,-.105f);
            var front=t.Chest*new Vector3(s*.04f,1.21f,-.207f);
            var sacrum=t.Pelvis*new Vector3(s*.06f,1.01f,.195f);
            var biceps=arm.Hinge.Basis*new Vector3(0,0,-.031f);
            var lateral=arm.Hinge.Basis*Vector3.Right*s;
            var thigh=leg.Thigh.Normalized()*new Vector3(0,.031f,-.043f);
            var shin=(leg.Thigh*leg.Shin).Normalized()*new Vector3(0,-.012f,-.035f);
            var load=t.Leg(i);
            float brace=i==0 ? support.LeftLoad : support.RightLoad;
            float hold=i==1 ? support.Reach : 0;
            float bend=(elbow-shoulder).AngleTo(wrist-elbow)/Mathf.Pi;
            float effort=Mathf.Clamp((shoulder-wrist).Slide(Vector3.Up).Length()*2,0,1);
            int k=i*16;
            void Add(Vector3 a,Vector3 b,float length,float width,float drive)=>
                Fibres[k++].Update(a,b,length,width,drive,dt);
            Add(neck.Lerp(shoulder,.77f)+Vector3.Up*.03f,shoulder.Lerp(elbow,.54f)+lateral*.033f,.16f,.034f,.19f+hold*effort+.2f*brace);
            Add(shoulder+.9f*biceps,elbow.Lerp(wrist,.12f)+biceps,.25f,.024f,.11f+hold*bend+.18f*brace);
            Add(shoulder-biceps,elbow-biceps,.26f,.024f,.08f+.56f*brace+hold*(1-bend)*.3f);
            Add(elbow.Lerp(wrist,.08f)+lateral*.018f,wrist,.26f,.024f,.18f+.36f*hold+.27f*brace);
            Add(front,shoulder.Lerp(elbow,.27f)+biceps,.16f,.035f,.25f+.52f*brace);
            Add(back,shoulder,.18f,.03f,.25f+.38f*hold);
            Add(sacrum,back,.39f,.033f,.19f+.42f*brace+.32f*t.ReachDown);
            Add(hip,front,.39f,.031f,.17f+.3f*brace);
            Add(hip+thigh,knee+thigh,.42f,.047f,load.X);
            Add(sacrum,hip.Lerp(knee,.27f)-thigh,.16f,.053f,load.Y);
            Add(hip-thigh,knee-thigh,.42f,.041f,load.Z);
            Add(knee-shin,ankle-shin,.42f,.034f,load.W);
            Add(knee+shin,ankle.Lerp(foot,.4f),.42f,.018f,.16f+.33f*(1-load.W));
            Add(hip.Lerp(knee,.12f)+Vector3.Right*s*.047f,knee,.37f,.031f,load.X);
            Add(neck,head+Vector3.Right*s*.047f,.13f,.016f,.17f+.35f*t.ReachDown);
            Add(elbow-biceps*.57f,wrist,.28f,.017f,.17f+.3f*hold);
            // Four flexor bundles and the opposing thumb on each hand.
            // Their distal tendons run through the wrist to the pads.
            for(int d=0;d<5;d++)
            {
                var point=HandAnatomy.Joint(arm.Hand,s,d,0,hold);
                var pad=HandAnatomy.Joint(arm.Hand,s,d,3,hold);
                var offset=arm.Cuff.Basis*new Vector3(.009f*s*(d-2),-.012f,0);
                var insertion=wrist+offset;
                var origin=elbow.Lerp(wrist,.17f)+offset*.74f;
                float curl=Mathf.Clamp(1-(pad-point).Length()/.087f,0,1);
                float force=.12f+.48f*brace+.32f*curl+.35f*Mathf.SmoothStep(.68f,1,hold);
                Fibres[32+5*i+d].Update(origin,insertion,.24f,d==4 ? .007f : .005f,force,dt);
            }
            restoring+=s*(Fibres[i*16+6].Tension-Fibres[i*16+7].Tension);
        }
        Centre=centre;
        var target=new Vector3(Mathf.Clamp(-.22f*centre.X+.006f*restoring,-.012f,.012f),0,
            Mathf.Clamp((centre.Z+.045f)*-.06f,-.008f,.008f));
        Balance=Balance.Lerp(target,1-Mathf.Exp(-dt*9));
    }
}
