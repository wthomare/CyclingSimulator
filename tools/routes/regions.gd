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
    var menu=find("Routes")
    print("Routes ",menu.item_count)
    for i in [0,6,7,8,9,10,11,12,13,14,15,16,17,18]:
        menu.select(i)
        menu.item_selected.emit(i)
        await create_timer(.61).timeout
        await RenderingServer.frame_post_draw
        var name="route%02d.jpg"%i
        check(vp.get_texture().get_image().save_jpg(folder.path_join(name),.97)==OK,name)
        print(i," ",menu.get_item_text(i)," ",rider.global_position)
    quit(1 if failed else 0)
