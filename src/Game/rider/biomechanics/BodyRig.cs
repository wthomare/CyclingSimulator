using Godot;

// The imported mesh uses bind-space coordinates, including the pivots.
// Retain those inverse binds, but drive parent-relative poses on one tree.
internal sealed class BodyRig
{
    private readonly Skeleton3D rig;
    private readonly int[] parents;
    private readonly Transform3D[] poses;
    internal BodyRig(Skeleton3D skeleton)
    {
        rig=skeleton;
        int n=rig.GetBoneCount();
        parents=new int[n];
        poses=new Transform3D[n];
        for(int i=0;i<n;i++) poses[i]=rig.GetBoneGlobalRest(i);
        void Chain(params string[] names)
        {
            for(int j=1;j<names.Length;j++)
            {
                int parent=rig.FindBone(names[j-1]),child=rig.FindBone(names[j]);
                if(child<0 || parent<0) throw new InvalidOperationException(names[j]);
                rig.SetBoneParent(child,parent);
                var local=poses[parent].AffineInverse()*poses[child];
                rig.SetBoneRest(child,local);
                rig.SetBonePose(child,local);
            }
        }
        Chain("Pelvis","Lumbar","Thoracic","Shoulders","Neck","CervicalMid","CervicalUpper","Head");
        foreach(string s in new[]{"L_","R_"})
        {
            Chain("Head",s+"Eye");
            Chain("Pelvis",s+"Thigh");
            Chain("Pelvis",s+"Glute");
            Chain("Shoulders",s+"Clavicle",s+"Scapula",s+"Hinge",s+"Elbow",s+"Cuff",s+"Palm",s+"Index");
            Chain(s+"Hinge",s+"UpperArm");
            Chain(s+"Scapula",s+"Deltoid");
        }
        for(int i=0;i<n;i++) parents[i]=rig.GetBoneParent(i);
    }

    internal void Set(int bone,Transform3D transform,Vector3 bind=default)
    {
        var world=new Transform3D(transform.Basis,transform*bind);
        poses[bone]=world;
        int parent=parents[bone];
        var relative=parent<0 ? world : poses[parent].AffineInverse()*world;
        rig.SetBonePosePosition(bone,relative.Origin);
        rig.SetBonePoseRotation(bone,relative.Basis.Orthonormalized().GetRotationQuaternion());
    }
}
