extends SceneTree

var screen
var failed=false

func _initialize():
    call_deferred("run")

func find(id):
    return screen.find_child(id,true,false)

func check(ok,msg):
    if not ok:
        push_error(msg)
        failed=true

func shot(name):
    await create_timer(.48).timeout
    await RenderingServer.frame_post_draw
    check(root.get_texture().get_image().save_jpg(OS.get_environment("CYCLING_ART_OUTPUT").path_join(name+".jpg"),.95)==OK,name)

func run():
    if not OS.get_cmdline_user_args().has("--ride-smoke") or not FileAccess.file_exists(OS.get_environment("CYCLINGSIMULATOR_DATA_DIR").path_join("isolated-ui-test")):
        quit(3)
        return
    screen=load("res://RideScreen.tscn").instantiate()
    root.add_child(screen)
    await create_timer(.9).timeout
    check(find("Depart").text=="Reprendre","Missing virtual checkpoint")
    if failed:
        quit(2)
        return
    find("Immersion").pressed.emit()
    find("Cible").value=300
    await shot("approach")
    find("Depart").pressed.emit()
    var end=Time.get_ticks_msec()+18000
    while not find("Milestone").visible and Time.get_ticks_msec()<end:
        await create_timer(.1).timeout
    check(find("Milestone").visible and not find("ClimbCard").visible,"Summit")
    check("SOMMET" in find("Milestone").get_child(0).text,"Incorrect milestone")
    await shot("summit")
    await create_timer(6).timeout
    check(not find("Milestone").visible,"Stale milestone")
    await shot("descent")
    find("Pause").pressed.emit()
    await create_timer(.8).timeout
    check(not find("WheelTrails").visible,"Trails remain")
    print("Summit check ",find("RoadTitle").text)
    quit(1 if failed else 0)
