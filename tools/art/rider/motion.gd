extends SceneTree

# Hold the camera still for each pose to distinguish body motion from camera travel.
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
    var nape=OS.get_cmdline_user_args().has("--nape")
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
    var marks=[0,125,168,236,295,404,532,648,750,827,905,988,1065,1140,1207,1300,1438,1540,1670,1798]
    for i in range(-120,480 if nape else 1800):
        var t=i*dt
        var stand=smoothstep(10.,11.,t)*(1.-smoothstep(15.,16.,t))
        var low=smoothstep(18.,19.,t)*(1.-smoothstep(23.,24.,t))
        var rpm=(lerp(84.,66.,stand)+7.*low)*(1.-smoothstep(23.,24.,t))
        var speed=lerp(7.,4.6,stand)+5.*low
        var grade=6. if t>=5. and t<16. else (-7. if t>=16. and t<23. else 0.)
        phase=fmod(phase+rpm*TAU/3600.,TAU)
        distance+=dt*speed
        var a=distance/110.
        rider.position=Vector3(110.92*sin(a),4.*sin(a),110.92*cos(a))
        rider.basis=Basis.looking_at(Vector3(cos(a),4./110.*cos(a),-sin(a)),Vector3.UP)
        bank=lerpf(bank,.046*stand*sin(phase),1.-exp(-5.*dt))
        assembly.rotation.z=bank
        human.Bend=bank
        human.Effort=.62+.35*stand+.17*low if rpm>0. else 0.
        human.Pedalling=rpm>0.
        human.FollowBars(grade,speed,true,stand>.05,dt)
        human.Animate(phase,stand,low,dt)
        bike.set_motion(distance,phase)
        if light!=null: light.Travel(distance,null)
        var eye: Vector3
        var target: Vector3
        if nape and t<4:
            eye=Vector3(.44,1.565,.1)
            target=Vector3(0,1.423,-.224)
            camera.fov=25
        elif nape:
            eye=Vector3(.71,1.509,-.315)
            target=Vector3(0,1.46,-.28)
            camera.fov=28
        elif t<6:
            eye=Vector3(.92,1.52,-.58)
            target=Vector3(0,1.385,-.265)
            camera.fov=31
        elif t<10:
            eye=Vector3(1.58,1.26,-1.34)
            target=Vector3(0,1.20,-.192)
            camera.fov=33
        elif t<16:
            eye=Vector3(.49,1.39,1.76)
            target=Vector3(0,1.115,-.142)
            camera.fov=36
        elif t<20:
            eye=Vector3(2.48,1.13,-.41)
            target=Vector3(0,.841,-.092)
            camera.fov=41
        elif t<24:
            eye=Vector3(1.46,.65,.36)
            target=Vector3(0,.637,.04)
            camera.fov=39
        else:
            eye=Vector3(.85,1.59,.48)
            target=Vector3(0,1.328,-.217)
            camera.fov=35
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
