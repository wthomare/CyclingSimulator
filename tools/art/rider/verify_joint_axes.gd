extends SceneTree

# Use actual transforms after skinning setup. Joint position alone cannot detect
# axial flips. Exercise both directions with different starting crank phases.
func _initialize():
    call_deferred("run")

func run():
    var rider=load("res://rider/PelotonRider.cs").new()
    root.add_child(rider)
    var rig=rider.find_child("Skeleton3D",true,false)
    var ids=[]
    for name in ["R_UpperArm","R_Hinge","R_Elbow","R_Cuff","R_Palm"]:
        ids.append(rig.find_bone(name))
    var shoulder=Vector3(.18,1.306,-.239)
    var elbow=Vector3(.218,1.055,-.182)
    var wrist=Vector3(.201,.953,-.451)
    var arm=(elbow-shoulder).normalized()
    var fore=(wrist-elbow).normalized()
    var axis=arm.cross(fore).normalized()
    var phase=0.
    var valid=true
    rider.Pedalling=true
    for hz in [30,60,120]:
        var dt=1./hz
        var max_step=[0.,0.,0.,0.,0.]
        var sleeve_roll=0.
        var hinge_error=0.
        var internal_rotation=0.
        var pronation=0.
        var side=0.
        var drop=0.
        var drift=0.
        var clearance=1.
        var knee=rig.find_bone("R_Shin")
        var count=0
        for rpm in [60,87,110]:
            var previous=[]
            phase+=1.17
            rider.Effort=.6
            for i in range(-hz,hz*6):
                phase+=TAU*rpm*dt/60.
                rider.FollowBars(0.,8.,true,false,dt)
                if i==0: rider.RequestDrink()
                rider.Animate(phase,0.,0.,dt)
                if i<0: continue
                var pose=[]
                for j in ids.size():
                    pose.append(rig.get_bone_global_pose(ids[j]))
                    if not previous.is_empty():
                        var q=pose[j].basis.get_rotation_quaternion()
                        var p=previous[j].basis.get_rotation_quaternion()
                        max_step[j]=maxf(max_step[j],rad_to_deg(q.angle_to(p))*hz/60.)
                previous=pose
                var a=pose[1].basis*arm
                var b=pose[2].basis*fore
                var h=a.cross(b).normalized()
                var transported=Quaternion(arm,a)*axis
                hinge_error=maxf(hinge_error,rad_to_deg(h.angle_to(pose[1].basis*axis)))
                internal_rotation=maxf(internal_rotation,rad_to_deg(transported.angle_to(h)))
                sleeve_roll=maxf(sleeve_roll,rad_to_deg(transported.angle_to(pose[0].basis*axis)))
                pronation=maxf(pronation,rad_to_deg(h.angle_to((pose[4].basis*axis).slide(b))))
                drift=maxf(drift,(pose[1]*elbow).distance_to(pose[2]*elbow))
                drop=maxf(drop,shoulder.y-(pose[1]*shoulder).y)
                side=maxf(side,(pose[1]*elbow).x)
                var k=rig.get_bone_global_pose(knee).origin
                var closest=Geometry3D.get_closest_point_to_segment(k,pose[1]*elbow,pose[4]*wrist)
                clearance=minf(clearance,k.distance_to(closest))
                if rider.Drinking: count+=1
        print(hz," Hz deg per 1/60 s ",max_step," hinge error ",hinge_error," sleeve ",sleeve_roll," internal ",internal_rotation," pronation ",pronation," lateral ",side," drop ",drop," drift ",drift," knee ",clearance)
        valid=valid and clearance>.1 and count>=hz*17 and max_step.max()<6 and hinge_error<.1 and sleeve_roll<12 and internal_rotation<46 and pronation<75 and side<.35 and drop<.11 and drift<.002
    quit(0 if valid else 1)
