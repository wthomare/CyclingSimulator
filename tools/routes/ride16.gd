extends SceneTree

var screen
var folder := OS.get_environment("CYCLINGSIMULATOR_DATA_DIR")
var failed := false

func _initialize():
    call_deferred("exercise")

func find(id):
    return screen.find_child(id,true,false)

func check(ok, detail):
    if not ok:
        push_error(detail)
        failed=true

func shot(id):
    await create_timer(.48).timeout
    await RenderingServer.frame_post_draw
    var image := root.get_texture().get_image()
    check(image != null and image.save_jpg(folder.path_join(id+".jpg"),.95)==OK,id)

func key(code):
    var event=InputEventKey.new()
    event.keycode=code
    event.pressed=true
    Input.parse_input_event(event)
    await process_frame
    event=event.duplicate()
    event.pressed=false
    Input.parse_input_event(event)
    await process_frame

func exercise():
    if not OS.get_cmdline_user_args().has("--ride-smoke") or folder.is_empty() or not FileAccess.file_exists(folder.path_join("isolated-ui-test")):
        quit(3)
        return
    screen=load("res://RideScreen.tscn").instantiate()
    root.add_child(screen)
    await create_timer(1.3).timeout
    find("Nav1").pressed.emit()
    find("BikeKit").select(2)
    find("BikeKit").item_selected.emit(2)
    find("Pacer").button_pressed=true
    find("PaceTarget").value=28
    await shot("preparation")
    find("Nav0").pressed.emit()
    var camera=find("Rider").get_viewport().get_camera_3d()
    for i in [0,1,2]:
        find("Quality").select(i)
        find("Quality").item_selected.emit(i)
        await process_frame
        check(camera.far==1700+i*850,"distance")
        check(find("Sunlight").shadow_enabled==(i>0),"shadow")
    find("Cible").value=220
    find("Depart").pressed.emit()
    await create_timer(2.4).timeout
    check(find("BikeKit").disabled and find("RoadPhysics").text.contains("AÉRO"),"kit")
    check(find("PaceBeacon").visible and find("PaceBeacon").mesh.get_surface_count()==1,"meneur")
    await shot("cockpit")
    find("Immersion").pressed.emit()
    await shot("immersion")
    await key(KEY_V)
    await shot("visage")
    check(find("Visage")!=null and camera.fov==34,"visage")
    await key(KEY_V)
    await create_timer(.15).timeout
    check(camera.fov!=34,"retour caméra")
    await key(KEY_F4)
    await shot("squelette")
    check(find("Anatomy").visible and not find("RoadArms").visible,"squelette")
    await key(KEY_F4)
    await shot("muscles")
    check(find("Fibres").multimesh.visible_instance_count==32,"muscles")
    await key(KEY_F4)
    check(not find("Anatomy").visible and find("RoadArms").visible,"peau")
    var dock=find("Bidon").transform
    await key(KEY_B)
    await create_timer(1.2).timeout
    await shot("bidon")
    check(not find("Bidon").transform.is_equal_approx(dock),"bidon")
    find("Pause").pressed.emit()
    await create_timer(.6).timeout
    find("Fin").pressed.emit()
    await create_timer(.75).timeout
    check(not find("BikeKit").disabled,"fin")
    print("RIDE16 ", "FAIL" if failed else "OK")
    quit(1 if failed else 0)
