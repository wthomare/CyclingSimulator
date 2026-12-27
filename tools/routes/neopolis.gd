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
    var district=find("Neopolis")
    check(district!=null and district.visible,"District missing")
    var batches=district.find_children("*","MultiMeshInstance3D",true,false)
    var towers=0
    var types={}
    var curtains=0
    var basins=0
    for b in batches:
        if b.multimesh.mesh.resource_path.contains("/spire"):
            types[b.multimesh.mesh.resource_path]=true
            towers+=b.multimesh.instance_count
        if b.name.begins_with("Waterfalls"): curtains+=b.multimesh.instance_count
        if b.name.begins_with("BasinMist"): basins+=b.multimesh.instance_count
    print("Tower variants ",types.size()," water sheets ",curtains," mist ",basins)
    check(types.size()==6 and district.has_node("Observatories"),"Missing architecture")
    check(curtains>10 and curtains==basins,"Cascade/impact mismatch")
    check(district.has_node("CanalMist") and district.find_children("SkyDeck*","MultiMeshInstance3D",false,false).size()>1,"Missing atmospheric or facade batches")
    check(district.find_children("Fern*","MultiMeshInstance3D",false,false).size()>1,"Unplanted banks")
    check(district.has_node("CanalWater"),"Canal water missing")
    check(district.has_node("Phare"),"Observation ring missing")
    print("Tower count ",towers)
    check(towers>140,"District too sparse")
    var canal=find("CanalReflection")
    var water=find("CanalWater")
    var ferry=find("Ferry0")
    var start_ferry=ferry.position
    check(district.find_children("Ferry*","Node3D",false,false).size()==3,"Missing boats")
    check(district.find_children("Promenade*","MultiMeshInstance3D",false,false).size()==5,"Missing transitions")
    var mirror=find("WetReflection")
    var rain=find("DistrictRain")
    var plume=find("TyreSpray")
    check(district.find_children("Metro*","Node3D",false,false).size()==4,"Transit count")
    var cabin=find("Cabin0")
    var other=find("Cabin1")
    var sun=find("Helios")
    check(district.has_node("Lagoon") and district.has_node("Solstice/Helios") and district.has_node("EmberQuay/SkyLine/Cabin0"),"Missing districts")
    var cabin_start=cabin.position
    var sun_start=sun.rotation.z
    var shuttle=find("Shuttle0")
    var last=shuttle.position
    var forward=RenderingServer.get_current_rendering_method()=="forward_plus"
    var quality=find("Quality")
    quality.select(2)
    quality.item_selected.emit(2)
    await create_timer(.48).timeout
    var view=rider.get_viewport().get_parent()
    check(view.is_visible_in_tree(),"Cockpit must start visible")
    check((canal.render_target_update_mode==SubViewport.UPDATE_ALWAYS)==forward,"Starting canal mirror")
    find("Nav4").pressed.emit()
    await create_timer(.3).timeout
    check(not view.is_visible_in_tree(),"Navigation did not hide cockpit")
    print("Hidden mirrors ",mirror.render_target_update_mode," ",canal.render_target_update_mode)
    check(mirror.render_target_update_mode==SubViewport.UPDATE_DISABLED and canal.render_target_update_mode==SubViewport.UPDATE_DISABLED,"Hidden reflection passes")
    var parked=ferry.position
    await create_timer(.25).timeout
    check(ferry.position==parked,"Hidden district is still animated")
    find("Nav0").pressed.emit()
    find("Immersion").pressed.emit()
    await shot("central")
    check(ferry.position!=parked,"District did not resume")
    check(find("SpillwayLight").visible==forward,"Mist lighting quality")
    check(rain.visible and not plume.visible,"Rain or stationary tyre spray")
    check((mirror.render_target_update_mode==SubViewport.UPDATE_ALWAYS)==forward,"Reflection tier")
    if forward:
        var image=canal.get_texture().get_image()
        check(image.get_size()==Vector2i(640,360) and not image.is_invisible(),"Canal capture")
        check(image.save_jpg(folder.path_join("mirror.jpg"),.97)==OK,"Save mirror")
        var main_camera=rider.get_viewport().get_camera_3d()
        var reflected_camera=canal.get_camera_3d()
        check(abs(main_camera.global_position.y+reflected_camera.global_position.y-2*water.global_position.y)<.01,"Incorrect reflection plane")
        check((reflected_camera.cull_mask & water.layers)==0,"Recursive water reflection")
        var support_mask=find("BridgeUnderside").layers
        check((reflected_camera.cull_mask & support_mask)!=0 and (mirror.get_camera_3d().cull_mask & support_mask)==0,"Road mirror under deck")
        var texture=mirror.get_texture().get_image()
        check(texture.get_width()==640 and texture.get_height()==360,"Reflection resolution")
        check(not texture.is_invisible(),"Empty reflection")
    check((canal.render_target_update_mode==SubViewport.UPDATE_ALWAYS)==forward,"Canal reflection tier")
    check(abs(ferry.position.y-water.position.y)<.06 and start_ferry.distance_to(ferry.position)>.001,"Ferry motion")
    check(cabin_start.distance_to(cabin.position)>.001 and abs(sun.rotation.z-sun_start)>.001,"Stopped gondola or dial")
    check(abs(cabin.position.x+other.position.x-36)<.001 and abs(cabin.position.y-other.position.y)<.001,"Gondola alignment")
    check(abs(cabin.position.z-other.position.z)>3 and cabin.position.y>3.65,"Cabin clearance")
    check(shuttle.position.distance_to(last)>2,"Shuttle stopped")
    var clean=rider.get_viewport().get_texture().get_image()
    check(clean.save_jpg(folder.path_join("night-clean.jpg"),.98)==OK,"Raw viewport")
    var train=district.get_node("Metro").get_child(0)
    var previous=train.position
    await shot("train")
    check(previous.distance_to(train.position)>1,"Train stopped")
    find("Cible").value=300
    find("Depart").pressed.emit()
    await create_timer(3).timeout
    await shot("ride")
    find("RideCamera").button_pressed=true
    await shot("bars")
    find("RideCamera").button_pressed=false
    var times=[]
    var t=Time.get_ticks_usec()
    var frames=900 if OS.get_cmdline_user_args().has("--extended") else 300
    for i in range(frames):
        await process_frame
        var now=Time.get_ticks_usec()
        times.append(now-t)
        t=now
    times.sort()
    print("Frames ",frames," median ms ",times[frames/2]/1000.0," P95 ms ",times[int(frames*.95)]/1000.0,
        " FPS ",frames*1000000.0/times.reduce(func(a,b):return a+b)," scale ",rider.get_viewport().scaling_3d_scale)
    check(plume.visible,"Missing tyre spray")
    await shot("street")
    var diag=find("FrameReadout")
    diag.show()
    await create_timer(.8).timeout
    check(diag.text.contains("P99") and diag.text.contains("SQLite") and diag.text.contains("VRAM"),"Diagnostic overlay")
    var choices=find("JunctionChoices")
    check(not choices.visible or not choices.get_global_rect().intersects(diag.get_global_rect()),"F3 covers junction choices")
    await shot("diagnostics")
    diag.hide()
    var weather=find("WeatherMode")
    weather.select(1)
    weather.item_selected.emit(1)
    await create_timer(.45).timeout
    check((canal.render_target_update_mode==SubViewport.UPDATE_ALWAYS)==forward and mirror.render_target_update_mode==SubViewport.UPDATE_DISABLED,"Dry day reflections")
    quality.select(0)
    quality.item_selected.emit(0)
    await create_timer(.3).timeout
    check(canal.render_target_update_mode==SubViewport.UPDATE_DISABLED,"Eco canal mirror")
    check(not find("SpillwayLight").visible,"Volumetric effect leak")
    check(not rain.visible and not plume.visible and mirror.render_target_update_mode==SubViewport.UPDATE_DISABLED,"Eco effect leak")
    find("Fin").pressed.emit()
    await create_timer(1).timeout
    quit(1 if failed else 0)
