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
