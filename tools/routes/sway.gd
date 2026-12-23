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
    var vp=rider.get_viewport()
    var assembly=rider.get_node("Assembly")
    var avatar=assembly.get_child(1)
    var rig=avatar.find_child("Skeleton3D",true,false)
    var head=rig.find_bone("Head")
    var hip=rig.find_bone("Pelvis")
    find("Immersion").pressed.emit()
    find("Quality").select(2)
    find("Quality").item_selected.emit(2)
    find("Cible").value=350
    find("Depart").pressed.emit()
    await create_timer(13).timeout
    var file=FileAccess.open(folder.path_join("list.txt"),FileAccess.WRITE)
    var trace=FileAccess.open(folder.path_join("trace.csv"),FileAccess.WRITE)
    trace.store_line("time,stand,bank,hip_x,hip_y,head_x,head_y,crank")
    var start=Time.get_ticks_usec()
    var last=start
    var i=0
    var crank=rider.find_child("Crank",true,false)
    var peak=0.
    var reduced=false
    while Time.get_ticks_usec()-start<18000000:
        await RenderingServer.frame_post_draw
        var now=Time.get_ticks_usec()
        var t=(now-start)*.000001
        if t>=9.5 and not reduced:
            find("Cible").value=140
            reduced=true
        var pelvis=assembly.transform*rig.get_bone_global_pose(hip)*Vector3(0,1.005,.148)
        var face=assembly.transform*rig.get_bone_global_pose(head)*Vector3(0,1.486,-.328)
        peak=maxf(peak,avatar.StandingAmount)
        trace.store_line("%.6f,%.6f,%.6f,%.6f,%.6f,%.6f,%.6f,%.6f"%[t,avatar.StandingAmount,assembly.rotation.z,pelvis.x,pelvis.y,face.x,face.y,-crank.rotation.x])
        if now-last<30000: continue
        if i>0: file.store_line("duration %.6f"%((now-last)*.000001))
        var path="frame%04d.jpg"%i
        var image=vp.get_texture().get_image()
        check(image.save_jpg(folder.path_join(path),.95)==OK,"Save frame")
        file.store_line("file "+path)
        last=now
        i+=1
    trace.close()
    file.close()
    print("Peak stand ",peak," end ",avatar.StandingAmount," frames ",i)
    check(peak>.7 and avatar.StandingAmount<.15,"Stand / sit")
    find("Fin").pressed.emit()
    await create_timer(1).timeout
    quit(1 if failed else 0)
