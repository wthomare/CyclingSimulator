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
    find("Immersion").pressed.emit()
    await create_timer(.65).timeout
    var face=find("Portrait")
    var mat
    for i in face.mesh.get_surface_count():
        var m=face.get_active_material(i)
        if m is ShaderMaterial and m.shader.resource_path.ends_with("complexion.gdshader"):
            mat=m
    var cam=vp.get_camera_3d()
    var avatar=rider.get_node("Assembly").get_child(1)
    var director=Director.new()
    director.process_priority=2000
    root.add_child(director)
    find("Cible").value=185
    find("Depart").pressed.emit()
    var blink=0
    var swallow=0
    var impact=0.
    var last=Vector4.ZERO
    var start=Time.get_ticks_msec()
    var film=OS.get_cmdline_user_args().has("--film")
    var list=FileAccess.open(folder.path_join("list.txt"),FileAccess.WRITE) if film else null
    var prev=0
    var index=0
    var asked=false
    while Time.get_ticks_msec()-start<16500:
        await director.ready_to_pose
        if not asked and Time.get_ticks_msec()-start>4500:
            avatar.RequestDrink()
            asked=true
        cam.position=Vector3(.32,1.44,-1.13)
        cam.basis=Basis.looking_at(Vector3(0,1.44,-.35)-cam.position)
        cam.fov=22 if avatar.Drinking else 16
        if film:
            var t=(Time.get_ticks_msec()-start)*.001
            var zoom=smoothstep(3.,6.,t)*(1.-smoothstep(11.,15.,t))
            cam.position=Vector3(.32,1.44,-1.13).lerp(Vector3(.83,1.44,-.87),zoom)
            cam.basis=Basis.looking_at(Vector3(0,1.44-.065*zoom,-.35)-cam.position)
            cam.fov=17+15*zoom
        await RenderingServer.frame_post_draw
        var now=Time.get_ticks_usec()
        if film and now-prev>=30000:
            if index>0: list.store_line("duration %.6f"%((now-prev)*.000001))
            var file="frame%04d.jpg"%index
            check(vp.get_texture().get_image().save_jpg(folder.path_join(file),.96)==OK,"Frame")
            list.store_line("file "+file)
            prev=now
            index+=1
        var motion=mat.get_shader_parameter("secondary")
        check(motion.is_finite() and motion.x>=0 and motion.x<=1 and motion.y>=0 and motion.y<=1,"Invalid secondary motion")
        impact=max(impact,abs(motion.z))
        var name=""
        if motion.x>.9 and last.x<=.9:
            blink+=1
            name="blink"+str(blink)
        if motion.y>.9 and last.y<=.9:
            swallow+=1
            check(avatar.Drinking,"Swallow out of sequence")
            name="sip"
        if name!="":
            check(vp.get_texture().get_image().save_jpg(folder.path_join(name+".jpg"),.99)==OK,name)
        last=motion
    if film: list.close()
    print("Blinks ",blink," swallow ",swallow," impulse ",impact)
    check(blink>=2 and swallow==1 and impact>.001,"Secondary response")
    find("Fin").pressed.emit()
    await create_timer(1.).timeout
    quit(1 if failed else 0)

class Director extends Node:
    signal ready_to_pose
    func _process(_delta):
        ready_to_pose.emit()
