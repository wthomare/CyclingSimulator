using Godot;

internal partial class Neopolis
{
    internal const float Waterline=-3.2f;
    internal ShaderMaterial Water=>water;
    private readonly List<Ferry> fleet=[];
    private sealed record Ferry(Node3D Hull,MeshInstance3D Wake,ShaderMaterial Foam,int From,int To,float Offset);

    internal static Vector3 Grade(float x)
    {
        static float Blend(float a,float b,float x)=>Mathf.SmoothStep(0,1,(x-a)/(b-a));
        return new Vector3(1.32f,.93f,.87f).Lerp(new(.56f,1.28f,1.08f),Blend(42,302,x))
            .Lerp(new(1.84f,.85f,.67f),Blend(370,541,x)).Lerp(Vector3.One,Blend(625,855,x));
    }

    private void Harbour()
    {
        glass.SetShaderParameter("waterline",Waterline);
        transit.SetShaderParameter("waterline",Waterline);
        List<Piece> supports=[];
        // Give the road deck a visible underside from the water.
        for(int s=-154;s<910;s+=4)
        {
            var deck=Frame(s);
            Box(supports,deck,new(0,-.63f,0),new(7.84f,.72f,4.12f),Steel);
            if((s+154)%16!=0) continue;
            Box(supports,deck,new(0,-4,0),new(2.04f,7,1.63f),Steel);
            foreach(int side in new[]{-1,1})
            {
                var joint=deck.TranslatedLocal(new(1.63f*side,-1.92f,0)).RotatedLocal(Vector3.Back,-side*.87f);
                Box(supports,joint,Vector3.Zero,new(.6f,3.98f,1.36f),Steel);
                Box(supports,deck,new(side*3.93f,-.79f,0),new(.048f,.07f,3.66f),new(.08f,.41f,.59f));
            }
        }
        var underside=Batch(new BoxMesh(),transit,supports);
        underside.Name="BridgeUnderside";
        underside.Layers=CityWeather.Substructure;
        AddChild(underside);
        // Double-ended canal ferries use short dedicated reaches between piers.
        foreach(var (from,to,offset) in new[]{(-88,-34,6.65f),(277,313,-6.8f),(490,535,6.62f)})
        {
            var hull=new Node3D{Name="Ferry"+fleet.Count};
            var unit=Transform3D.Identity;
            List<Piece> parts=[];
            Color livery=fleet.Count==1 ? Jade : Honey;
            var shell=new Color(.065f,.12f,.18f);
            // Taper the ends in plan and raise the chines away from the water.
            Box(parts,unit,new(0,.41f,0),new(2.64f,.4f,5.94f),shell);
            for(int sign=-1;sign<=1;sign+=2)
            {
                for(int j=0;j<10;j++)
                {
                    float u=(j+.5f)*.1f;
                    float beam=2.64f-1.89f*u*u;
                    float y=.41f+u*u*.14f;
                    Box(parts,unit,new(0,y,sign*(2.97f+u*1.41f)),new(beam,.4f-.14f*u,.153f),shell);
                    foreach(int edge in new[]{-1,1})
                        Box(parts,unit,new(edge*beam*.5f,y+.09f,sign*(2.97f+u*1.41f)),new(.05f,.046f,.16f),livery);
                }
                Box(parts,unit,new(0,.62f,sign*4.29f),new(.52f,.055f,.16f),new(.91f,.69f,.49f));
                Box(parts,unit,new(sign*1.32f,.5f,0),new(.045f,.059f,5.96f),livery);
                Box(parts,unit,new(sign*1.27f,.26f,0),new(.11f,.12f,5.94f),Steel);
            }
            Box(parts,unit,new(0,2.4f,0),new(.08f,.58f,.08f),Steel);
            Box(parts,unit,new(0,2.7f,0),new(.55f,.08f,.12f),shell);
            Box(parts,unit,new(0,2.77f,0),new(.115f,.08f,.115f),Ruby);
            Box(parts,unit,new(0,1.28f,0),new(2.25f,1.28f,5.25f),new(.038f,.14f,.22f));
            Box(parts,unit,new(0,2,0),new(2.51f,.18f,5.68f),Steel);
            Box(parts,unit,new(0,2.13f,0),new(1.87f,.11f,3.98f),shell);
            for(int i=-3;i<=3;i++)
                Box(parts,unit,new(0,2.2f,i*.51f),new(1.65f,.036f,.43f),new(.018f,.046f,.079f));
            foreach(int side in new[]{-1,1})
            {
                Box(parts,unit,new(side*.94f,.03f,0),new(.57f,.68f,6.51f),Steel);
                Box(parts,unit,new(side*1.24f,1.91f,0),new(.07f,.06f,5.7f),livery);
                for(int bay=-2;bay<=2;bay++)
                {
                    Box(parts,unit,new(side*1.135f,1.33f,bay),new(.062f,.83f,.89f),
                        bay==1 ? new(.09f,.21f,.31f) : new(.65f,.34f,.13f));
                    Box(parts,unit,new(side*1.19f,1.29f,bay+.48f),new(.095f,1.23f,.08f),Steel);
                }
                var pane=unit.TranslatedLocal(new(0,1.29f,side*2.88f)).RotatedLocal(Vector3.Right,-side*.4f);
                Box(parts,pane,Vector3.Zero,new(2.3f,1.4f,.12f),new(.095f,.27f,.38f));
                Box(parts,pane,new(0,0,.062f*side),new(.058f,1.39f,.033f),Steel);
                foreach(int edge in new[]{-1,1})
                    Box(parts,pane,new(edge*1.1f,0,.062f*side),new(.11f,1.39f,.035f),Steel);
            }
            var body=Batch(new BoxMesh(),transit,parts);
            body.VisibilityRangeEnd=195;
            hull.AddChild(body);
            AddChild(hull);
            var foam=new ShaderMaterial{Shader=GD.Load<Shader>("res://neopolis/wake.gdshader")};
            var wake=new MeshInstance3D{Mesh=new PlaneMesh{Size=new(8,12)},MaterialOverride=foam,
                CastShadow=GeometryInstance3D.ShadowCastingSetting.Off,VisibilityRangeEnd=158,Name="Wake"+fleet.Count};
            AddChild(wake);
            fleet.Add(new(hull,wake,foam,from,to,offset));
        }
        Sail();
        Promenade();
    }

    private void Sail()
    {
        for(int i=0;i<fleet.Count;i++)
        {
            var f=fleet[i];
            double t=clock*6.4/(f.To-f.From)+i*2.18;
            float velocity=(float)Math.Cos(t);
            var place=Frame(f.From+(f.To-f.From)*(.5+.5*Math.Sin(t))).TranslatedLocal(new(f.Offset,0,0));
            place.Origin.Y=Waterline;
            var pose=place;
            pose.Origin.Y+=.047f*(float)Math.Sin(clock*1.95+i);
            f.Hull.Transform=pose.RotatedLocal(Vector3.Back,.021f*(float)Math.Sin(clock*1.71+i));
            f.Wake.Transform=place.TranslatedLocal(new(0,.027f,Math.Sign(velocity)*8.55f));
            f.Foam.SetShaderParameter("thrust",velocity);
        }
    }

    private void Promenade()
    {
        // A low rhythm of marker lights grows into the arches and the golden fins.
        foreach(var (start,stop) in new[]{(48,154),(252,322),(382,457),(482,543),(594,688)})
        {
            List<Piece> pieces=[];
            for(int s=start;s<=stop;s+=5)
            {
                float t=(float)(s-start)/(stop-start);
                float rise=start==594 ? 1-t : t;
                float height=1.17f+rise*rise*(start==482 ? 5.2f : 2.67f);
                var light=Jade.Lerp(Honey,Mathf.SmoothStep(0,1,(s-372)/165f));
                if(s<302) light=Honey.Lerp(Jade,Mathf.SmoothStep(0,1,(s-44)/252f));
                foreach(int side in new[]{-1,1})
                {
                    var post=Frame(s).TranslatedLocal(new(4.86f*side,0,0));
                    if(!Clear(post.Origin,4.24f)) continue;
                    Box(pieces,post,new(0,-2.16f,0),new(.36f,4.84f,.61f),Steel);
                    var blade=post.RotatedLocal(Vector3.Back,-side*.22f*rise);
                    Box(pieces,blade,new(0,height*.5f,0),new(.22f,height,.39f),Steel);
                    Box(pieces,blade,new(-side*.115f,height*.73f,0),new(.035f,height*.48f,.068f),light);
                    Box(pieces,blade,new(0,height,.01f),new(.236f,.096f,.415f),light);
                }
            }
            var batch=Batch(new BoxMesh(),transit,pieces);
            batch.Name="Promenade"+start;
            batch.VisibilityRangeEnd=183;
            AddChild(batch);
        }
    }
}
