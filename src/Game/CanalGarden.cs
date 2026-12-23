using Godot;

// Reusable tree and shrub meshes. UV.x separates wood from foliage;
// UV.y stores the light reaching the leaf at its position in the crown.
internal static class CanalGarden
{
    internal static ArrayMesh Grow(bool shrub)
    {
        using var tool=new SurfaceTool();
        tool.Begin(Mesh.PrimitiveType.Triangles);
        var rng=new Random(shrub ? 1729 : 419);
        float R()=>rng.NextSingle();
        Vector3 Radial(float a)=>new(Mathf.Cos(a),0,Mathf.Sin(a));
        void Triangle(Vector3 a,Vector3 b,Vector3 c,float kind,float light)
        {
            tool.SetNormal((b-a).Cross(c-a).Normalized());
            tool.SetUV(new(kind,light));
            tool.AddVertex(a);
            tool.AddVertex(b);
            tool.AddVertex(c);
        }
        void Branch(Vector3 a,Vector3 b,float width)
        {
            var axis=(b-a).Normalized();
            var x=axis.Cross(Mathf.Abs(axis.Y)>.95f ? Vector3.Right : Vector3.Up).Normalized();
            var z=axis.Cross(x);
            Vector3 Edge(int i)=>width*(x*Mathf.Cos(i*Mathf.Tau/5)+z*Mathf.Sin(i*Mathf.Tau/5));
            for(int i=0;i<5;i++)
            {
                var u=Edge(i);
                var v=Edge(i+1);
                Triangle(a+u,a+v,b+u*.58f,0,.4f);
                Triangle(a+v,b+v*.58f,b+u*.58f,0,.4f);
            }
        }
        var root=new Vector3(.105f,1.12f,0);
        if(!shrub) Branch(Vector3.Zero,root,.118f);
        for(int i=0;i<(shrub ? 6 : 13);i++)
        {
            float angle=i*2.39996f;
            var direction=Radial(angle);
            var elbow=shrub ? Vector3.Zero : root+direction*(.24f+.46f*R())+Vector3.Up*(.11f+i*.093f);
            if(!shrub) Branch(root,elbow,.046f);
            for(int j=0;j<(shrub ? 1 : 4);j++)
            {
                var twig=Radial(angle+(j-1.5f)*.48f);
                var tip=elbow+twig*(shrub ? .21f : .45f+R()*.64f)+Vector3.Up*(shrub ? .24f : .2f+R()*.54f);
                Branch(elbow,tip,shrub ? .012f : .021f);
                for(int k=0;k<(shrub ? 21 : 61);k++)
                {
                    float lift=R()-.5f;
                    var span=Radial(R()*Mathf.Tau);
                    float radius=Mathf.Sqrt(R());
                    var p=tip+(span*radius+Vector3.Up*lift)*(shrub ? .28f : .49f);
                    var blade=Radial(R()*Mathf.Tau);
                    float size=(shrub ? .06f : .101f)*(.52f+.87f*R());
                    var stem=(blade+Vector3.Up*(R()-.55f))*size;
                    var edge=(blade.Cross(Vector3.Up)*.63f+Vector3.Up*(R()-.5f))*size;
                    float light=.18f+.36f*R()+.34f*radius+.22f*lift;
                    Triangle(p-stem,p+edge,p+stem,1,light);
                    Triangle(p-stem,p+stem,p-edge,1,light*.87f);
                }
            }
        }
        return tool.Commit();
    }
}
