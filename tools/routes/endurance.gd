extends SceneTree

# Pass --ride-smoke --duration=5400 --route=19 on a fresh isolated database.
# Measure actual wall-frame intervals. Exclude captures and their readback.
var screen
var directory=OS.get_environment("CYCLINGSIMULATOR_DATA_DIR")
var duration=120
var route=19
var failed=false

func _initialize():
    call_deferred("exercise")

func find(id):
    return screen.find_child(id,true,false)

func shot(label):
    await RenderingServer.frame_post_draw
    if root.get_texture().get_image().save_jpg(directory.path_join(label+".jpg"),.96)!=OK:
        failed=true
    await process_frame

func exercise():
    var args=OS.get_cmdline_user_args()
    for arg in args:
        if arg.begins_with("--duration="): duration=int(arg.get_slice("=",1))
        if arg.begins_with("--route="): route=int(arg.get_slice("=",1))
    if not args.has("--ride-smoke") or directory.is_empty() or not FileAccess.file_exists(directory.path_join("isolated-ui-test")) or FileAccess.file_exists(directory.path_join("activities.sqlite3")) or duration<60 or duration>10800:
        quit(2)
        return
    screen=load("res://RideScreen.tscn").instantiate()
    root.add_child(screen)
    await create_timer(1.).timeout
    var choice=find("Routes")
    if route<0 or route>=choice.item_count:
        quit(3)
        return
    choice.select(route)
    choice.item_selected.emit(route)
    var quality=find("Quality")
    var index=2 if args.has("--ultra") else 3
    quality.select(index)
    quality.item_selected.emit(index)
    await create_timer(.8).timeout
    find("Cible").value=300
    find("Depart").pressed.emit()
    var launch_limit=Time.get_ticks_msec()+8000
    while not find("WheelTrails").visible and Time.get_ticks_msec()<launch_limit:
        await create_timer(.1).timeout
    if not find("Pause").is_visible_in_tree() or not find("WheelTrails").visible:
        push_error("Could not start the virtual ride")
        quit(4)
        return
    await shot("cockpit")
    find("Immersion").pressed.emit()
    await create_timer(.8).timeout
    var rider=find("Rider")
    var viewport=rider.get_viewport()
    if viewport.size!=Vector2i(1920,1080):
        push_error("Viewport not 1080p")
        quit(5)
        return
    var frames=[]
    var seconds=0
    var start=Time.get_ticks_usec()
    var before=start
    var milestone=60
    var samples=[8,18,29,34,38,42,45,49,56,71,82,92,102,118]
    var last=rider.global_position
    var total=0
    var slow=0
    var milestone_panel=find("Milestone")
    var summit=false
    var descending=false
    var on_climb=false
    var peak_sec=0
    var check_summit=args.has("--summit")
    # Optional visual regression on curving routes. Sample twice per second
    # and compare the earlier head yaw to the next second of road heading.
    var check_gaze=args.has("--gaze")
    var rig=rider.get_node("Assembly").find_child("Skeleton3D",true,false) as Skeleton3D
    var skull=rig.find_bone("Head") if check_gaze else -1
    var history=[]
    var next_sample=start+2000000
    var bends=0
    var aligned=0
    var peak_yaw=0.
    var position=last
    var report=FileAccess.open(directory.path_join("frames.txt"),FileAccess.WRITE)
    while seconds<duration:
        await process_frame
        var now=Time.get_ticks_usec()
        frames.append(now-before)
        if now-before>33333: slow+=1
        before=now
        seconds=int((now-start)/1000000.0)
        if check_gaze and now>=next_sample:
            var forward=-rider.global_basis.z
            forward.y=0.
            forward=forward.normalized()
            var yaw=rig.get_bone_global_pose(skull).basis.get_euler().y
            peak_yaw=maxf(peak_yaw,absf(yaw))
            if history.size()==2:
                var previous=history.pop_front()
                var turn=previous[0].signed_angle_to(forward,Vector3.UP)
                if absf(turn)>deg_to_rad(2.):
                    bends+=1
                    if turn*previous[1]>0.: aligned+=1
            history.append([forward,yaw])
            next_sample+=500000
        if check_summit and not descending:
            if not summit and milestone_panel.visible and "SOMMET" in milestone_panel.get_child(0).text:
                summit=true
                peak_sec=seconds
                if not on_climb or find("ClimbCard").visible or not find("SectionWatch").visible:
                    push_error("Climb timing or summit transition missing")
                    failed=true
                await shot("summit")
                before=Time.get_ticks_usec()
            elif summit and seconds>=peak_sec+18:
                descending=true
                if find("ClimbCard").visible or find("SectionWatch").visible:
                    push_error("Stale climb timing")
                    failed=true
                await shot("descent")
                before=Time.get_ticks_usec()
        if samples.size()>0 and seconds>=samples[0]:
            samples.pop_front()
            await shot("view-"+str(seconds))
            before=Time.get_ticks_usec()
        if seconds>=milestone:
            if check_summit and find("ClimbCard").visible and find("SectionWatch").visible:
                on_climb=true
            frames.sort()
            position=rider.global_position
            total+=frames.size()
            var line="MIN %d frames=%d p95_ms=%.3f p99_ms=%.3f max_ms=%.3f over33=%d video_MiB=%.2f static_MiB=%.2f objects=%d calls=%d scale=%.2f moved=%.1f" % [
                milestone/60,frames.size(),frames[int(frames.size()*.95)]/1000.,frames[int(frames.size()*.99)]/1000.,frames.back()/1000.,slow,
                RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_VIDEO_MEM_USED)/1048576.,
                Performance.get_monitor(Performance.MEMORY_STATIC)/1048576.,Performance.get_monitor(Performance.OBJECT_COUNT),
                RenderingServer.get_rendering_info(RenderingServer.RENDERING_INFO_TOTAL_DRAW_CALLS_IN_FRAME),viewport.scaling_3d_scale,position.distance_to(last)]
            print(line)
            report.store_line(line)
            report.flush()
            if not find("Pause").is_visible_in_tree() or position.distance_to(last)<1 or not position.is_finite():
                push_error("Unexpected stop")
                failed=true
                break
            if FileAccess.file_exists(directory.path_join("stop")): break
            last=position
            slow=0
            frames.clear()
            if milestone%300==0:
                await shot("minute-"+str(milestone/60))
                find("RideCamera").button_pressed=not find("RideCamera").button_pressed
                find("Cible").value=[270,215,320,290][int(milestone/300.)%4]
                before=Time.get_ticks_usec()
            milestone+=60
    if check_gaze:
        print("GAZE aligned=",aligned," bends=",bends," peak_yaw_deg=",rad_to_deg(peak_yaw))
        if bends<5 or aligned<bends*.8 or peak_yaw>.35:
            push_error("Insufficient bend coverage, wrong turn direction or excessive yaw")
            failed=true
    find("Fin").pressed.emit()
    await create_timer(2.).timeout
    await shot("review")
    if check_summit and (not descending or find("Comparison").get_child_count()<14):
        push_error("Missing recorded summit")
        failed=true
    if failed or find("Pause").is_visible_in_tree() or not FileAccess.file_exists(directory.path_join("activities.sqlite3")):
        quit(6)
        return
    print("ENDURANCE_PASS seconds=",seconds," frames=",total)
    report.close()
    screen.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
    await create_timer(10.0).timeout
    quit(7)
