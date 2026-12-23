using Godot;

// Additional shape keys around the fingertips of the original hood grip.
// Keep the four transfer targets first and insert the fitted bottle pose at slot 12.
internal static class GloveMotion
{
    private static readonly Vector3[] Pads=[
        new(.196f,.891f,-.531f),new(.196f,.894f,-.513f),
        new(.196f,.891f,-.478f),new(.173f,.908f,-.505f)];
    private static readonly string[] Names=["Middle","Ring","Little","Thumb"];

    // Remap the curved hood grip to the cylinder. Preserve the circumference
    // order of the thumb and fingers and fade into the skinned cuff.
    private static bool[] ThumbPad(Vector3[] vertices,int[] triangles)
    {
        // Separate connected pads below the webbing. The folded fingers
        // overlap the thumb in X, so a coordinate threshold splits the mesh.
        var parent=Enumerable.Range(0,vertices.Length).ToArray();
        int Root(int i)
        {
            while(parent[i]!=i) {parent[i]=parent[parent[i]]; i=parent[i];}
            return i;
        }
        var weld=new Dictionary<Vector3,int>();
        for(int i=0;i<vertices.Length;i++)
        {
            if(weld.TryGetValue(vertices[i],out int other)) parent[i]=other;
            else weld.Add(vertices[i],i);
        }
        for(int i=0;i<triangles.Length;i+=3)
        for(int j=0;j<3;j++)
        {
            int a=triangles[i+j],b=triangles[i+(j+1)%3];
            if(vertices[a].Y<.92f && vertices[b].Y<.92f) parent[Root(a)]=Root(b);
        }
        var thumb=new bool[vertices.Length];
        for(int i=0;i<vertices.Length;i++)
            if(Mathf.Abs(vertices[i].X)<.17f) thumb[Root(i)]=true;
        return Enumerable.Range(0,vertices.Length).Select(i=>thumb[Root(i)]).ToArray();
    }

    internal static Vector3 Unhook(Vector3 v,bool thumb)
    {
        if(v.X<0) return Vector3.Zero;
        // Straighten the hooked fingertips laterally below the brake hood.
        // Leave the opposing thumb on the inside, and preserve the cuff.
        float fingers=v.Y<.92f ? (thumb ? 0 : 1) : Mathf.SmoothStep(.182f,.201f,v.X);
        float pad=1-Mathf.SmoothStep(.892f,.934f,v.Y);
        float weight=pad*(1-Mathf.SmoothStep(-.481f,-.45f,v.Z));
        return new Vector3(Mathf.Lerp(-.015f,.046f,fingers),-.006f,0)*weight;
    }



    private static Vector3[] GripNormals(Vector3[] rest,Vector3[] target,int[] triangles,Vector3[] normals,bool absolute)
    {
        var result=new Vector3[rest.Length];
        Vector3 Point(int i)=>absolute ? target[i] : rest[i]+target[i];
        for(int i=0;i<triangles.Length;i+=3)
        {
            int a=triangles[i],b=triangles[i+1],c=triangles[i+2];
            var n=(Point(c)-Point(a)).Cross(Point(b)-Point(a));
            result[a]+=n;
            result[b]+=n;
            result[c]+=n;
        }
        for(int i=0;i<rest.Length;i++)
        {
            bool moved=Point(i).DistanceSquaredTo(rest[i])>1e-12f;
            var normal=moved && result[i].LengthSquared()>0 ? result[i].Normalized() : normals[i];
            result[i]=absolute ? normal : normal-normals[i];
        }
        return result;
    }

    // Split only the distal portion of the sleeve. The shared raglan seam
    // stays on the same transform as RoadUpper. Bind indices belong to Skin.
    private static void WeightElbow(Godot.Collections.Array data,Vector3[] points,int[] upper,int firstHinge)
    {
        var ids=data[(int)Mesh.ArrayType.Bones].AsInt32Array();
        var weights=data[(int)Mesh.ArrayType.Weights].AsFloat32Array();
        for(int i=0;i<points.Length;i++)
        {
            float t=1-Mathf.SmoothStep(1.055f,1.127f,points[i].Y);
            if(t<=0) continue;
            int side=points[i].X<0 ? 0 : 1;
            int source=-1,empty=-1;
            for(int j=4*i;j<4*i+4;j++)
            {
                if(weights[j]==0) empty=j;
                else if(ids[j]==upper[side]) source=j;
            }
            if(source<0 || empty<0) continue;
            ids[empty]=firstHinge+side;
            weights[empty]=weights[source]*t;
            weights[source]-=weights[empty];
        }
        data[(int)Mesh.ArrayType.Bones]=ids;
        data[(int)Mesh.ArrayType.Weights]=weights;
    }

    internal static void Attach(MeshInstance3D arms,Skeleton3D rig,int[] hinges)
    {
        var skin=(Skin)arms.Skin.Duplicate();
        int firstHinge=skin.GetBindCount();
        int[] upper=new int[2];
        for(int i=0;i<2;i++)
        {
            var name=i==0 ? "L_UpperArm" : "R_UpperArm";
            upper[i]=Enumerable.Range(0,firstHinge).First(k=>
                skin.GetBindName(k)==name || skin.GetBindBone(k)==rig.FindBone(name));
            skin.AddNamedBind(rig.GetBoneName(hinges[i]),skin.GetBindPose(upper[i]));
        }
        arms.Skin=skin;
        var source=(ArrayMesh)arms.Mesh;
        var mesh=new ArrayMesh {BlendShapeMode=source.BlendShapeMode};
        for(int i=0;i<4;i++) mesh.AddBlendShape(source.GetBlendShapeName(i));
        foreach(string hand in new[]{"L","R"})
            foreach(string name in Names) mesh.AddBlendShape(hand+"_"+name);
        mesh.AddBlendShape("R_Bottle");
        mesh.AddBlendShape("R_Unhook");
        foreach(string hand in new[]{"L","R"})
            foreach(string grip in new[]{"Hood","Hook","Tail"}) mesh.AddBlendShape(hand+"_"+grip);
        mesh.AddBlendShape("L_Unhook");
        for(int s=0;s<source.GetSurfaceCount();s++)
        {
            var data=source.SurfaceGetArrays(s);
            var positions=data[(int)Mesh.ArrayType.Vertex].AsVector3Array();
            WeightElbow(data,positions,upper,firstHinge);
            var targets=source.SurfaceGetBlendShapeArrays(s);
            bool glove=source.SurfaceGetMaterial(s).ResourceName=="Glove / woven back";
            var grasp=targets[4];
            if(glove) HandAnatomy.Bind(positions,targets,source.BlendShapeMode==Mesh.BlendShapeMode.Normalized);
            targets.RemoveAt(4);
            var thumb=glove ? ThumbPad(positions,data[(int)Mesh.ArrayType.Index].AsInt32Array()) : [];

            for(int slot=0;slot<17;slot++)
            {
                if(slot==8) { targets.Add(grasp); continue; }
                float side=slot==16 || slot<4 || slot is >=10 and <13 ? -1 : 1;
                int j=slot==16 ? 5 : slot<4 ? slot : slot<10 ? slot-4 : 6+(slot-10)%3;
                var deltas=new Vector3[positions.Length];
                var pad=Pads[j%Pads.Length]*new Vector3(side,1,1);
                var axis=j==3 ? new Vector3(-side,.15f,0) : new Vector3(.42f*side,-1,0);
                if(glove) for(int k=0;k<positions.Length;k++)
                {
                    if(j>=6)
                    {
                        var mirror=new Vector3(side,1,1);
                        if(positions[k].X*side>0) deltas[k]=HandAnatomy.Shape(positions[k]*mirror,j-6)*mirror;
                        continue;
                    }
                    if(j>=Pads.Length){ deltas[k]=Unhook(positions[k]*new Vector3(side,1,1),thumb[k])*new Vector3(side,1,1); continue; }
                    var offset=(positions[k]-pad)/new Vector3(.026f,.027f,.017f);
                    float influence=1-Mathf.SmoothStep(0,1,offset.LengthSquared());
                    deltas[k]=axis*(.003f*influence);
                }
                var shape=new Godot.Collections.Array();
                shape.Resize((int)Mesh.ArrayType.Max);
                // Godot's normalized mode mixes absolute targets. A zero vertex
                // would pull the entire arm toward the origin for each finger.
                bool absolute=source.BlendShapeMode==Mesh.BlendShapeMode.Normalized;
                if(absolute)
                    for(int k=0;k<positions.Length;k++) deltas[k]+=positions[k];
                shape[(int)Mesh.ArrayType.Vertex]=deltas;
                if(targets[0][(int)Mesh.ArrayType.Normal].VariantType!=Variant.Type.Nil)
                    shape[(int)Mesh.ArrayType.Normal]=absolute ? data[(int)Mesh.ArrayType.Normal] : new Vector3[positions.Length];
                if(glove && j>=Pads.Length)
                    shape[(int)Mesh.ArrayType.Normal]=GripNormals(positions,deltas,
                        data[(int)Mesh.ArrayType.Index].AsInt32Array(),data[(int)Mesh.ArrayType.Normal].AsVector3Array(),absolute);
                if(targets[0][(int)Mesh.ArrayType.Tangent].VariantType!=Variant.Type.Nil)
                    shape[(int)Mesh.ArrayType.Tangent]=absolute ? data[(int)Mesh.ArrayType.Tangent] : new float[4*positions.Length];
                targets.Add(shape);
            }
            mesh.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles,data,targets);
            mesh.SurfaceSetMaterial(s,source.SurfaceGetMaterial(s));
        }
        arms.Mesh=mesh;
    }

    internal static float Release(float reach)=>Mathf.SmoothStep(0,.026f,reach)*(1-Mathf.SmoothStep(.14f,.32f,reach));

    internal static void Flex(MeshInstance3D arms,int hand,HandPose pose,float contact,BodyDynamics dynamics)
    {
        float travel=pose.Travel,load=pose.WristLoad;
        float onBar=hand==1 ? 1-Mathf.SmoothStep(0,.05f,contact) : 1;
        int first=14+hand*3;
        arms.SetBlendShapeValue(first,onBar*(1-Mathf.SmoothStep(0,.31f,travel)));
        arms.SetBlendShapeValue(first+1,pose.Drop*(1-pose.Tail));
        arms.SetBlendShapeValue(first+2,pose.Drop*pose.Tail);
        if(hand==1) arms.SetBlendShapeValue(12,Mathf.SmoothStep(.52f,1,contact));
        float unhook=HandAnatomy.Unhook(pose);
        arms.SetBlendShapeValue(hand==1 ? 13 : 20,Mathf.Max(unhook,hand==1 ? Release(contact) : 0));
        float release=hand==1 && contact>0 ? contact : travel;
        for(int j=0;j<4;j++)
        {
            float lag=j*.055f;
            float unload=Mathf.SmoothStep(lag,.43f+lag,release)*(1-Mathf.SmoothStep(.6f+lag,1,release));
            float pressure=(.12f*Mathf.Clamp(load,0,1)+.14f*dynamics.Fibres[32+hand*5+j+1].Tension)*(1-.13f*j)*(1-release);
            arms.SetBlendShapeValue(4+hand*4+j,unload-pressure);
        }
    }
}
