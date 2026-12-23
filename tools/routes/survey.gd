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

func exercise():
    if not OS.get_cmdline_user_args().has("--ride-smoke") or not FileAccess.file_exists(OS.get_environment("CYCLINGSIMULATOR_DATA_DIR").path_join("isolated-ui-test")):
        quit(3)
        return
    screen=load("res://RideScreen.tscn").instantiate()
    root.add_child(screen)
    await create_timer(1).timeout
    var rider=find("Rider")
    var vp=rider.get_viewport()
    find("Quality").select(2)
    find("Quality").item_selected.emit(2)
    find("Immersion").pressed.emit()
    await create_timer(.65).timeout
    var view=vp.get_parent()
    var cam=vp.get_camera_3d()
    find("SolarMode").select(1)
    find("SolarMode").item_selected.emit(1)
    var scenery=find("Landscapes")
    for link in range(28):
        view.PreviewSegment(link,.435 if link in [12,13,15,16,18,19,21,22] else .315)
        await create_timer(.11).timeout
        cam.position=Vector3(.66,1.3,3.8)
        cam.basis=Basis.looking_at(Vector3(.31,1.64,-5)-cam.position)
        cam.fov=61
        await create_timer(.31).timeout
        await RenderingServer.frame_post_draw
        var rock=scenery.get_node("Rock").multimesh.visible_instance_count
        var ridge=scenery.get_node("Ridge").multimesh.visible_instance_count
        var bluff=scenery.get_node("Bluff").multimesh.visible_instance_count
        var fir=scenery.get_node("Fir").multimesh.visible_instance_count
        check(ridge>0 and bluff>0,"Missing rock profiles on link "+str(link))
        if link in [10,11,26]: check(fir>0,"Missing alpine forest")
        var lamps=scenery.get_node("Steel").multimesh.visible_instance_count
        print("Segment ",link," rocks ",rock," details ",lamps," ",rider.global_position)
        check(rock>0 and lamps>0,"Missing scenery on link "+str(link))
        var name="link%02d.jpg"%link
        check(vp.get_texture().get_image().save_jpg(folder.path_join(name),.97)==OK,name)
    find("Quality").select(0)
    find("Quality").item_selected.emit(0)
    await create_timer(.3).timeout
    check(not scenery.visible,"Eco leak")
    quit(1 if failed else 0)
