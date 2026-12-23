extends SceneTree

func _initialize():
    call_deferred("run")

func run():
    var rider=load("res://rider/PelotonRider.cs").new()
    root.add_child(rider)
    var rig=rider.find_child("Skeleton3D",true,false)
    var bottle=rider.get_node("Bidon")
    var dock=bottle.transform
    var mount=rider.get_node("PorteBidon").transform
    if absf(dock.origin.y-.615)>.0001 or absf(dock.origin.z+.171)>.0001 or not mount.is_equal_approx(dock) or absf(dock.origin.x)>.0001 or absf(dock.basis.y.x)>.0001:
        push_error("Bottle and cage must lie on the frame centre plane")
        quit(1)
        return
    var names={}
    for name in ["R_Shin","R_Palm","R_UpperArm","R_Elbow","R_Clavicle","L_Palm"]:
        names[name]=rig.find_bone(name)
    var wrist=Vector3(.201,.953,-.451)
    var elbow=Vector3(.218,1.055,-.182)
    var shoulder=Vector3(.18,1.306,-.239)
    var phase=0.
    rider.Pedalling=true
    rider.Effort=.55
    var valid=true
    for rpm in [60,75,85,90,100,110]:
        var clearance=1.
        var bottle_clear=1.
        var jump=0.
        var drift=0.
        var when=0
        var twist=0.
        var wrist_angle=0.
        var grip_basis=null
        var slip=0.
        var last=null
        var last_pose=null
        for frame in range(-120,365):
            phase+=TAU*rpm/3600.
            rider.FollowBars(0.,8.,true,false,1./60)
            if frame==0: rider.RequestDrink()
            rider.Animate(phase,0.,0.,1./60)
            if frame<0: continue
            var hand=rig.get_bone_global_pose(names.R_Palm)
            var a=rig.get_bone_global_pose(names.R_UpperArm)*elbow
            var b=hand*wrist
            var palm=hand*Vector3(.194,.915,-.505)
            wrist_angle=maxf(wrist_angle,rad_to_deg((b-palm).angle_to(a-b)))
            if bottle.position.distance_to(dock.origin)>.001:
                var relative=(bottle.basis.inverse()*hand.basis).get_rotation_quaternion()
                if grip_basis==null: grip_basis=relative
                slip=maxf(slip,rad_to_deg(relative.angle_to(grip_basis)))
            var knee=rig.get_bone_global_pose(names.R_Shin).origin
            var d=knee.distance_to(Geometry3D.get_closest_point_to_segment(knee,a,b))
            if d<clearance:
                clearance=d
                when=frame
            var bottom=bottle.transform*Vector3(0,-.09,0)
            var cap=bottle.transform*Vector3(0,.09,0)
            bottle_clear=minf(bottle_clear,knee.distance_to(Geometry3D.get_closest_point_to_segment(knee,bottom,cap)))
            drift=maxf(drift,a.distance_to(rig.get_bone_global_pose(names.R_Elbow)*elbow))
            drift=maxf(drift,(rig.get_bone_global_pose(names.R_Clavicle)*shoulder).distance_to(rig.get_bone_global_pose(names.R_UpperArm)*shoulder))
            if last!=null:
                jump=maxf(jump,last.distance_to(a))
                twist=maxf(twist,rad_to_deg(hand.basis.get_rotation_quaternion().angle_to(last_pose)))
            last=a
            last_pose=hand.basis.get_rotation_quaternion()
        print(rpm," rpm forearm/knee mm ",clearance*1000," at ",when," bottle/knee mm ",bottle_clear*1000," step ",jump*1000," joint gap ",drift*1000," rotation ",twist)
        print("Wrist angle ",wrist_angle," grip drift ",slip)
        valid=valid and wrist_angle<45 and slip<.15 and jump<.022 and clearance>.1 and bottle_clear>.085 and jump<.04 and drift<.002 and twist<10 and bottle.transform.is_equal_approx(dock)
    quit(0 if valid else 1)
