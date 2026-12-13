extends SceneTree

# Exercise the normal UI, exclusively against a fresh virtual profile.
var folder := OS.get_environment("CYCLINGSIMULATOR_DATA_DIR")
var screen: Node

func _initialize():
    call_deferred("exercise")

func find_control(id: String) -> Control:
    return screen.find_child(id, true, false) as Control

func capture(name: String):
    await RenderingServer.frame_post_draw
    var image := root.get_texture().get_image()
    if image == null or image.is_empty() or image.save_jpg(folder.path_join(name+".jpg"), .96) != OK:
        quit(4)

func exercise():
    if not OS.get_cmdline_user_args().has("--ride-smoke") or folder.is_empty() or not FileAccess.file_exists(folder.path_join("isolated-ui-test")) or FileAccess.file_exists(folder.path_join("activities.sqlite3")):
        quit(2)
        return
    screen = load("res://RideScreen.tscn").instantiate()
    root.add_child(screen)
    await create_timer(1.0).timeout
    find_control("Nav1").pressed.emit()
    var difficulty := find_control("GradeDifficulty") as SpinBox
    if difficulty.value != 25 or not difficulty.is_visible_in_tree():
        quit(5)
        return
    find_control("Nav3").pressed.emit()
    find_control("Route13").pressed.emit()
    await create_timer(.6).timeout
    var start := find_control("Depart") as Button
    if start.disabled:
        quit(6)
        return
    start.pressed.emit()
    await create_timer(1.5).timeout
    find_control("Immersion").pressed.emit()
    await create_timer(10.0).timeout
    await capture("route")
    var rider := screen.find_child("Rider",true,false)
    var cam := rider.get_viewport().get_camera_3d()
    var assembly := rider.find_child("Assembly",true,false)
    var rig := assembly.find_child("Skeleton3D",true,false) as Skeleton3D
    var cleat := -Vector3(0,.077,.105).rotated(Vector3.RIGHT,-.045)
    var worst := 0.0
    for frame in range(120):
        await process_frame
        for side in ["L","R"]:
            var ankle := rig.get_bone_global_pose(rig.find_bone(side+"_Foot"))
            var pedal := assembly.find_child("PedalLeft" if side=="L" else "PedalRight",true,false) as Node3D
            worst=maxf(worst,(rig.global_transform*ankle*cleat).distance_to(pedal.global_position))
    print("Maximum cleat deviation (m) ",worst)
    if worst>.002:
        quit(7)
        return
    for button in screen.find_children("*","Button",true,false):
        if button.text=="Vue guidon":
            button.button_pressed=true
            break
    await create_timer(.5).timeout
    if cam.position.z>.2:
        quit(8)
        return
    await capture("guidon")
    var upper := assembly.find_child("RoadUpper",true,false) as MeshInstance3D
    var legs := assembly.find_child("RoadLower",true,false) as MeshInstance3D
    var arms := assembly.find_child("RoadArms",true,false) as MeshInstance3D
    var kit: ShaderMaterial
    for i in arms.mesh.get_surface_count():
        if arms.get_active_material(i) is ShaderMaterial:
            kit=arms.get_active_material(i)
    for i in 12:
        await create_timer(.15).timeout
        if upper.visible or legs.visible or not arms.visible or not kit or not kit.get_shader_parameter("handlebar_view"):
            quit(10)
            return
        if i%3==0:
            await capture("guidon"+str(i))
    find_control("RideCamera").button_pressed=false
    await create_timer(.3).timeout
    if not upper.visible or not legs.visible or kit.get_shader_parameter("handlebar_view"):
        quit(11)
        return
    find_control("Fin").pressed.emit()
    await create_timer(.7).timeout
    find_control("Nav4").pressed.emit()
    find_control("SimulationStats").button_pressed=true
    await create_timer(.8).timeout
    var efforts := find_control("Efforts") as OptionButton
    if efforts.item_count!=2:
        quit(9)
        return
    efforts.select(1)
    efforts.item_selected.emit(1)
    await capture("bilan")
    print("RIDE_PASS")
    screen.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
    await create_timer(10.0).timeout
    push_error("RideScreen did not close")
    quit(10)
