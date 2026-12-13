extends SceneTree

# Runs only on an isolated virtual ride. No write to the real graphics.cfg.
var folder := OS.get_environment("CYCLINGSIMULATOR_DATA_DIR")
var screen: Node

func _initialize():
    call_deferred("exercise")

func ui(id: String):
    return screen.find_child(id,true,false)

func check(ok: bool, message: String):
    if not ok:
        push_error(message)
        quit(3)

func exercise():
    var args := OS.get_cmdline_user_args()
    if not args.has("--ride-smoke") or not args.has("--display-test") or folder.is_empty() or not FileAccess.file_exists(folder.path_join("isolated-ui-test")):
        quit(2)
        return
    var count := DisplayServer.get_screen_count()
    var primary := DisplayServer.get_primary_screen()
    var target := (primary+1)%count
    var restore := args.has("--restore")
    screen = load("res://RideScreen.tscn").instantiate()
    root.add_child(screen)
    await create_timer(.8).timeout
    ui("Nav6").pressed.emit()
    await create_timer(.3).timeout
    check(ui("Monitor").item_count==count and ui("Monitor").is_visible_in_tree(),"Screen enumeration")
    if restore:
        check(root.current_screen==target and root.mode==Window.MODE_FULLSCREEN,"Restore screen")
        check(ui("MapRange").selected==2 and ui("Glow").selected==0 and ui("Quality").selected==0,"Restore settings")
    else:
        check(ui("MapRange").selected==1,"Default map")
        ui("Monitor").select(target)
        ui("WindowMode").select(2)
        await RenderingServer.frame_post_draw
        root.get_texture().get_image().save_jpg(folder.path_join("affichage.jpg"),.96)
        ui("MapRange").select(2)
        ui("Glow").select(0)
        ui("GraphicsQuality").select(0)
        ui("ApplyGraphics").pressed.emit()
        await create_timer(.6).timeout
        print("Fullscreen ",root.current_screen," ",root.size)
        check(root.current_screen==target and root.mode==Window.MODE_FULLSCREEN,"Secondary fullscreen")
        check(ui("Quality").selected==0,"Quality change")
    ui("Nav0").pressed.emit()
    ui("Immersion").pressed.emit()
    await create_timer(.4).timeout
    check(root.mode==Window.MODE_FULLSCREEN and ui("OverlayDisplay").is_visible_in_tree(),"Fullscreen immersion")
    check(not ui("FollowGrade").is_visible_in_tree(),"No real control on virtual ride")
    ui("OverlayDisplay").pressed.emit()
    await create_timer(.25).timeout
    check(root.mode==Window.MODE_FULLSCREEN and ui("Monitor").is_visible_in_tree(),"Open settings from immersion")
    if restore:
        ui("Monitor").select(primary)
        ui("WindowMode").select(1)
        ui("ApplyGraphics").pressed.emit()
        await create_timer(.45).timeout
        ui("Nav0").pressed.emit()
        ui("Immersion").pressed.emit()
        await create_timer(.4).timeout
        var rect := Rect2i(root.position,root.size)
        print("Window ",root.current_screen," ",rect)
        check(root.mode==Window.MODE_WINDOWED and root.current_screen==primary,"Windowed immersion")
        check(DisplayServer.screen_get_usable_rect(primary).encloses(rect),"Window outside desktop")
    print("DISPLAY_PASS screens=",count," restore=",restore)
    screen.notification(Node.NOTIFICATION_WM_CLOSE_REQUEST)
    await create_timer(8).timeout
    quit(4)
