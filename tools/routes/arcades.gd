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
    find("Immersion").pressed.emit()
    await create_timer(.65).timeout
    var view=vp.get_parent()
    var cam=vp.get_camera_3d()
    var structures=find("NightStructures")
    var batches=structures.find_children("Arcade*","MultiMeshInstance3D",false,false)
    check(batches.size()>=20,"Missing commercial blocks")
    for group in batches:
        check(group.visibility_range_end<=225 and group.multimesh.instance_count>0,"Invalid detail group")
    print("Commercial batches ",batches.size())
    for shot in [[29,.137,"halles"],[29,.16,"interieur"],[29,.113,"entree"],[29,-.15,"retour"],[29,.35,"marche"],[30,.34,"ateliers"],[30,-.55,"docks"],[29,.755,"rue"],[30,.855,"quai"],[30,.186,"pont"]]:
        view.PreviewSegment(shot[0],shot[1])
        await create_timer(.24).timeout
        cam.position=Vector3(.66,1.3,3.8)
        cam.basis=Basis.looking_at(Vector3(.31,1.64,-5)-cam.position)
        cam.fov=61
        if shot[1]<0:
            cam.position=Vector3(0,1.52,-.65)
            cam.basis=Basis.looking_at(Vector3(0,-.08,-1))
            cam.fov=70
        await capture(vp,shot[2])
        # Test clearance at the sampled cross section, in both directions.
        for group in batches:
            if group.global_position.distance_to(rider.global_position)>80: continue
            var local=rider.global_transform.affine_inverse()*group.global_transform
            for i in range(group.multimesh.instance_count):
                var bounds=local*group.multimesh.get_instance_transform(i)*group.multimesh.mesh.get_aabb()
                if bounds.intersects(AABB(Vector3(-3,-.05,-.2),Vector3(6,3,.4))):
                    check(false,"Obstruction "+shot[2]+" "+group.name)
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
