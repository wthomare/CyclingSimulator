extends SceneTree

# Full-length free rides against an isolated, virtual source. No fast-forward.
var screen
var directory=OS.get_environment("CYCLINGSIMULATOR_DATA_DIR")
var failed=false

func _initialize():
    call_deferred("exercise")

func find(id):
    return screen.find_child(id,true,false)

func shot(label):
    await RenderingServer.frame_post_draw
    var path=directory.path_join(label+".jpg")
    if root.get_texture().get_image().save_jpg(path,.97)!=OK:
        failed=true

func exercise():
    if not OS.get_cmdline_user_args().has("--ride-smoke") or directory.is_empty() or not FileAccess.file_exists(directory.path_join("isolated-ui-test")) or FileAccess.file_exists(directory.path_join("activities.sqlite3")):
        quit(2)
        return
    screen=load("res://RideScreen.tscn").instantiate()
    root.add_child(screen)
    await create_timer(1.).timeout
    for attempt in 2:
        find("Nav3").pressed.emit()
        find("Route10").pressed.emit()
        await create_timer(.8).timeout
        find("Cible").value=220-attempt*30
        find("Depart").pressed.emit()
        await create_timer(2.).timeout
        if not find("SectionWatch").is_visible_in_tree() or not find("Pause").is_visible_in_tree():
            push_error("No virtual start or segment preview")
            quit(3)
            return
        await shot("approach-"+str(attempt))
        find("Immersion").pressed.emit()
        var start=Time.get_ticks_msec()
        var milestones=[15,24,33,45,65,90,110,120,128,134,144,148,152,158,165]
        var frames=[]
        var before=start
        while find("SectionWatch").is_visible_in_tree() and before-start<225000:
            await process_frame
            var now=Time.get_ticks_msec()
            frames.append(now-before)
            before=now
            if milestones.size()>0 and now-start>milestones[0]*1000:
                var seconds=milestones.pop_front()
                if attempt==1 and seconds==15:
                    find("RideCamera").button_pressed=true
                if attempt==1 and seconds==45:
                    find("Cible").value=330
                if attempt==1 and seconds==65:
                    find("RideCamera").button_pressed=false
                await shot("run-"+str(attempt)+"-"+str(seconds))
                before=Time.get_ticks_msec()
        frames.sort()
        print("CHRONO attempt=",attempt," elapsed_ms=",before-start," frames=",frames.size()," p95_ms=",frames[int(frames.size()*.95)])
        if before-start<100000 or before-start>=225000:
            push_error("Incorrect timing duration")
            quit(4)
            return
        find("Fin").pressed.emit()
        await create_timer(1.3).timeout
        await shot("review-"+str(attempt))
        var cells=find("Comparison")
        if not cells.is_visible_in_tree() or cells.get_child_count()!=14 or cells.get_child(13).text!=("Référence" if attempt==0 else "Record"):
            push_error("Missing or incorrect record")
            quit(5)
            return
        var board=find("PersonalBests")
        if board.get_child_count()!=16 or board.get_child(10).text!=str(attempt+1):
            push_error("The personal best was not updated")
            quit(8)
            return
        if attempt==1:
            var archive=board.get_parent()
            while archive!=null and not (archive is ScrollContainer):
                archive=archive.get_parent()
            if archive==null:
                quit(9)
                return
            archive.scroll_vertical=int(archive.get_v_scroll_bar().max_value)
            await create_timer(.25).timeout
            await shot("records")
    if failed:
        quit(6)
        return
    print("CHRONO_PASS")
    screen.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
    await create_timer(10.0).timeout
    quit(7)
