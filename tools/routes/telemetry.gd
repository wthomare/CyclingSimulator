extends SceneTree

# Use a new isolated profile. No BLE or external synchronization.
var screen

func _initialize():
    call_deferred("exercise")

func find(id: String):
    return screen.find_child(id,true,false)

func exercise():
    var folder=OS.get_environment("CYCLINGSIMULATOR_DATA_DIR")
    if folder.is_empty() or not OS.get_cmdline_user_args().has("--ride-smoke") or not FileAccess.file_exists(folder.path_join("isolated-ui-test")) or FileAccess.file_exists(folder.path_join("activities.sqlite3")):
        quit(3)
        return
    var seconds=clampi(OS.get_environment("CYCLING_TEST_SECONDS").to_int(),120,14400)
    screen=load("res://RideScreen.tscn").instantiate()
    root.add_child(screen)
    await create_timer(1.5).timeout
    find("Quality").select(2)
    find("Quality").item_selected.emit(2)
    find("Immersion").pressed.emit()
    find("Cible").value=280
    find("Depart").pressed.emit()
    var deadline=Time.get_ticks_msec()+8000
    while not find("WheelTrails").visible and Time.get_ticks_msec()<deadline:
        await create_timer(.1).timeout
    if not find("WheelTrails").visible:
        quit(4)
        return
    var diag=find("FrameReadout")
    diag.show()
    var start=Time.get_ticks_usec()
    var last=start
    var report=start
    var times=PackedInt64Array()
    var i=0
    while last-start<seconds*1000000:
        await process_frame
        var now=Time.get_ticks_usec()
        times.append(now-last)
        last=now
        if now-start<mini((i+1)*30000000,seconds*1000000): continue
        times.sort()
        print("WINDOW s=",int((now-start)*.000001)," FPS=",snappedf(times.size()*1000000./(now-report),.01)," p95_ms=",times[int(.95*times.size())]/1000.," p99_ms=",times[int(.99*times.size())]/1000.," ",diag.text.replace("\n"," / "))
        times.clear()
        report=now
        i+=1
        find("Cible").value=210 if i%2 else 280
    var measured=diag.text.contains("SQLite")
    find("Fin").pressed.emit()
    await create_timer(1.2).timeout
    if not measured or find("Pause").is_visible_in_tree():
        quit(5)
        return
    screen.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
    await create_timer(10).timeout
    quit(6)
