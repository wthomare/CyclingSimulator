extends Node

# Test driver for the normal scene. The installer test supplies a new, isolated data folder.
func _ready() -> void:
    call_deferred("exercise")

func exercise() -> void:
    var folder := OS.get_environment("CYCLINGSIMULATOR_DATA_DIR")
    if folder.is_empty() or not FileAccess.file_exists(folder.path_join("isolated-ui-test")):
        get_tree().quit(2)
        return
    var start := get_parent().find_child("Depart", true, false) as Button
    var pause := get_parent().find_child("Pause", true, false) as Button
    var finish := get_parent().find_child("Fin", true, false) as Button
    if not start or not pause or not finish:
        get_tree().quit(3)
        return
    if OS.get_cmdline_user_args().has("--training-smoke"):
        await exercise_training(folder, start, finish)
        return
    if OS.get_cmdline_user_args().has("--ble-scan-smoke"):
        get_parent().find_child("Nav1",true,false).pressed.emit()
        var scan := get_parent().find_child("Scan", true, false) as Button
        var list := get_parent().find_child("TrainerList", true, false) as OptionButton
        if not scan or not list or not start.disabled:
            get_tree().quit(10)
            return
        scan.pressed.emit()
        var timeout := Time.get_ticks_msec() + 20000
        while scan.disabled and Time.get_ticks_msec() < timeout:
            await get_tree().create_timer(0.1).timeout
        if scan.disabled or not scan.get_parent().get_parent().has_meta("scan_ok") or not start.disabled:
            get_tree().quit(11)
            return
        var scan_result := FileAccess.open(folder.path_join("scan-finished"), FileAccess.WRITE)
        if scan_result == null:
            get_tree().quit(12)
            return
        scan_result.store_line(str(list.item_count - 1))
        scan_result.close()
        get_tree().quit()
        return
    var deadline := Time.get_ticks_msec() + 10000
    while start.disabled and Time.get_ticks_msec() < deadline:
        await get_tree().create_timer(0.1).timeout
    var recovery := OS.get_cmdline_user_args().has("--recover")
    if start.disabled or not pause.disabled or (start.text == "Reprendre") != recovery:
        get_tree().quit(4)
        return
    start.pressed.emit()
    await get_tree().create_timer(2.6).timeout
    if pause.disabled or finish.disabled:
        get_tree().quit(5)
        return
    if not recovery:
        var marker := FileAccess.open(folder.path_join("ready-to-interrupt"), FileAccess.WRITE)
        if marker == null:
            get_tree().quit(6)
            return
        marker.store_line("running")
        marker.close()
        return
    pause.pressed.emit()
    await get_tree().create_timer(0.6).timeout
    if not pause.disabled or finish.disabled:
        get_tree().quit(7)
        return
    finish.pressed.emit()
    await get_tree().create_timer(0.6).timeout
    if start.text != "Démarrer" or not finish.disabled:
        get_tree().quit(8)
        return
    var result := FileAccess.open(folder.path_join("ride-finished"), FileAccess.WRITE)
    if result == null:
        get_tree().quit(9)
        return
    result.store_line("finished")
    result.close()
    get_tree().quit()

func button_with_text(caption: String) -> Button:
    for button in get_parent().find_children("*", "Button", true, false):
        if button.text == caption:
            return button
    return null

func exercise_training(folder: String, start: Button, finish: Button) -> void:
    await get_tree().create_timer(0.7).timeout
    get_parent().find_child("Nav1",true,false).pressed.emit()
    button_with_text("Modifier le profil").pressed.emit()
    var save := button_with_text("Enregistrer le profil")
    if not save.is_visible_in_tree() or not start.is_visible_in_tree():
        get_tree().quit(24)
        return
    var values := [175, 70, 200, 50, 180]
    var fields := save.get_parent().find_children("*", "SpinBox", true, false)
    for i in range(values.size()):
        fields[i].value = values[i]
    save.pressed.emit()
    await get_tree().create_timer(0.6).timeout
    var prepare := button_with_text("Préparer la séance")
    var plans := prepare.get_parent().get_child(0) as OptionButton
    plans.select(1)
    prepare.pressed.emit()
    await get_tree().create_timer(0.6).timeout
    get_parent().find_child("Nav3",true,false).pressed.emit()
    get_parent().find_child("Route9",true,false).pressed.emit()
    await get_tree().create_timer(0.6).timeout
    var routes := get_parent().find_child("Routes",true,false) as OptionButton
    if routes.item_count != 20 or routes.selected != 9:
        get_tree().quit(27)
        return
    var goal := get_parent().find_child("Goal9",true,false) as Button
    goal.pressed.emit()
    await get_tree().create_timer(.6).timeout
    start.pressed.emit()
    await get_tree().create_timer(2.6).timeout
    var intensity := button_with_text("+1 %")
    if not intensity.is_visible_in_tree() or finish.disabled:
        get_tree().quit(21)
        return
    intensity.pressed.emit()
    var immersion := get_parent().find_child("Immersion",true,false) as Button
    var overlay := get_parent().find_child("RideOverlay",true,false)
    immersion.pressed.emit()
    await get_tree().create_timer(.4).timeout
    if not overlay.is_visible_in_tree() or not intensity.is_visible_in_tree() or not finish.is_visible_in_tree() or not button_with_text("Arrêter l’ERG").is_visible_in_tree():
        get_tree().quit(31)
        return
    immersion.pressed.emit()
    await get_tree().create_timer(.3).timeout
    if overlay.is_visible_in_tree() or not intensity.is_visible_in_tree() or not finish.is_visible_in_tree():
        get_tree().quit(32)
        return
    var road := get_parent().find_child("RoadTitle",true,false) as Label
    if not routes.disabled or road.text != "GALIBIER" or not goal.button_pressed:
        get_tree().quit(28)
        return
    get_parent().find_child("DemiTour",true,false).pressed.emit()
    await get_tree().create_timer(.6).timeout
    if finish.disabled or road.text != "GALIBIER" or goal.button_pressed:
        get_tree().quit(29)
        return
    var rider := get_tree().root.find_child("Rider", true, false)
    var scene_camera := rider.get_viewport().get_camera_3d()
    var stage := rider.get_viewport().get_parent().get_parent()
    var rear := scene_camera.position
    var drag := InputEventMouseMotion.new()
    drag.button_mask = MOUSE_BUTTON_MASK_LEFT
    drag.relative = Vector2(-175, 0)
    stage.gui_input.emit(drag)
    var zoom := InputEventMouseButton.new()
    zoom.button_index = MOUSE_BUTTON_WHEEL_UP
    zoom.pressed = true
    zoom.factor = 6
    stage.gui_input.emit(zoom)
    await get_tree().process_frame
    await get_tree().process_frame
    if scene_camera.position.is_equal_approx(rear) or scene_camera.fov > 37:
        get_tree().quit(25)
        return
    var centre := InputEventMouseButton.new()
    centre.button_index = MOUSE_BUTTON_LEFT
    centre.pressed = true
    centre.double_click = true
    stage.gui_input.emit(centre)
    await get_tree().process_frame
    await get_tree().process_frame
    if not scene_camera.position.is_equal_approx(rear):
        get_tree().quit(26)
        return
    button_with_text("Vue guidon").button_pressed = true
    finish.pressed.emit()
    await get_tree().create_timer(0.6).timeout
    var upload := button_with_text("Synchroniser cette sortie")
    if upload.disabled or not upload.is_visible_in_tree():
        get_tree().quit(22)
        return
    upload.pressed.emit()
    await get_tree().create_timer(0.6).timeout
    if not upload.disabled:
        get_tree().quit(23)
        return
    var comparison := get_parent().find_child("Comparison",true,false)
    if comparison.get_child_count() < 14:
        get_tree().quit(33)
        return
    get_parent().find_child("Nav5",true,false).pressed.emit()
    await get_tree().create_timer(.4).timeout
    var item := get_parent().find_child("DeliveryRide",true,false) as OptionButton
    if item.item_count < 1 or not item.is_visible_in_tree() or not get_parent().find_child("SendStrava",true,false).disabled or not get_parent().find_child("SendTredict",true,false).disabled:
        get_tree().quit(34)
        return
    get_parent().find_child("Nav4",true,false).pressed.emit()
    var title := get_parent().find_child("AnalysisTitle",true,false) as Label
    var efforts := get_parent().find_child("Efforts",true,false) as OptionButton
    get_parent().find_child("SimulationStats",true,false).button_pressed = true
    var limit := Time.get_ticks_msec() + 5000
    while efforts.item_count < 2 and Time.get_ticks_msec() < limit:
        await get_tree().create_timer(.1).timeout
    if efforts.item_count < 2 or not title.text.begins_with("CHARGE"):
        get_tree().quit(35)
        return
    efforts.select(1)
    efforts.item_selected.emit(1)
    if not title.text.begins_with("RÉGULARITÉ"):
        get_tree().quit(36)
        return
    var done := FileAccess.open(folder.path_join("training-finished"), FileAccess.WRITE)
    done.store_line("finished offline")
    done.close()
    get_tree().quit()
