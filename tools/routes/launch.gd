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

func shot(id: String):
    await create_timer(.48).timeout
    await RenderingServer.frame_post_draw
    var image := root.get_texture().get_image()
    check(image != null and image.save_jpg(folder.path_join("night-"+id+".jpg"),.96)==OK,"Capture "+id)

func exercise():
    if not OS.get_cmdline_user_args().has("--ride-smoke") or not FileAccess.file_exists(OS.get_environment("CYCLINGSIMULATOR_DATA_DIR").path_join("isolated-ui-test")):
        quit(3)
        return
    screen=load("res://RideScreen.tscn").instantiate()
    root.add_child(screen)
    await create_timer(1).timeout
    var rider=find("Rider")
    find("Immersion").pressed.emit()
    var vp=rider.get_viewport()
    var view=vp.get_parent()
    view.CentreView()
    view.RotateView(.94)
    var crank=rider.find_child("Crank",true,false)
    var wheel=rider.find_child("RearWheel",true,false)
    var trace=FileAccess.open(folder.path_join("motion.csv"),FileAccess.WRITE)
    trace.store_line("seconds,crank,wheel")
    var file=FileAccess.open(folder.path_join("list.txt"),FileAccess.WRITE)
    find("Cible").value=300
    await create_timer(.65).timeout
    var i=0
    var start=Time.get_ticks_usec()
    var last=start
    find("Depart").pressed.emit()
    while Time.get_ticks_usec()-start<11500000:
        await RenderingServer.frame_post_draw
        var now=Time.get_ticks_usec()
        var t=(now-start)*.000001
        trace.store_line("%.6f,%.6f,%.6f"%[t,-crank.rotation.x,-wheel.rotation.x])
        if now-last<30000: continue
        if i>0: file.store_line("duration %.6f"%((now-last)/1000000.))
        last=now
        var path="frame%04d.jpg"%i
        check(vp.get_texture().get_image().save_jpg(folder.path_join(path),.96)==OK,"Save frame")
        file.store_line("file "+path)
        i+=1
    file.close()
    trace.close()
    print("Recorded start ",i)
    find("Fin").pressed.emit()
    await create_timer(1).timeout
    quit(1 if failed else 0)
