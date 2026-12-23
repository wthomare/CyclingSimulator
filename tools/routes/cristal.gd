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
    var image = find("Rider").get_viewport().get_texture().get_image()
    check(image != null and image.save_jpg(folder.path_join("night-"+id+".jpg"),.96)==OK,"Capture "+id)

func exercise():
    if not OS.get_cmdline_user_args().has("--ride-smoke") or not FileAccess.file_exists(OS.get_environment("CYCLINGSIMULATOR_DATA_DIR").path_join("isolated-ui-test")):
        quit(3)
        return
    screen=load("res://RideScreen.tscn").instantiate()
    root.add_child(screen)
    await create_timer(1).timeout
    var rider=find("Rider")
    choose("Quality",2)
    find("Immersion").pressed.emit()
    if OS.get_cmdline_user_args().has("--benchmark"):
        choose("Routes",9)
        choose("SolarMode",3)
        choose("WeatherMode",2)
        await create_timer(1.6).timeout
        find("Cible").value=300
        find("Depart").pressed.emit()
        await create_timer(4).timeout
        var times=[]
        var prev=Time.get_ticks_usec()
        for frame in 600:
            await process_frame
            var tick=Time.get_ticks_usec()
            times.append(tick-prev)
            prev=tick
        times.sort()
        print("Galibier ",rider.get_viewport().size," P95 ms ",times[570]/1000.," FPS ",600000000./times.reduce(func(a,b):return a+b))
        check(find("Cristal").visible and find("DistrictRain").visible,"Missing alpine effects")
        find("Fin").pressed.emit()
        await create_timer(1).timeout
        quit(1 if failed else 0)
        return
    for route in [17,9]:
        choose("Routes",route)
        await create_timer(1.3).timeout
        var glacier=find("Cristal")
        check(glacier.visible and glacier.get_child(0).multimesh.visible_instance_count>10,"Empty glacier")
        for mode in [3,1,2]:
            choose("SolarMode",mode)
            choose("WeatherMode",1 if mode==2 else 2)
            await shot("cristal-%d-%d"%[route,mode])
            check(find("DistrictRain").visible==(mode!=2),"Precipitation")
    find("Cible").value=350
    find("Depart").pressed.emit()
    await create_timer(13).timeout
    var movie=OS.get_cmdline_user_args().has("--film")
    var start=Time.get_ticks_msec()
    var last=start
    var i=0
    var list=FileAccess.open(folder.path_join("list.txt"),FileAccess.WRITE)
    while Time.get_ticks_msec()-start<9200:
        await RenderingServer.frame_post_draw
        var now=Time.get_ticks_msec()
        if not movie or now-last<32: continue
        if i>0: list.store_line("duration %.4f"%((now-last)*.001))
        var file="frame%04d.jpg"%i
        check(rider.get_viewport().get_texture().get_image().save_jpg(folder.path_join(file),.95)==OK,"Save film")
        list.store_line("file "+file)
        last=now
        i+=1
    list.close()
    await shot("attack")
    var avatar=rider.get_node("Assembly").get_child(1)
    print("Attack at ",find("Cible").value," W, standing ",avatar.StandingAmount)
    check(avatar.StandingAmount>.45,"No sprint")
    choose("SolarMode",3)
    choose("WeatherMode",2)
    find("Cible").value=140
    await create_timer(12).timeout
    await shot("recovery")
    check(avatar.StandingAmount<.15,"Still standing")
    find("Fin").pressed.emit()
    await create_timer(1).timeout
    quit(1 if failed else 0)

func choose(id,index):
    var menu=find(id)
    menu.select(index)
    menu.item_selected.emit(index)
