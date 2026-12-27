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
    await create_timer(.8).timeout
    find("Nav3").pressed.emit()
    await create_timer(.48).timeout
    find("Route23").pressed.emit()
    await capture(root,"plan")
    check(find("Routes").selected==23,"Canopy missing from catalogue")
    find("Nav0").pressed.emit()
    find("Immersion").pressed.emit()
    await create_timer(.65).timeout
    if OS.get_cmdline_user_args().has("--climb"):
        find("Cible").value=300
        find("Depart").pressed.emit()
        await create_timer(2).timeout
        check(find("RoadTitle").text=="CANOPÉE","Canopy start")
        await capture(root,"depart")
        await create_timer(16).timeout
        await capture(root,"chrono")
        check(find("SectionWatch").is_visible_in_tree(),"Timed climb not visible")
        find("Fin").pressed.emit()
        await create_timer(.8).timeout
        quit(1 if failed else 0)
        return
    var view=vp.get_parent()
    var cam=vp.get_camera_3d()
    var structures=find("NightStructures")
    var batches=structures.find_children("Arcade*","MultiMeshInstance3D",false,false)
    check(batches.size()>=20,"Missing commercial blocks")
    for group in batches:
        check(group.visibility_range_end<=225 and group.multimesh.instance_count>0,"Invalid detail group")
    print("Commercial batches ",batches.size())
    var length=4485.638
    if OS.get_cmdline_user_args().has("--film"):
        await film(view,vp,cam,length)
        quit(1 if failed else 0)
        return
    for shot in [[20,"plaza"],[380,"tour"],[690,"montee"],[1290,"haut"],[1740,"arrivee"],[1920,"jardin"],[2076,"arche"],[2190,"pont"],[2272,"vue"],[2450,"terrasse"],[2480,"belvedere"],[2020,"survol"],[2980,"descente"],[3770,"retour"],[-2330,"guidon"]]:
        view.PreviewSegment(31,shot[0]/length)
        await create_timer(.25).timeout
        cam.position=Vector3(1.02,2.1,4.52)
        cam.basis=Basis.looking_at(Vector3(.21,1.3,-.5)-cam.position)
        cam.fov=53
        if shot[0]==2272:
            cam.position=Vector3(2.5,1.68,-.69)
            cam.basis=Basis.looking_at(Vector3(.94,-.17,-.35))
            cam.fov=75
        if shot[0]==2020:
            cam.position=Vector3(-19,17,28)
            cam.basis=Basis.looking_at(Vector3(9,-2,-37)-cam.position)
            cam.fov=61
        if shot[0]<0:
            cam.position=Vector3(0,1.52,-.65)
            cam.basis=Basis.looking_at(Vector3(0,-.08,-1))
            cam.fov=70
        await capture(vp,shot[1])
        # Test clearance at the sampled cross section, in both directions.
        for group in batches:
            if group.global_position.distance_to(rider.global_position)>80: continue
            var local=rider.global_transform.affine_inverse()*group.global_transform
            for i in range(group.multimesh.instance_count):
                var bounds=local*group.multimesh.get_instance_transform(i)*group.multimesh.mesh.get_aabb()
                if bounds.intersects(AABB(Vector3(-3,-.05,-.2),Vector3(6,3,.4))):
                    check(false,"Obstruction "+shot[1]+" "+group.name)
                    break
    find("Quality").select(0)
    find("Quality").item_selected.emit(0)
    await create_timer(.45).timeout
    check(not structures.visible,"Arcades still enabled in Eco")
    quit(1 if failed else 0)

func capture(vp,id):
    await create_timer(.65).timeout
    await RenderingServer.frame_post_draw
    check(vp.get_texture().get_image().save_jpg(folder.path_join(id+".jpg"),.97)==OK,id)
    print(id)

# Camera survey of the climb, independent of trainer power or ride data.
func film(view,vp,cam,length):
    var list=FileAccess.open(folder.path_join("list.txt"),FileAccess.WRITE)
    var index=0
    var prev=0
    for shot in [[370,438,0],[1380,1455,0],[1885,1980,0],[2064,2138,0],[2240,2290,1],[2420,2491,0],[2030,2080,2],[3520,3630,0]]:
        view.PreviewSegment(31,shot[0]/length)
        await create_timer(.48).timeout
        var start=Time.get_ticks_usec()
        var t=0.0
        while t<1.:
            t=clampf((Time.get_ticks_usec()-start)/4600000.,0.,1.)
            view.PreviewSegment(31,lerpf(shot[0],shot[1],t)/length)
            cam.position=Vector3(0,1.56,-.92)
            var aim=Vector3(0,.01,-1)
            cam.fov=67
            if shot[2]==1:
                cam.position=Vector3(2.45,1.71,-.92)
                aim=Vector3(.78,-.13,-.65).lerp(Vector3(1,-.28,-.16),smoothstep(0.,1.,t))
            if shot[2]==2:
                cam.position=Vector3(-19,18+t*5,28)
                aim=Vector3(9,-2,-37)-cam.position
                cam.fov=61
            cam.basis=Basis.looking_at(aim)
            await RenderingServer.frame_post_draw
            var now=Time.get_ticks_usec()
            if now-prev<30000: continue
            if index>0: list.store_line("duration %.6f"%minf(.12,(now-prev)*.000001))
            var file="frame%04d.jpg"%index
            check(vp.get_texture().get_image().save_jpg(folder.path_join(file),.95)==OK,file)
            list.store_line("file "+file)
            prev=now
            index+=1
        print(shot[0]," ",index)
    list.close()
