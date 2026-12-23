extends SceneTree
## Inspect the actual in-game model at the same crank angle from several bearings.
func _initialize():
    call_deferred("inspect_rider")

func inspect_rider():
    if not OS.get_cmdline_user_args().has("--ride-smoke") or not FileAccess.file_exists(OS.get_environment("CYCLINGSIMULATOR_DATA_DIR").path_join("isolated-ui-test")):
        quit(3)
        return
    var screen=load("res://RideScreen.tscn").instantiate()
    root.add_child(screen)
    await create_timer(.8).timeout
    screen.find_child("Immersion",true,false).pressed.emit()
    await create_timer(.45).timeout
    var rider=screen.find_child("Rider",true,false)
    var vp=rider.get_viewport()
    var cam=vp.get_camera_3d()
    vp.get_parent().stretch=false
    if OS.get_cmdline_user_args().has("--hip"):
        var view=vp.get_parent()
        view.set_process(false)
        vp.size=Vector2i(1280,960)
        var assembly=rider.get_node("Assembly")
        var avatar=assembly.get_child(1)
        var bike=assembly.get_child(0)
        avatar.Pedalling=true
        avatar.Effort=.85
        for i in range(-90,390):
            var phase=(i+90)*TAU*64./3600.
            var standing=i>=54 and i<286
            avatar.Bend=avatar.Roll
            avatar.FollowBars(1.,8.,true,standing,1./60.)
            avatar.Animate(phase,float(standing),0.,1./60.)
            assembly.rotation.z=avatar.Roll
            bike.set_motion(8.*(i+90)/60.,phase)
            if i<0: continue
            cam.position=Vector3(.32,1.21,1.92)
            cam.basis=Basis.looking_at(Vector3(0,.92,0)-cam.position)
            cam.fov=38.
            await RenderingServer.frame_post_draw
            var target=OS.get_environment("CYCLING_ART_OUTPUT").path_join("frame%04d.jpg"%i)
            if vp.get_texture().get_image().save_jpg(target,.96)!=OK:
                quit(4)
                return
        quit(0)
        return
    if OS.get_cmdline_user_args().has("--shoulder"):
        var view=vp.get_parent()
        view.set_process(false)
        var avatar=rider.get_node("Assembly").get_child(1)
        vp.size=Vector2i(1280,960)
        avatar.Effort=.55
        avatar.Pedalling=true
        var drank=false
        var bike=rider.get_node("Assembly").get_child(0)
        for i in range(-60,210):
            var phase=(i+60)*TAU*85./1800.
            bike.set_motion(7.5*(i+60)/30.,phase)
            if i==12: avatar.RequestDrink()
            avatar.FollowBars(0.,8.,true,false,1./30.)
            avatar.Animate(phase,0.,0.,1./30.)
            drank=drank or avatar.Drinking
            if i<0: continue
            cam.position=Vector3(1.36,1.52,.23-.8*smoothstep(0.,209.,i))
            cam.basis=Basis.looking_at(Vector3(.10,1.19,-.205)-cam.position)
            cam.fov=35.
            await RenderingServer.frame_post_draw
            var target=OS.get_environment("CYCLING_ART_OUTPUT").path_join("frame%04d.jpg"%i)
            if vp.get_texture().get_image().save_jpg(target,.97)!=OK:
                quit(4)
                return
        quit(0 if drank and not avatar.Drinking else 5)
        return
    if OS.get_cmdline_user_args().has("--film"):
        var view=vp.get_parent()
        view.set_process(false)
        vp.size=Vector2i(1600,1000)
        for i in range(240):
            var t=i/30.0
            var u=smoothstep(.35,7.65,t)
            var a=lerpf(-.69,1.08,u)
            view.Observe(7.5*t,0.,true)
            view._process(1.)
            view.Observe(7.5*t,82.,true)
            view._process(1./30.)
            cam.position=Vector3(2.64*cos(a),1.04+.48*u,2.64*sin(a))
            cam.basis=Basis.looking_at(Vector3(0,.84+.19*u,-.07)-cam.position)
            cam.fov=42.-3.*u
            await RenderingServer.frame_post_draw
            var target=OS.get_environment("CYCLING_ART_OUTPUT").path_join("frame%04d.jpg"%i)
            if vp.get_texture().get_image().save_jpg(target,.97)!=OK:
                quit(4)
                return
        print("Rider views passed")
        quit(0)
        return
    vp.size=Vector2i(1280,1024)
    for view in [
        ["pelvis",Vector3(.34,1.10,1.28),Vector3(.0,.97,.11),29],
        ["hips",Vector3(.94,1.14,.91),Vector3(.0,.96,.08),29],
        ["knees",Vector3(.96,.62,-.82),Vector3(.06,.68,-.08),43],
        ["calves",Vector3(.65,.62,.86),Vector3(.05,.56,.05),47],
        ["elbow",Vector3(.96,1.08,-.14),Vector3(.207,1.055,-.307),30],
        ["radius",Vector3(.55,1.24,-.91),Vector3(.167,1.048,-.32),35],
        ["triceps",Vector3(.66,1.20,.34),Vector3(.203,1.09,-.248),32],
        ["scapula",Vector3(.32,1.63,.65),Vector3(.07,1.28,-.192),26],
        ["deltoid",Vector3(.95,1.24,-.39),Vector3(.135,1.24,-.20),28],
        ["clavicle",Vector3(.42,1.16,-1.05),Vector3(.08,1.24,-.222),27],
        ["cascade",Vector3(1.9,3.8,-22),Vector3(-10,3,-32),43],
        ["hall",Vector3(-2,3.1,-9),Vector3(12,4,-21),52],
        ["skyline",Vector3(.1,6.2,-52),Vector3(10,11,-83),66],
        ["portrait",Vector3(.51,1.62,-1.03),Vector3(0,1.405,-.33),29],
        ["kit",Vector3(.47,1.63,1.02),Vector3(0,1.23,-.03),33],
        ["side",Vector3(3.2,1.08,.06),Vector3(0,.84,-.09),31],
        ["back",Vector3(.53,1.57,2.38),Vector3(0,1.03,0),31],
        ["front",Vector3(1.25,1.5,-1.7),Vector3(0,1.16,-.15),32],
        ["hero",Vector3(2.15,1.1,1.55),Vector3(0,.84,-.03),39],
        ["push",Vector3(2.4,.93,-1.34),Vector3(0,.84,-.07),36],
        ["sprint",Vector3(1.43,1.29,1.9),Vector3(0,.97,0),37]]:
        if view[0] in ["push","sprint"]:
            var phase=.25 if view[0]=="push" else .62
            var assembly=rider.get_node("Assembly")
            assembly.get_child(0).set_motion(0.,phase*TAU)
            assembly.find_child("AnimationPlayer",true,false).seek(phase,true)
        cam.position=view[1]
        cam.basis=Basis.looking_at(view[2]-cam.position)
        cam.fov=view[3]
        await create_timer(.2).timeout
        await RenderingServer.frame_post_draw
        var image=vp.get_texture().get_image()
        if image.save_jpg(OS.get_environment("CYCLING_ART_OUTPUT").path_join(view[0]+".jpg"),.97)!=OK:
            quit(2)
            return
    print("Rider views passed")
    quit(0)
