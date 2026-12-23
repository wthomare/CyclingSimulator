extends SceneTree

func _initialize():
    call_deferred("run")

func run():
    var rider=load("res://rider/PelotonRider.cs").new()
    root.add_child(rider)
    var rig=rider.find_child("Skeleton3D",true,false)
    var valid=true
    for side in ["L_","R_"]:
        for end in ["Foot","Index","Eye"]:
            var b=rig.find_bone(side+end)
            var depth=0
            while b>=0 and depth<40:
                if rig.get_bone_name(b)=="Pelvis": break
                b=rig.get_bone_parent(b)
                depth+=1
            valid=valid and b>=0 and depth>=3 and depth<40
    var upper=rider.find_child("RoadUpper",true,false)
    var arms=rider.find_child("RoadArms",true,false)
    rider.CycleAnatomy()
    var bones=rider.get_node("Anatomy/Bones").multimesh
    var fibres=rider.get_node("Anatomy/Fibres").multimesh
    var ids=[]
    for name in ["R_Clavicle","R_Scapula","R_Hinge","R_UpperArm"]:
        ids.append(rig.find_bone(name))
    var socket=Vector3(.18,1.306,-.239)
    var gap=0.
    var cycle=0.
    var length_min=1.
    var length_max=0.
    var seen=false
    rider.Pedalling=true
    for frame in 520:
        rider.Effort=.7
        rider.FollowBars(0.,8.,true,false,1./60)
        if frame==90: rider.RequestDrink()
        if frame==50: rider.CycleAnatomy()
        cycle+=.15
        rider.Animate(cycle,0.,0.,1./60)
        seen=seen or rider.Drinking
        var root_joint=rig.get_bone_global_pose(ids[0])*socket
        for bone in ids:
            gap=maxf(gap,root_joint.distance_to(rig.get_bone_global_pose(bone)*socket))
        valid=valid and bones.visible_instance_count>=130 and not arms.visible and not upper.visible
        if frame<50:
            valid=valid and fibres.visible_instance_count==0
        else:
            valid=valid and fibres.visible_instance_count==42 and rider.get_node("Anatomy/Tendons").multimesh.visible_instance_count==42
            for j in 42:
                var pose=rider.FibreState(j)
                valid=valid and pose.is_finite() and pose.x>0. and pose.y>0. and pose.z>=0. and pose.z<=1.
                if j==17:
                    length_min=minf(length_min,pose.x)
                    length_max=maxf(length_max,pose.x)
    rider.CycleAnatomy()
    valid=valid and upper.visible and arms.visible and not rider.get_node("Anatomy").visible
    print("Skeleton shafts ",bones.visible_instance_count," muscle bundles ",fibres.visible_instance_count," shoulder gap mm ",gap*1000," biceps excursion mm ",(length_max-length_min)*1000)
    quit(0 if valid and seen and gap<.0001 and length_max-length_min>.005 else 1)
