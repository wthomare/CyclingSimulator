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
    var grips=OS.get_cmdline_user_args().has("--grips")
    var preview=OS.get_cmdline_user_args().has("--proof")
    var anatomy=OS.get_cmdline_user_args().has("--anatomy")
    var body_test=OS.get_cmdline_user_args().has("--body-test")
    var drink=OS.get_cmdline_user_args().has("--drink")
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
    if grips: marks=[0,325,654,939,1040,1110,1170,1230,1350,1470,1670,1799,1840,1950,2040,2150]
    for i in range(-120,480 if nape or drink else (1200 if body_test else (2200 if grips else 1800))):
        var t=i*dt
        var stand=0. if body_test else smoothstep(10.,11.,t)*(1.-smoothstep(15.,16.,t))
        var low=0. if body_test else smoothstep(18.,19.,t)*(1.-smoothstep(23.,24.,t))
        var rpm=90. if anatomy else (lerp(84.,66.,stand)+7.*low)*(1.-smoothstep(23.,24.,t))
        var speed=lerp(7.,4.6,stand)+5.*low
        var grade=6. if not drink and not body_test and t>=5. and t<16. else (-7. if not body_test and t>=16. and t<23. else 0.)
        if grips:
            stand=0.
            grade=[0.,5.,-6.,-3.,0.,0.,0.,0.,0.][maxi(0,i+160)/280]
            speed=12.
            rpm=90.
            low=.65 if grade<0 else 0.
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
        if (grips and i==1050) or (drink and i==56) or (body_test and i in [35,435,835]): human.RequestDrink()
        if (grips and i in [1800,2000]) or (anatomy and i in [400,800]): human.CycleAnatomy()
        human.Animate(phase,stand,low,dt)
        bike.set_motion(distance,phase)
        if light!=null: light.Travel(distance,null)
        var eye: Vector3
        var target: Vector3
        if grips:
            if i>=1800:
                target=Vector3(.2,.945,-.461)
                eye=target+Vector3(.36,.085,-.18).rotated(Vector3.UP,.76*(i%200)/200.)
                camera.fov=31
            elif i<960:
                target=Vector3(.19,.92,-.505) if grade==0 else (Vector3(.114,.921,-.445) if grade>0 else Vector3(.20,.834,-.48))
                eye=target+(Vector3(.06,.19,-.32) if grade>0 else Vector3(.35,.048,-.14))
                camera.fov=27
            elif i<1500:
                target=human.get_node("Bidon").position.lerp(Vector3(0,.99,-.226),.33)
                eye=target+Vector3(1.02,.04,-.37)
                camera.fov=51
            else:
                target=Vector3(0,.618,-.171)
                eye=target+Vector3(.86,.06,-.06).rotated(Vector3.UP,1.3*(i-1500)/300.)
                camera.fov=35
        elif anatomy:
            eye=Vector3(1.69,1.18,-.79)
            target=Vector3(0,1.00,-.23)
            camera.fov=43
        elif body_test:
            if i<400:
                eye=Vector3(1.97,1.15,-.74)
                target=Vector3(0,1.025,-.24)
                camera.fov=38
            elif i<800:
                eye=Vector3(1.08,1.25,-2.14)
                target=Vector3(0,.96,-.16)
                camera.fov=42
            else:
                var follow=human.get_node("Bidon").position
                target=follow.lerp(Vector3(0,1.13,-.27),.22)
                eye=target+Vector3(.94,.08,-.46)
                camera.fov=35
        elif drink:
            eye=Vector3(1.92,1.10,-.71)
            target=Vector3(0,1.025,-.24)
            camera.fov=39
        elif nape and t<4:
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
        if grips and not preview and ((i>=120 and i<256) or (i>=400 and i<588) or (i>=960 and i<1080)): continue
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
