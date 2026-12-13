extends SceneTree

var screen
var folder := OS.get_environment("CYCLING_ART_OUTPUT")

func _initialize():
    call_deferred("exercise")

func button(id: String):
    return screen.find_child(id,true,false)

func shot(id: String):
    await create_timer(.48).timeout
    await RenderingServer.frame_post_draw
    var image := root.get_texture().get_image()
    if image == null or image.save_jpg(folder.path_join("atlas-"+id+".jpg"),.95) != OK:
        quit(2)

func exercise():
    if not OS.get_cmdline_user_args().has("--ride-smoke") or not FileAccess.file_exists(OS.get_environment("CYCLINGSIMULATOR_DATA_DIR").path_join("isolated-ui-test")):
        quit(3)
        return
    screen=load("res://RideScreen.tscn").instantiate()
    root.add_child(screen)
    await create_timer(1).timeout
    await shot("home")
    button("Depart").pressed.emit()
    await shot("fork")
    button("Exit2").pressed.emit()
    await shot("pick")
    if not button("Exit2").button_pressed:
        quit(6)
        return
    if OS.get_cmdline_user_args().has("--cross"):
        button("Cible").value=300
        var intervals=[]
        var before=Time.get_ticks_usec()
        var start=before
        while before-start<18000000:
            await process_frame
            var now=Time.get_ticks_usec()
            intervals.append(now-before)
            before=now
        intervals.sort()
        print("Cockpit frames ",intervals.size()," p95 ms ",intervals[int(intervals.size()*.95)]/1000.0," RAM MiB ",OS.get_static_memory_usage()/1048576.0)
        await shot("junction")
        var deadline=Time.get_ticks_msec()+18000
        while button("Exit2").is_visible_in_tree() and Time.get_ticks_msec()<deadline:
            await create_timer(.2).timeout
        await create_timer(2).timeout
        await shot("ramp")
        if button("Exit2").is_visible_in_tree() or button("RoadTitle").text!="ALPE D’HUEZ":
            quit(7)
            return
    button("DemiTour").pressed.emit()
    await shot("turn")
    button("Fin").pressed.emit()
    await create_timer(.65).timeout
    button("Nav1").pressed.emit()
    var routes=button("Routes")
    routes.select(6)
    routes.item_selected.emit(6)
    await shot("prep")
    button("Nav3").pressed.emit()
    button("Route19").pressed.emit()
    await shot("horizons")
    if routes.selected != 19 or not button("Route19").is_visible_in_tree():
        quit(10)
        return
    button("Route7").pressed.emit()
    await shot("catalogue")
    if routes.selected != 7:
        quit(5)
        return
    button("Route6").pressed.emit()
    await create_timer(.48).timeout
    button("Goal9").pressed.emit()
    await shot("chain")
    var time_label=button("Estimate")
    var watts=button("ForecastWatts")
    var limit=Time.get_ticks_msec()+4000
    while not time_label.text.contains("km") and Time.get_ticks_msec()<limit:
        await create_timer(.1).timeout
    var initial=time_label.text
    watts.select(watts.get_item_index(310))
    await create_timer(.8).timeout
    if not initial.contains("km") or not time_label.text.contains("km") or initial==time_label.text or button("Cible").value==310:
        push_error("Forecast did not update independently")
        quit(11)
        return
    await shot("prediction")
    button("Depart").pressed.emit()
    await shot("climb")
    button("Nav3").pressed.emit()
    await shot("world")
    if not button("Goal9").button_pressed:
        quit(8)
        return
    button("Goal11").pressed.emit()
    await create_timer(.48).timeout
    if not button("Goal11").button_pressed:
        quit(9)
        return
    button("ReturnRide").pressed.emit()
    await shot("next")
    if routes.item_count!=20 or not routes.disabled or not button("Pause").visible:
        quit(4)
        return
    print("Atlas UI passed")
    quit()
