extends SceneTree

# Studio pass for inspecting the real avatar rig, twice through each transfer.
# Uses only the scene, no activity store and no sensor. The legacy ring is
# a moving background. Grade and cadence below are scripted pose inputs.
func _initialize():
    call_deferred("capture")

func capture():
    var folder=OS.get_environment("CYCLING_ART_OUTPUT")
    if folder.is_empty() or not FileAccess.file_exists(folder.path_join("isolated-ui-test")):
        quit(2)
        return
    var preview=OS.get_cmdline_user_args().has("--proof")
    var view=load("res://CircuitView.cs").new()
    root.add_child(view)
    view.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
    await process_frame
    view.set_process(false)
    view.Quality(2)
    view.Observe(10.,0.,true)
    view._process(.01)
    var rider=root.find_child("Rider",true,false)
    var assembly=rider.get_node("Assembly")
    var human=assembly.get_child(1)
    var bike=assembly.get_child(0)
    var camera=rider.get_viewport().get_camera_3d()
    var light=null
    for node in rider.get_children():
        if node.has_method("Travel"): light=node
    var distance=6.
    var phase=0.
    var dt=1./60.
    var bank=0.
    var frames=0
    var marks=[0,125,236,295,404,532,648,750,827,905,988,1065,1140,1207,1300,1438]
    for i in range(-120,1440):
        var t=i*dt
        var stand=smoothstep(10.,11.,t)*(1.-smoothstep(15.,16.,t))
        var low=smoothstep(18.,19.,t)
        var rpm=lerp(84.,66.,stand)+7.*low
        var speed=lerp(7.,4.6,stand)+5.*low
        var grade=6. if t>=5. and t<16. else (-7. if t>=16. else 0.)
        phase=fmod(phase+rpm*TAU/3600.,TAU)
        distance+=dt*speed
        var a=distance/110.
        rider.position=Vector3(110.92*sin(a),4.*sin(a),110.92*cos(a))
        rider.basis=Basis.looking_at(Vector3(cos(a),4./110.*cos(a),-sin(a)),Vector3.UP)
        bank=lerpf(bank,.046*stand*sin(phase),1.-exp(-5.*dt))
        assembly.rotation.z=bank
        human.Bend=bank
        human.Effort=.52+.43*stand-.27*low
        human.Pedalling=true
        human.FollowBars(grade,speed,true,stand>.05,dt)
        human.Animate(phase,stand,low,dt)
        bike.set_motion(distance,phase)
        if light!=null: light.Travel(distance,null)
        var eye: Vector3
        var target: Vector3
        if t<4:
            var u=smoothstep(-.4,4.4,t)
            var bearing=lerpf(-.72,1.25,u)
            eye=Vector3(.80*cos(bearing),1.652+.092*u,-.304+.8*sin(bearing))
            target=Vector3(0,1.47,-.305)
            camera.fov=27
        elif t<8:
            var u=smoothstep(3.5,8.5,t)
            eye=Vector3(.005+.153*u,1.29-.235*u,-.91)
            target=Vector3(0,.962-.038*u,-.465)
            camera.fov=33
        elif t<10:
            var u=smoothstep(7.5,10.5,t)
            eye=Vector3(.018+.038*u,1.232,-.324)
            target=Vector3(0,.923,-.446)
            camera.fov=43
        elif t<17:
            var u=smoothstep(9.,18.,t)
            var bearing=lerpf(1.44,.05,u)
            eye=Vector3(2.4*cos(bearing),1.55-.38*u,2.4*sin(bearing))
            target=Vector3(0,1.017,-.142)
            camera.fov=38
        else:
            var u=smoothstep(16.5,24.5,t)
            var bearing=lerpf(-1.13,1.1,u)
            eye=Vector3(2.48*cos(bearing),1.13+.48*u,2.48*sin(bearing))
            target=Vector3(0,.841,-.092)
            camera.fov=41
        camera.near=.03
        camera.position=eye+human.position
        camera.basis=Basis.looking_at(target-eye)
        if i<0 or (preview and i not in marks): continue
        if preview: await RenderingServer.frame_post_draw
        await RenderingServer.frame_post_draw
        var image=root.get_texture().get_image()
        if image.save_jpg(folder.path_join("body%04d.jpg"%i),.974)!=OK:
            quit(3)
            return
        frames+=1
    print("MOTION frames=",frames)
    quit(0)
