extends SceneTree

# Close-ups through the real game camera, with the game's lighting and materials.
func _initialize():
    call_deferred("shoot")

func shoot():
    var folder := OS.get_environment("CYCLING_ART_OUTPUT")
    if folder.is_empty() or not DirAccess.dir_exists_absolute(folder):
        quit(2)
        return
    var view = load("res://CircuitView.cs").new()
    root.add_child(view)
    view.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
    await process_frame
    view.set_process(false)
    view.Observe(10.0, 76.0, true)
    view._process(1.0)
    var camera: Camera3D = view.get_child(0).get_camera_3d()
    camera.near=.02
    var assembly := root.find_child("Assembly",true,false)
    for shot in [
        ["drive",Vector3(.498,.306,.665),Vector3(.05,.267,.50),38.],
        ["bike",Vector3(2.42,.70,.42),Vector3(0,.50,0),27.],
        ["rotor",Vector3(-.41,.4,-.705),Vector3(-.03,.34,-.51),33.],
        ["crank",Vector3(.47,.42,.13),Vector3(.05,.31,0),38.],
        ["shoe",Vector3(.58,.368,-.103),Vector3(.105,.345,-.116),35.],
        ["rider",Vector3(2.75,1.14,1.48),Vector3(0,.855,0),37.],
    ]:
        assembly.get_child(1).visible=shot[0] in ["rider","shoe"]
        camera.position=shot[1]
        camera.basis=Basis.looking_at(shot[2]-shot[1])
        camera.fov=shot[3]
        await RenderingServer.frame_post_draw
        await RenderingServer.frame_post_draw
        var image:=root.get_texture().get_image()
        if image.save_jpg(folder.path_join(shot[0]+".jpg"),.975)!=OK:
            quit(3)
            return
    quit()
