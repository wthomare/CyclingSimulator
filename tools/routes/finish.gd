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
    var atlas=load("res://rider/dermis.png")
    check(atlas.get_width()==1024 and atlas.get_height()==1024 and atlas.get_image().has_mipmaps(),"Dermis resolution and mipmaps")
    for part in ["RoadArms","RoadLower","Portrait"]:
        var node=find(part)
        var bound=false
        for i in node.mesh.get_surface_count():
            var material=node.get_active_material(i)
            if material is ShaderMaterial and material.shader.resource_path.get_file() in ["race.gdshader","complexion.gdshader"]:
                bound=material.get_shader_parameter("dermis")==atlas
        check(bound,"Missing skin layer on "+part)
    var view=vp.get_parent()
    var cam=vp.get_camera_3d()
    if OS.get_cmdline_user_args().has("--film"):
        await film(cam,vp)
        quit(1 if failed else 0)
        return
    for mode in [2,3]:
        for control in ["SolarMode","WeatherMode"]:
            var index=mode if control=="SolarMode" else mode-1
            find(control).select(index)
            find(control).item_selected.emit(index)
        await create_timer(.8).timeout
        for preset in [
            ["face",Vector3(.58,1.43,-1.03),Vector3(0,1.44,-.32),20.],
            ["arm",Vector3(.98,1.13,-.54),Vector3(.20,1.02,-.34),24.],
            ["cheek",Vector3(.35,1.46,-.57),Vector3(.03,1.435,-.34),16.],
            ["forearm",Vector3(.73,1.12,-.31),Vector3(.21,1.007,-.295),19.],
            ["calf",Vector3(.86,.64,.42),Vector3(.1,.62,.09),23.],
            ["legs",Vector3(1.11,.65,.51),Vector3(.08,.57,.03),35.],
            ["kit",Vector3(.52,1.58,1.14),Vector3(.02,1.17,-.05),34.],
            ["rider",Vector3(1.61,1.21,-1.79),Vector3(.04,1.04,-.11),34.],
            ["towers",Vector3(0,18,-79),Vector3(5,58,-190),42.],
            ["skyline",Vector3(0,12,-86),Vector3(57,60,-310),24.],
            ["rear",Vector3(.69,1.13,3.96),Vector3(.48,1.43,-.45),54.]]:
            cam.position=preset[1]
            cam.basis=Basis.looking_at(preset[2]-cam.position)
            cam.fov=preset[3]
            await create_timer(.23).timeout
            await RenderingServer.frame_post_draw
            var path=folder.path_join(preset[0]+"-"+str(mode)+".jpg")
            check(vp.get_texture().get_image().save_jpg(path,.99)==OK,"Capture "+path)
    view.CentreView()
    quit(1 if failed else 0)

class Director extends Node:
    signal ready_to_pose
    func _process(_delta):
        ready_to_pose.emit()

func film(cam:Camera3D,vp:Viewport):
    var director=Director.new()
    director.process_priority=2000
    root.add_child(director)
    var rider=find("Rider")
    var water=find("CanalWater")
    var mirrors=[find("WetReflection"),find("CanalReflection")]
    var cues=[
        [Vector3(.68,1.42,-1.16),Vector3(.87,1.46,-.95),Vector3(0,1.43,-.32),23.],
        [Vector3(1.05,1.18,-.71),Vector3(1.14,1.24,.02),Vector3(.15,1.08,-.29),32.],
        [Vector3(1.4,.75,-.29),Vector3(1.32,.68,.53),Vector3(.07,.6,0),38.],
        [Vector3(1.16,1.54,.92),Vector3(.52,1.48,1.43),Vector3(.02,1.14,-.07),39.],
        [Vector3(.85,1.36,2.1),Vector3(.69,1.13,3.96),Vector3(.32,1.22,-.45),54.]]
    var list=FileAccess.open(folder.path_join("list.txt"),FileAccess.WRITE)
    var sustained=OS.get_cmdline_user_args().has("--sustained")
    find("Cible").value=350 if sustained else 265
    find("Depart").pressed.emit()
    if sustained:
        var head=find("Portrait")
        for surface in head.mesh.get_surface_count():
            var material=head.get_active_material(surface)
            if material is ShaderMaterial and material.shader.resource_path.ends_with("complexion.gdshader"):
                var begin=Time.get_ticks_msec()
                while material.get_shader_parameter("expression").x<.8 and Time.get_ticks_msec()-begin<32000:
                    await create_timer(.2).timeout
                print("Initial expression ",material.get_shader_parameter("expression"))
                break
    var i=0
    for k in cues.size():
        if k==0 or k==3:
            for control in ["SolarMode","WeatherMode"]:
                var index=(2 if k==0 else 3)-(1 if control=="WeatherMode" else 0)
                find(control).select(index)
                find(control).item_selected.emit(index)
            await create_timer(1.).timeout
        var cue=cues[k]
        var start=Time.get_ticks_usec()
        var last=start
        while Time.get_ticks_usec()-start<4000000:
            await director.ready_to_pose
            var t=clampf((Time.get_ticks_usec()-start)/4000000.,0.,1.)
            cam.position=cue[0].lerp(cue[1],t)
            cam.basis=Basis.looking_at(cue[2]-cam.position)
            cam.fov=cue[3]
            for mirror in mirrors:
                if mirror.render_target_update_mode==SubViewport.UPDATE_DISABLED: continue
                var plane=rider if mirror==mirrors[0] else water
                var normal=plane.global_basis.y.normalized()
                var basis=cam.global_basis
                var rc=mirror.get_camera_3d()
                rc.global_transform=Transform3D(Basis(basis.x.bounce(normal),-basis.y.bounce(normal),basis.z.bounce(normal)),
                    plane.global_position+(cam.global_position-plane.global_position).bounce(normal))
                rc.fov=cam.fov
            await RenderingServer.frame_post_draw
            var now=Time.get_ticks_usec()
            if now-last<30000: continue
            if i>0: list.store_line("duration %.6f"%((now-last)*.000001))
            var file="frame%04d.jpg"%i
            check(vp.get_texture().get_image().save_jpg(folder.path_join(file),.96)==OK,"Frame")
            list.store_line("file "+file)
            last=now
            i+=1
        print("Sequence ",k," last frame ",i-1)
    list.close()
    find("Fin").pressed.emit()
    await create_timer(1.).timeout
