extends SceneTree

func _initialize():
    call_deferred("test")

func test():
    var valid=true
    for hz in [30,60,120]:
        var rider=load("res://rider/PelotonRider.cs").new()
        root.add_child(rider)
        var rig=rider.find_child("Skeleton3D",true,false)
        var skull=rig.find_bone("Head")
        rider.Pedalling=true
        rider.Effort=.89
        var dt=1./hz
        var glute=rig.find_bone("R_Glute")
        var pelvis=rig.find_bone("Pelvis")
        var high=-1.
        var low=2.
        var min_x=1.
        var max_x=-1.
        var last_x=0.
        var speed=0.
        var peak=0.
        var rate=0.
        for i in range(9*hz):
            var t=i*dt
            var stand=t>=1. and t<7.
            var previous=rider.StandingAmount
            rider.Bend=rider.Roll
            rider.FollowBars(6.,7.,true,stand,dt)
            rider.Animate(t*TAU*64./60.,float(stand),0.,dt)
            rate=maxf(rate,absf(rider.StandingAmount-previous)*hz)
            peak=maxf(peak,rider.StandingAmount)
            var roll=Basis(Vector3.BACK,rider.Roll)
            var head=roll*(rig.get_bone_global_pose(skull)*Vector3(0,1.486,-.328))
            if t>3. and t<7.:
                var local=rig.get_bone_global_pose(pelvis).affine_inverse()*rig.get_bone_global_pose(glute)
                var seat=local*Vector3(.09,1.025,.252)
                low=minf(low,seat.y)
                high=maxf(high,seat.y)
                min_x=minf(min_x,head.x)
                max_x=maxf(max_x,head.x)
                speed=maxf(speed,absf(head.x-last_x)*hz)
            last_x=head.x
        print("Standing ",hz," Hz, head travel mm ",(max_x-min_x)*1000," speed ",speed," transition ",rate)
        print("Hip driver relative to pelvis mm ",1000*(high-low))
        valid=valid and high-low>.006 and high-low<.06 and peak>.95 and rider.StandingAmount<.02 and rate<2.1 and max_x-min_x<.11 and speed<.53
        rider.free()
    quit(0 if valid else 4)
