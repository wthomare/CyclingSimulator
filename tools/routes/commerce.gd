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
    var trams=structures.find_children("Tram*","MultiMeshInstance3D",false,false)
    var lifts=structures.find_children("Lift*","MultiMeshInstance3D",false,false)
    check(trams.size()>=8 and lifts.size()==8,"Missing tram or cabin")
    var film=OS.get_cmdline_user_args().has("--film")
    var sequence=FileAccess.open(folder.path_join("list.txt"),FileAccess.WRITE)
    var index=0
    var prev=0
    var scenes=[
        [29,.325,"avenue",Vector3(.66,1.3,3.8),Vector3(.3,1.74,-5),60],
        [29,.33,"lift",Vector3(0,1.54,-.74),Vector3(-7,10,-29),59],
        [29,.356,"tram",Vector3(0,1.54,-.74),Vector3(0,15,-44),44],
        [30,.317,"train",Vector3(.66,1.3,3.8),Vector3(.3,2.1,-5),63],
        [30,.327,"roue",Vector3(0,1.54,-.74),Vector3(6,5,-21),52],
        [29,.139,"halles",Vector3(0,1.54,-.74),Vector3(-6,3,-8),58],
        [29,.143,"shop",Vector3(0,1.54,-.74),Vector3(7,1.47,-2),42],
        [30,-.367,"inverse",Vector3(0,1.54,-.74),Vector3(4,8,-25),59],
        [29,.362,"onde",Vector3(0,1.54,-.74),Vector3(-6,4,-18),54],
        [30,.845,"quai",Vector3(.66,1.3,3.8),Vector3(.3,2.1,-5),63]
    ]
    if film:
        scenes=[scenes[3],scenes[7],scenes[5],scenes[6],scenes[8],scenes[2]]
    var moved=false
    var rose=false
    for scene in scenes:
        view.PreviewSegment(scene[0],scene[1])
        await create_timer(.35).timeout
        # Time the station shot to a real departure, without changing simulation time.
        if film and scene[2] in ["train","tram"]:
            var target=trams[4 if scene[2]=="train" else 0]
            var rail=target.multimesh.get_instance_transform(0).basis.x.normalized()
            var stop=target.get_parent().to_local(rider.global_position)
            var timeout=Time.get_ticks_msec()+11000
            while abs((target.position-stop).dot(rail))>35 and Time.get_ticks_msec()<timeout:
                await process_frame
        var start=Time.get_ticks_usec()
        var before=trams[4 if scene[0]==30 else 0].position
        var initial=lifts[4 if scene[0]==30 else 0].position
        var duration=5.5 if film else .6
        var elapsed=0.0
        while elapsed<duration:
            elapsed=(Time.get_ticks_usec()-start)*.000001
            cam.position=scene[3]
            cam.basis=Basis.looking_at(scene[4]-cam.position)
            cam.fov=scene[5]
            if film:
                var pan=smoothstep(0.,duration,elapsed)
                cam.fov-=pan*4
                if scene[2] in ["shop","halles","onde"]:
                    cam.rotate_y(.18*(pan-.5))
            await RenderingServer.frame_post_draw
            if not film: continue
            var now=Time.get_ticks_usec()
            if now-prev<30000: continue
            if index>0: sequence.store_line("duration %.6f"%minf(.12,(now-prev)*.000001))
            var file="frame%04d.jpg"%index
            check(vp.get_texture().get_image().save_jpg(folder.path_join(file),.95)==OK,file)
            sequence.store_line("file "+file)
            prev=now
            index+=1
        moved=moved or abs(trams[4 if scene[0]==30 else 0].position.distance_to(before))>.01
        rose=rose or abs(lifts[4 if scene[0]==30 else 0].position.y-initial.y)>.01
        check(vp.get_texture().get_image().save_jpg(folder.path_join(scene[2]+".jpg"),.97)==OK,scene[2])
        print(scene[2]," ",index)
    sequence.close()
    check(moved and rose,"No tram or lift motion")
    if not film:
        for i in range(8):
            var distance=[1060.,1660.,2260.,2660.][i%4]
            view.PreviewSegment(29 if i<4 else 30,distance/(2970. if i<4 else 3070.))
            await create_timer(.2).timeout
            var a=trams[i].position
            var b=lifts[i].position
            check(trams[i].global_position.distance_to(rider.global_position)<115,"Tram too far from stop")
            check(lifts[i].global_position.distance_to(rider.global_position)<115,"Lift too far from stop")
            await create_timer(2.65).timeout
            var rail=trams[i].position-a
            var shaft=lifts[i].position-b
            check(abs(rail.y)<.001 and rail.length()>.001,"Tram "+str(i))
            check(abs(shaft.x)+abs(shaft.z)<.001 and abs(shaft.y)>.001,"Lift "+str(i))
        print("Checked all eight stations")
    quit(1 if failed else 0)
