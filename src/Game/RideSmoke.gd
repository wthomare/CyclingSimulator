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
    if OS.get_cmdline_user_args().has("--ble-scan-smoke"):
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
