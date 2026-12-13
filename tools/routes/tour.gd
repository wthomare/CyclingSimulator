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
    if OS.get_cmdline_user_args().has("--sample-history"):
        find("Nav4").pressed.emit()
        find("SimulationStats").button_pressed=true
        await create_timer(.8).timeout
        var results=find("Efforts")
        check(results.item_count==2,"Simulated history")
        results.select(1)
        results.item_selected.emit(1)
        await shot("performance")
        find("Nav1").pressed.emit()
        for index in [2,3]:
            find("Workouts").select(index)
            find("PrepareWorkout").pressed.emit()
            await shot("test"+str(index))
            find("Nav0").pressed.emit()
            await shot("preview"+str(index))
            find("Nav1").pressed.emit()
        finish_tour()
        return
    find("Nav1").pressed.emit()
    for item in ["Jersey","Frame"]:
        var selector=find(item)
        check(selector.item_count==6,"Palettes")
        selector.select(1 if item=="Jersey" else 2)
        selector.item_selected.emit(selector.selected)
    await shot("kit")
    find("Nav3").pressed.emit()
    find("Route6").pressed.emit()
    await create_timer(.5).timeout
    for goal in [9,11,10]:
        find("Goal"+str(goal)).pressed.emit()
    await shot("plan")
    check(find("Estimate").visible and find("Goal10").disabled,"Plan")
    find("UndoGoal").pressed.emit()
    await create_timer(.45).timeout
    check(not find("Goal10").disabled and find("Goal11").disabled,"Undo")
    find("Nav0").pressed.emit()
    find("Immersion").pressed.emit()
    await shot("pass")
    check(find("ClimbCard").is_visible_in_tree(),"Climb")
    check(not find("ClimbCard").get_global_rect().intersects(find("MiniMap").get_global_rect()),"HUD")
    var assembly=find("Assembly")
    var view=assembly.get_viewport().get_parent()
    view.set_process(false)
    var rider=assembly.get_child(1)
    var rig=rider.find_child("Skeleton3D",true,false)
    var cleat=-Vector3(0,.077,.105).rotated(Vector3.RIGHT,-.045)
    var error=0.
    for pose in [0.,.5,1.]:
        for i in range(97):
            var a=TAU*i/96.
            rider.Animate(a,pose,0.,2.)
            for s in [-1,1]:
                var bone=rig.find_bone("R_Foot" if s>0 else "L_Foot")
                var expected=Vector3(s*.105,.31+s*.17*cos(a),-s*.17*sin(a))
                error=max(error,(rig.get_bone_global_pose(bone)*cleat).distance_to(expected))
    print("Maximum cleat deviation in m ",error)
    check(error<.002,"Pedal contact")
    view.RotateView(.85)
    view._process(.01)
    rider.Animate(.9,1.,0.,2.)
    assembly.get_child(0).set_motion(0.,.9)
    await shot("stand")
    rider.Animate(.9,0.,1.,2.)
    await shot("aero")
    view.set_process(true)
    find("Immersion").pressed.emit()
    find("Cible").value=240
    find("Depart").pressed.emit()
    await create_timer(3).timeout
    await shot("ride")
    find("Fin").pressed.emit()
    await create_timer(.6).timeout
    check(find("Nav2").button_pressed,"Finish")
    find("Nav4").pressed.emit()
    find("SimulationStats").button_pressed=true
    await create_timer(.8).timeout
    var picker=find("Efforts")
    check(picker.item_count==2,"Simulated activity")
    picker.select(1)
    picker.item_selected.emit(1)
    await shot("stats")
    find("SimulationStats").button_pressed=false
    check(picker.item_count==1,"Real activity")
    find("Nav1").pressed.emit()
    check(find("Workouts").item_count==4,"Training menu")
    print("Tour finished")
    finish_tour()

func finish_tour():
    if failed:
        quit(1)
        return
    # Let RideScreen stop its worker through the same path as a window close.
    screen.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
    await create_timer(10.0).timeout
    push_error("RideScreen did not close")
    quit(2)
