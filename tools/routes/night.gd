extends SceneTree

var screen
var folder := OS.get_environment("CYCLING_ART_OUTPUT")
var failed := false

func _initialize():
    call_deferred("exercise")

func find(id: String):
    return screen.find_child(id,true,false)

func check(ok: bool, detail: String):
    if not ok:
        push_error(detail)
        failed=true

func shot(id: String):
    await create_timer(.48).timeout
    await RenderingServer.frame_post_draw
    var image := root.get_texture().get_image()
    check(image != null and image.save_jpg(folder.path_join("night-"+id+".jpg"),.96)==OK,"Capture "+id)

func exercise():
    if not OS.get_cmdline_user_args().has("--ride-smoke") or not FileAccess.file_exists(OS.get_environment("CYCLINGSIMULATOR_DATA_DIR").path_join("isolated-ui-test")):
        quit(3)
        return
    screen=load("res://RideScreen.tscn").instantiate()
    root.add_child(screen)
    await create_timer(1).timeout
    var rider=find("Rider")
    var world=rider.get_parent()
    var env=world.find_children("*","WorldEnvironment",false,false)[0].environment
    var viewport=rider.get_viewport()
    check(env.glow_enabled and find("NightStructures").get_child_count()>240,"Missing structures or glow")
    await shot("cockpit")
    find("Immersion").pressed.emit()
    await shot("central")
    var verge=find("Roadside")
    check(verge.get_child(0).multimesh.visible_instance_count>0,"Missing road detail")
    check(verge.get_child(1).multimesh.visible_instance_count>0,"Missing light volumes")
    check(env.glow_hdr_threshold>=1.0,"Glow leaking into midtones")
    print("Scene ",viewport.size)
    check(viewport.size==Vector2i(1920,1080) and find("Depart").is_visible_in_tree(),"Small viewport or missing button")
    var routes=find("Routes")
    for route in [6,7,8,9,10,11,12,13,15,16,17,18,19]:
        routes.select(route)
        routes.item_selected.emit(route)
        await shot(str(route))
        var style=int(env.sky.sky_material.get_shader_parameter("style"))
        var expected=[1,2,7,4,1][route-15] if route>=15 else ((route-6+4)%8+1)
        check(style==expected,"Incorrect palette "+str(route))
    routes.select(13)
    routes.item_selected.emit(13)
    var quality=find("Quality")
    for i in [0,2,1]:
        quality.select(i)
        quality.item_selected.emit(i)
        await shot("quality"+str(i))
        check(viewport.msaa_3d==i and find("NightStructures").visible==(i!=0),"Quality "+str(i))
        check(find("RearWheelBounce").visible==(i!=0) and find("FrontWheelBounce").visible==(i!=0),"Wheel lights")
        check(env.sky.sky_material.get_shader_parameter("curtains")==(i!=0),"Sky tier")
        check(verge.visible==(i!=0),"Roadside tier")
        check(env.volumetric_fog_enabled==(i==2 and RenderingServer.get_current_rendering_method()=="forward_plus"),"Fog tier")
        check(env.ssr_enabled==(i==2 and RenderingServer.get_current_rendering_method()=="forward_plus"),"Reflections")
    var passage=OS.get_cmdline_user_args().has("--passage")
    if passage or OS.get_cmdline_user_args().has("--auto"):
        var level=2 if passage and RenderingServer.get_current_rendering_method()=="forward_plus" else 3
        quality.select(level)
        quality.item_selected.emit(level)
        await create_timer(.48).timeout
        check(env.volumetric_fog_enabled==(level==2),"Incorrect fog tier")
        if level==3:
            check(viewport.scaling_3d_scale==1.0,"Auto must start at native scale")
    var outer=OS.get_cmdline_user_args().has("--horizons")
    var route_id=19 if outer else (13 if passage else 10)
    routes.select(route_id)
    routes.item_selected.emit(route_id)
    find("Cible").value=300
    find("Depart").pressed.emit()
    # The simulation advances once per recorded second and starts at rest.
    var launch_limit=Time.get_ticks_msec()+6000
    while not find("WheelTrails").visible and Time.get_ticks_msec()<launch_limit:
        await create_timer(.1).timeout
    check(find("WheelTrails").visible and find("Pause").is_visible_in_tree(),"No motion or pause")
    check(find("Fin").is_visible_in_tree() and find("DemiTour").is_visible_in_tree(),"Missing ride controls")
    var toggle=InputEventKey.new()
    toggle.pressed=true
    toggle.keycode=KEY_F3
    root.push_input(toggle)
    await create_timer(.8).timeout
    var panel=find("FrameReadout")
    check(panel.is_visible_in_tree() and panel.text.contains("P95"),"Missing frame diagnostics")
    await shot("diagnostics")
    root.push_input(toggle)
    await process_frame
    check(not panel.visible and not panel.is_processing(),"Hidden diagnostics still sampling")
    if OS.get_cmdline_user_args().has("--cross"):
        var times=[]
        var before=Time.get_ticks_usec()
        var start=before
        while before-start<18000000:
            await process_frame
            var now=Time.get_ticks_usec()
            times.append(now-before)
            before=now
        times.sort()
        print("Quality ",quality.selected," 3D scale ",viewport.scaling_3d_scale)
        print("GPU reported MiB ",RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_VIDEO_MEM_USED)/1048576.0,
            " draw calls ",RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME))
        print("Immersive frames ",times.size()," p95 ms ",times[int(times.size()*.95)]/1000.0)
    await shot("speed")
    for item in ["Fin","Pause","DemiTour","OverlayMap","OverlayDisplay","Quality","RideCamera"]:
        var rect=find(item).get_global_rect()
        check(Rect2(Vector2.ZERO,Vector2(1920,1080)).encloses(rect),"Clipped "+item)
    if passage:
        var first=rider.global_position
        find("RideCamera").button_pressed=true
        var deadline=Time.get_ticks_msec()+42000
        while rider.global_position.distance_to(first)<62 and Time.get_ticks_msec()<deadline:
            await create_timer(.2).timeout
        await shot("bridge")
        while rider.global_position.distance_to(first)<177 and Time.get_ticks_msec()<deadline:
            await create_timer(.2).timeout
        check(rider.global_position.distance_to(first)>=177 and not find("WheelTrails").visible,"Tunnel or first person")
        await shot("tunnel")
        find("RideCamera").button_pressed=false
        await shot("passage")
    find("Pause").pressed.emit()
    await create_timer(.5).timeout
    check(not find("WheelTrails").visible and not find("Airflow").visible,"Motion while paused")
    find("Depart").pressed.emit()
    await create_timer(.5).timeout
    find("OverlayMap").pressed.emit()
    await create_timer(.35).timeout
    check(find("ReturnRide").is_visible_in_tree() and not find("RideOverlay").is_visible_in_tree(),"Map transition")
    find("ReturnRide").pressed.emit()
    await shot("back")
    var title="LE LAGON" if outer else ("LES BALCONS" if passage else "LES SALINES")
    check(find("Pause").is_visible_in_tree() and find("RoadTitle").text==title,"Route changed")
    var key=InputEventKey.new()
    key.pressed=true
    key.keycode=KEY_F11
    root.push_input(key)
    await process_frame
    check(find("RideOverlay").is_visible_in_tree(),"F11 ignored")
    key.keycode=KEY_ESCAPE
    root.push_input(key)
    await process_frame
    check(not find("RideOverlay").is_visible_in_tree(),"Escape ignored")
    find("Immersion").pressed.emit()
    find("Fin").pressed.emit()
    await create_timer(.7).timeout
    check(find("Nav2").button_pressed and not find("RideOverlay").is_visible_in_tree(),"History transition")
    if not failed: print("Night UI passed")
    quit(1 if failed else 0)
