extends SceneTree

func _initialize(): call_deferred("run")

func run():
    var rider=load("res://rider/PelotonRider.cs").new()
    root.add_child(rider)
    var rig=rider.find_child("Skeleton3D",true,false)
    rider.Pedalling=true
    var valid=true
    for side in [-1,1]:
        var prefix="L_" if side<0 else "R_"
        var ids=[]
        for name in ["Hinge","Elbow","Palm"]:
            ids.append(rig.find_bone(prefix+name))
        var shoulder=Vector3(.18*side,1.306,-.239)
        var elbow=Vector3(.218*side,1.055,-.182)
        var wrist=Vector3(.201*side,.953,-.451)
        var pivot=Vector3(.194*side,.915,-.505)
        var rest=(elbow-shoulder).cross(wrist-elbow).normalized()
        var last=[]
        var phase=0.
        for grade in [0.,5.,-6.,-3.,0.]:
            var peaks=[0.,0.,0.,0.,0.,0.,0.]
            var when=[0,0,0,0,0,0,0]
            var angles=[]
            for frame in 280:
                phase+=.15
                rider.FollowBars(grade,12.,true,false,1./60)
                rider.Animate(phase,0.,.65 if grade<0 else 0.,1./60)
                var pose=ids.map(func(id):return rig.get_bone_global_pose(id))
                var a=pose[0].basis*(elbow-shoulder)
                var b=pose[1].basis*(wrist-elbow)
                var h=a.cross(b).normalized()
                var p=pose[2].basis*(pivot-wrist)
                var neutral=Quaternion(elbow-shoulder,a)*rest
                angles=[b.angle_to(p),neutral.angle_to(h),h.angle_to((pose[2].basis*rest).slide(b.normalized())),a.angle_to(b)]
                for j in 3:
                    angles.append(0. if last.is_empty() else pose[j].basis.get_rotation_quaternion().angle_to(last[j].basis.get_rotation_quaternion()))
                for j in angles.size():
                    angles[j]=snappedf(rad_to_deg(angles[j]),.1)
                    if angles[j]>peaks[j]:
                        peaks[j]=angles[j]
                        when[j]=frame
                if frame>=250:
                    valid=valid and angles[0]<23
                last=pose
            print(side," ",grade," max ",peaks," at ",when," end ",angles.slice(0,4))
            valid=valid and peaks[0]<38 and peaks[1]<16 and peaks[2]<16 and peaks[3]<125
            valid=valid and peaks[4]<5 and peaks[5]<5 and peaks[6]<2
    quit(0 if valid else 1)
