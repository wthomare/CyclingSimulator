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
    await capture(root,"estuaire")
    find("Immersion").pressed.emit()
    await create_timer(.5).timeout
    find("Nav3").pressed.emit()
    await create_timer(.4).timeout
    find("WorldMap").button_pressed=true
    await capture(root,"map")
    find("WorldMap").button_pressed=false
    find("Route22").pressed.emit()
    await capture(root,"plan")
    find("Nav0").pressed.emit()
    find("Immersion").pressed.emit()
    await create_timer(.65).timeout
    var view=vp.get_parent()
    var cam=vp.get_camera_3d()
    for shot in [[3,.982,"metro"],[3,.996,"lagune"],[0,.008,"canal"],[28,.037,"porte"],[28,.24,"avenue"],[28,.94,"place"],[29,.137,"halles"],[29,.16,"interieur"],[30,.159,"pont"],[30,.186,"tablier"],[29,.273,"tunnel"],[29,.113,"entree"],[30,.14,"approche"],[30,-.217,"retour"],[29,-.181,"retour-halles"]]:
        view.PreviewSegment(shot[0],shot[1])
        await create_timer(.24).timeout
        if shot[0]<28:
            await capture(vp,shot[2])
            continue
        cam.position=Vector3(.66,1.3,3.8)
        cam.basis=Basis.looking_at(Vector3(.31,1.64,-5)-cam.position)
        cam.fov=61
        if shot[1]<0:
            cam.position=Vector3(0,1.52,-.65)
            cam.basis=Basis.looking_at(Vector3(0,-.08,-1))
            cam.fov=70
        await capture(vp,shot[2])
    find("Immersion").pressed.emit()
    await create_timer(.4).timeout
    find("Routes").select(0)
    find("Routes").item_selected.emit(0)
    await create_timer(.5).timeout
    find("Depart").pressed.emit()
    await create_timer(.65).timeout
    check(find("Exit4").is_visible_in_tree(),"Sortie de ville introuvable")
    find("Exit4").pressed.emit()
    await create_timer(.45).timeout
    check(find("Exit4").button_pressed,"Choix de la ville non mémorisé")
    quit(1 if failed else 0)

func capture(vp,id):
    await create_timer(.65).timeout
    await RenderingServer.frame_post_draw
    check(vp.get_texture().get_image().save_jpg(folder.path_join(id+".jpg"),.97)==OK,id)
    print(id)
