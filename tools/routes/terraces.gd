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
    find("Quality").select(2)
    find("Quality").item_selected.emit(2)
    find("Immersion").pressed.emit()
    await create_timer(.65).timeout
    var view=vp.get_parent()
    var cam=vp.get_camera_3d()
    if OS.get_cmdline_user_args().has("--film"):
        if OS.get_cmdline_user_args().has("--day"):
            find("SolarMode").select(2)
            find("SolarMode").item_selected.emit(2)
            await create_timer(.8).timeout
        var cruise=OS.get_cmdline_user_args().has("--harbour")
        if not cruise:
            find("Cible").value=300
            find("Depart").pressed.emit()
        var sites=["Ferry0","Lagoon","Ferry2","Solstice"]
        var anchors=[]
        for site in sites:
            anchors.append(find(site))
        var start=Time.get_ticks_usec()
        var last=start
        var i=0
        var list=FileAccess.open(folder.path_join("list.txt"),FileAccess.WRITE)
        while Time.get_ticks_usec()-start<22200000:
            if cruise:
                var tick=(Time.get_ticks_usec()-start)/5550000.0
                var shot_index=mini(3,int(tick))
                var local=cam.get_parent().global_transform.affine_inverse()*anchors[shot_index].global_transform
                var fraction=tick-shot_index
                cam.fov=52
                if shot_index%2==0:
                    local.basis=Basis.looking_at(-local.basis.z)
                    cam.position=local*Vector3(7+1.6*fraction,3.8-.9*fraction,14-4*fraction)
                    cam.basis=Basis.looking_at(local*Vector3(0,1.3,-1)-cam.position)
                else:
                    cam.position=local*Vector3(.4,1.7,66-42*fraction)
                    cam.basis=Basis.looking_at(local*Vector3(0,5 if shot_index==1 else 9,0)-cam.position)
            await RenderingServer.frame_post_draw
            var now=Time.get_ticks_usec()
            if now-last<30000: continue
            if i>0: list.store_line("duration %.6f"%((now-last)*.000001))
            var file="frame%04d.jpg"%i
            check(vp.get_texture().get_image().save_jpg(folder.path_join(file),.96)==OK,"Frame")
            list.store_line("file "+file)
            last=now
            i+=1
        list.close()
        if not cruise: find("Fin").pressed.emit()
        await create_timer(1).timeout
    else:
        for mode in [3,1,2]:
            find("SolarMode").select(mode)
            find("SolarMode").item_selected.emit(mode)
            for site in ["Ferry0","Ferry1","Ferry2","Promenade252","Promenade482","EmberQuay","Lagoon","Solstice"]:
                var local=cam.get_parent().global_transform.affine_inverse()*find(site).global_transform
                var quay=site=="EmberQuay"
                cam.position=local*Vector3(0,1.55,16 if quay else 42)
                cam.basis=Basis.looking_at(local*Vector3(9 if quay else 0,3 if quay else 7,0)-cam.position)
                if site.begins_with("Ferry"):
                    # Stay between the Lagune ferry and the edge of the waterside hall.
                    local.basis=Basis.looking_at(-local.basis.z)
                    cam.position=local*(Vector3(-1.54,4.35,-12) if site=="Ferry1" else Vector3(10,3.8,13))
                    cam.basis=Basis.looking_at(local*Vector3(0,1.2,1 if site=="Ferry1" else -2)-cam.position)
                if site.begins_with("Promenade"):
                    var post=find(site).multimesh.get_instance_transform(0)
                    var route=local*post
                    cam.position=route*Vector3(13.5, .82, 9)
                    cam.basis=Basis.looking_at(route*Vector3(12,1.33,-48)-cam.position)
                cam.fov=52
                await create_timer(.38).timeout
                await RenderingServer.frame_post_draw
                var shot_path=folder.path_join(site+"-"+str(mode)+".jpg")
                check(vp.get_texture().get_image().save_jpg(shot_path,.98)==OK,"Capture "+shot_path)
            for preset in [
                ["basin",Vector3(13,-.41,-34),Vector3(6,-1.3,-76),58.],
                ["bridge",Vector3(.32,1.14,4.1),Vector3(1.02,2.1,-13),52.],
                ["canal",Vector3(4.3,1.9,-12),Vector3(18,3,-70),49.],
                ["terrace",Vector3(-1,2.4,1),Vector3(-10,5.4,-12),47.],
                ["fall",Vector3(-2,1.25,-17),Vector3(-9,6.6,-31),48.],
                ["phare",Vector3(0,18,-79),Vector3(5,58,-190),42.],
                ["gardens",Vector3(-5,5.3,-4),Vector3(-10,6,-14),46.]]:
                cam.position=preset[1]
                cam.basis=Basis.looking_at(preset[2]-cam.position)
                cam.fov=preset[3]
                await create_timer(.23).timeout
                await RenderingServer.frame_post_draw
                var path=folder.path_join(preset[0]+"-"+str(mode)+".jpg")
                check(vp.get_texture().get_image().save_jpg(path,.98)==OK,"Capture "+path)
        view.CentreView()
    quit(1 if failed else 0)
