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
    find("Cible").value=420
    find("Depart").pressed.emit()
    await create_timer(.55).timeout
    var prev=rider.global_position
    var distance=0.
    var start=Time.get_ticks_msec()
    var view=rider.get_viewport().get_parent()
    var marks=[0,18,62,184,314,415,535,600,752,826,986]
    var lengths=[5.,4.,3.,3.,3.,3.,4.,4.,3.,3.,3.]
    var i=0
    var file=FileAccess.open(folder.path_join("list.txt"),FileAccess.WRITE)
    for k in range(marks.size()):
        while distance<marks[k] and Time.get_ticks_msec()-start<155000:
            await process_frame
            distance+=prev.distance_to(rider.global_position)
            prev=rider.global_position
        if k==4: check(not find("DistrictRain").visible,"Rain inside tunnel")
        var clip=Time.get_ticks_usec()
        var last=clip
        print("Travel ",distance," route ",find("RoadTitle").text)
        find("RideCamera").button_pressed=k==2 or k==4
        view.CentreView()
        if k==1: view.RotateView(.61)
        if k==6:
            view.RotateView(1.86)
            view.ZoomView(1.8)
        if k==8:
            view.RotateView(-1.91)
            view.ZoomView(.83)
        while Time.get_ticks_usec()-clip<lengths[k]*1000000:
            await RenderingServer.frame_post_draw
            distance+=prev.distance_to(rider.global_position)
            prev=rider.global_position
            var now=Time.get_ticks_usec()
            if now-last<30000: continue
            if i>0: file.store_line("duration %.6f"%((now-last)/1000000.))
            last=now
            var path="frame%04d.jpg"%i
            rider.get_viewport().get_texture().get_image().save_jpg(folder.path_join(path),.96)
            file.store_line("file "+path)
            i+=1
        file.flush()
    file.close()
    print("Recorded ",i," frames over ",distance)
    find("Fin").pressed.emit()
    await create_timer(1).timeout
    quit(0 if distance>=1000 and not failed else 1)
