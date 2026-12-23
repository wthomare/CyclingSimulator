using Godot;

// Landmarks in the glove's bind space, in mm. Each row runs from MCP to
// PIP, DIP and fingertip. The thumb starts at its saddle joint.
internal static class HandAnatomy
{
    internal static readonly Vector3[][] Digits=[
        [new(211,942,524),new(210,923,558),new(202,902,568),new(191,890,564)],
        [new(219,934,516),new(214,900,531),new(199,890,531),new(183,897,529)],
        [new(224,934,497),new(211,901,511),new(199,893,514),new(184,899,514)],
        [new(223,932,479),new(210,907,488),new(205,894,486),new(188,891,475)],
        [new(194,951,458),new(178,938,483),new(170,916,501),new(177,901,519)]
    ];

    private static readonly Vector3[,,] offsets=new Vector3[3,5,4];

    // Transfer the baked deformation field to the internal landmarks.
    // The same mesh and authored poses are shared by all riders.
    internal static void Bind(Vector3[] points,Godot.Collections.Array<Godot.Collections.Array> targets,bool absolute)
    {
        int[] poses=[1,3,4];
        for(int shape=0;shape<poses.Length;shape++)
        {
            var target=targets[poses[shape]][(int)Mesh.ArrayType.Vertex].AsVector3Array();
            for(int d=0;d<5;d++)
            for(int j=0;j<4;j++)
            {
                var joint=Digits[d][j]*new Vector3(.001f,.001f,-.001f);
                var shift=Vector3.Zero;
                float sum=0;
                for(int k=0;k<points.Length;k++)
                {
                    float r=points[k].DistanceSquaredTo(joint)/.000324f;
                    if(r>=1) continue;
                    float weight=(1-r)*(1-r);
                    shift+=weight*(absolute ? target[k]-points[k] : target[k]);
                    sum+=weight;
                }
                offsets[shape,d,j]=sum>0 ? shift/sum : Vector3.Zero;
            }
        }
    }

    internal static float Unhook(HandPose hand)=>
        Mathf.SmoothStep(0,.021f,hand.Travel)*(1-Mathf.SmoothStep(.14f,.29f,hand.Travel))
        +Mathf.SmoothStep(.53f,.73f,hand.Drop)*(1-Mathf.SmoothStep(.935f,1,hand.Drop));

    internal static Vector3 Joint(HandPose hand,int side,int digit,int joint,float reach)
    {
        var mm=new Vector3(.001f,.001f,-.001f);
        var p=Digits[digit][joint]*mm;
        var q=p+Shape(p,0)*(1-Mathf.SmoothStep(0,.31f,hand.Travel))*(1-Mathf.SmoothStep(0,.05f,reach));
        q+=Shape(p,1).Lerp(Shape(p,2),hand.Tail)*hand.Drop;
        q+=offsets[0,digit,joint]*hand.Wrap+offsets[1,digit,joint]*hand.Open;
        q+=GloveMotion.Unhook(p,digit==4)*Mathf.Max(Unhook(hand),GloveMotion.Release(reach));
        q+=offsets[2,digit,joint]*Mathf.SmoothStep(.52f,1,reach);
        q.X*=side;
        return (digit==0 ? hand.Index : hand.Palm)*q;
    }

    private static readonly Vector3[] Bar=[
        new(193,881,-498),new(194,858,-503),new(195,835,-498),new(196,815,-484),
        new(197,801,-462),new(198,793,-438),new(198,790,-423),new(198,788,-407)];

    // Correct padding once at mesh creation, in the coordinates of the
    // actual bend. The grip axis turns sharply beneath the knuckles.
    private static Vector3 FitTape(Vector3 q,bool hook,float padding)
    {
        var rotation=new Quaternion(Vector3.Right,hook ? .255f : .18f);
        var origin=hook ? new Vector3(196,816,-484) : new Vector3(198,794,-442);
        var pivot=new Vector3(194,915,-505);
        var point=origin+rotation*(q-pivot);
        var nearest=Bar[0];
        for(int i=1;i<Bar.Length;i++)
        {
            var c=Geometry3D.GetClosestPointToSegment(point,Bar[i-1],Bar[i]);
            if(point.DistanceSquaredTo(c)<point.DistanceSquaredTo(nearest)) nearest=c;
        }
        var normal=point-nearest;
        if(normal.Length()<17)
        {
            var correction=normal.Normalized()*Mathf.Max(0,(hook ? 13.9f : 14.17f)+padding-normal.Length());
            q+=rotation.Inverse()*correction;
        }
        return q;
    }

    // Map the hood shape onto the two sections of the taped bar. Keep
    // the seam stationary and distribute curl along the index phalanges.
    internal static Vector3 Shape(Vector3 p,int pose)
    {
        float x=p.X*1000,y=p.Y*1000,z=-p.Z*1000;
        float index=Mathf.SmoothStep(537,551,z);
        float tip=1-Mathf.SmoothStep(894,932,y);
        if(pose==0)
        {
            // Rest the index on the front face of the blade, pad down.
            float lower=index*(1-Mathf.SmoothStep(906,942,y));
            float thumb=(1-Mathf.SmoothStep(174,184,x))*(1-Mathf.SmoothStep(913,935,y));
            return new Vector3(4*lower+2*thumb,-6*lower-2*thumb,-3*lower+2*thumb)*.001f;
        }
        bool hook=pose==1;
        float fade=Mathf.SmoothStep(424,446,z);
        float u=x-194,v=y-915;
        float r=Mathf.Sqrt(u*u+v*v);
        float radius=Mathf.Max(13.3f,r-(v>0 ? 5 : 3));
        float angle=Mathf.Atan2(u,v);
        float along=(z-505)*.94f;
        // The local tangent of the bend changes across the palm.
        float sag=(hook ? .0045f : .0017f)*Mathf.Min(along*along,1024);
        var q=new Vector3(194+radius*Mathf.Sin(angle),915+radius*Mathf.Cos(angle)+sag,505+along);
        if(hook)
        {
            // Extend over the lever, curling back across its outer face.
            var blade=new Vector3(x+13+2*tip,925+(y-923)*1.03f+6*tip,558+(z-558)*.96f+10*tip);
            q=q.Lerp(blade,index);
        }
        else
        {
            // Index folds beside the middle finger without crossing it.
            var curled=new Vector3(x+6-13*tip,913+(y-915)*.87f,548+(z-562)*.58f);
            q=q.Lerp(curled,index);
        }
        q.Z=-q.Z;
        // Angle the metacarpals into the bend, leaving the wrist
        // closer to the forearm. Feather the offset into the cuff.
        if(hook)
        {
            var pivot=new Vector3(194,915,-505);
            q=pivot+new Quaternion(Vector3.Right,.285f*Mathf.SmoothStep(422,481,z)*(1-Mathf.SmoothStep(929,961,y)))*(q-pivot);
        }
        // Leave room for the tape between the two low grips where
        // the little finger slides past the inside of the bend.
        float padding=2.7f*(1-Mathf.SmoothStep(491,508,z))*(1-Mathf.SmoothStep(901,915,y));
        padding+=1.35f*(1-Mathf.SmoothStep(181,189,x))*(1-Mathf.SmoothStep(911,922,y));
        padding+=1.7f*(1-Mathf.SmoothStep(3,14,Mathf.Abs(z-510)))*(1-Mathf.SmoothStep(910,921,y));
        var fitted=FitTape(q,hook,padding);
        fitted.Y-=.55f*(1-Mathf.SmoothStep(898,911,y));
        return (fitted*.001f-p)*fade;
    }
}
