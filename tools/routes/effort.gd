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
    var kit=find("RoadArms")
    var jersey
    for i in kit.mesh.get_surface_count():
        var m=kit.get_active_material(i)
        if m is ShaderMaterial and m.shader.resource_path.ends_with("race.gdshader"):
            jersey=m
    var cam=vp.get_camera_3d()
    var director=Director.new()
    director.process_priority=2000
    root.add_child(director)
    find("SolarMode").select(2)
    find("SolarMode").item_selected.emit(2)
    find("WeatherMode").select(1)
    find("WeatherMode").item_selected.emit(1)
    var poses=[
        ["portrait",Vector3(.32,1.43,-1.03),Vector3(0,1.43,-.35),20.],
        ["bras",Vector3(.92,1.16,-.58),Vector3(.2,1.03,-.33),30.],
        ["mollets",Vector3(1.09,.59,.79),Vector3(.04,.53,.04),35.],
        ["dos",Vector3(.77,1.44,.91),Vector3(.03,1.13,-.08),35.]]
    var low=1.
    var high=0.
    var swing=0.
    for stage in ["repos","effort"]:
        if stage=="effort":
            find("Cible").value=350
            find("Depart").pressed.emit()
            var ramp_start=Time.get_ticks_msec()
            while mat.get_shader_parameter("expression").x<.8 and Time.get_ticks_msec()-ramp_start<32000:
                await create_timer(.2).timeout
            print("Effort ",mat.get_shader_parameter("expression"))
        for pose in poses:
            var count=0
            var start=Time.get_ticks_msec()
            while Time.get_ticks_msec()-start<2100:
                await director.ready_to_pose
                cam.position=pose[1]
                cam.basis=Basis.looking_at(pose[2]-cam.position)
                cam.fov=pose[3]
                await RenderingServer.frame_post_draw
                var state=mat.get_shader_parameter("expression")
                check(state.is_finite() and state.y>=0. and state.y<=1.,"Expression limits")
                if stage=="repos": check(state.y<.01,"Resting jaw")
                else:
                    low=min(low,state.y)
                    high=max(high,state.y)
                    swing=max(swing,abs(jersey.get_shader_parameter("left_leg").w-jersey.get_shader_parameter("right_leg").w))
                if Time.get_ticks_msec()-start<220: continue
                if count==0 or (stage=="effort" and count==1 and state.y>.72):
                    var file=stage+"-"+pose[0]+str(count)+".jpg"
                    check(vp.get_texture().get_image().save_jpg(folder.path_join(file),.99)==OK,file)
                    count+=1
                if stage=="repos" or count==2: break
    print("Aperture ",low," to ",high," calf difference ",swing)
    check(high>.57 and high-low>.23 and swing>.05,"Response to effort")
    find("Cible").value=0
    var recovery_start=Time.get_ticks_msec()
    while mat.get_shader_parameter("expression").x>.37 and Time.get_ticks_msec()-recovery_start<32000:
        await create_timer(.2).timeout
    var recovery=mat.get_shader_parameter("expression")
    print("Recovery ",recovery)
    check(recovery.x<.40,"Ventilation recovers")
    find("Fin").pressed.emit()
    await create_timer(1.).timeout
    quit(1 if failed else 0)

class Director extends Node:
    signal ready_to_pose
    func _process(_delta):
        ready_to_pose.emit()
