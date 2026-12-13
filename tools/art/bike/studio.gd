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
        ["drive",Vector3(.498,.348,.594),Vector3(.05,.309,.429),38.],
        ["stays",Vector3(1.09,.579,.397),Vector3(0,.462,.232),34.],
        ["bike",Vector3(2.42,.70,.42),Vector3(0,.50,0),27.],
        ["rotor",Vector3(-.41,.442,-.770),Vector3(-.03,.382,-.575),33.],
        ["crank",Vector3(.47,.42,.13),Vector3(.05,.31,0),38.],
        ["saddle",Vector3(.235,1.106,.506),Vector3(0,.928,.184),32.],
        ["rails",Vector3(.362,.855,.292),Vector3(0,.923,.185),25.],
        ["side",Vector3(.60,.897,-.456),Vector3(.198,.87,-.485),32.],
        ["drops",Vector3(0,1.125,-.073),Vector3(0,.866,-.474),39.],
        ["stem",Vector3(.158,1.073,-.210),Vector3(0,.879,-.397),28.],
        ["combo",Vector3(.126,1.214,-.070),Vector3(0,.894,-.433),36.],
        ["fork",Vector3(.32,.748,-.591),Vector3(0,.71,-.396),28.],
        ["steerer",Vector3(.344,.939,-.287),Vector3(0,.865,-.390),23.],
        ["plate",Vector3(-.129,.970,-.685),Vector3(0,.889,-.443),26.],
        ["lever",Vector3(.486,.974,-.657),Vector3(.198,.880,-.515),34.],
        ["controls",Vector3(.315,1.091,-1.082),Vector3(0,.900,-.498),32.],
        ["grip",Vector3(.493,.973,-.622),Vector3(.198,.895,-.510),34.],
        ["palm",Vector3(.012,.852,-.628),Vector3(.194,.922,-.507),39.],
        ["knuckles",Vector3(.299,1.161,-.618),Vector3(.199,.933,-.499),35.],
        ["brake",Vector3(.211,.931,-.788),Vector3(.199,.922,-.501),36.],
        ["hoods",Vector3(.012,1.202,-.185),Vector3(0,.921,-.503),41.],
        ["shoe",Vector3(.58,.368,-.103),Vector3(.105,.345,-.116),35.],
        ["rider",Vector3(2.75,1.14,1.48),Vector3(0,.855,0),37.],
        ["helmet",Vector3(.65,1.81,-.65),Vector3(0,1.487,-.305),29.,0],
        ["tail",Vector3(.28,1.68,.22),Vector3(0,1.526,-.30),26.,0],
        ["temple",Vector3(.71,1.49,-.30),Vector3(0,1.482,-.308),27.,0],
        ["crown",Vector3(.19,1.77,-1.02),Vector3(0,1.481,-.31),26.,0],
        ["exhaust",Vector3(-.06,1.513,.429),Vector3(0,1.49,-.31),24.,0],
        ["nape",Vector3(.34,1.532,.115),Vector3(0,1.425,-.217),20.,0],
        ["nape_side",Vector3(.58,1.437,-.247),Vector3(0,1.437,-.271),25.,0],
        ["nape_back",Vector3(0,1.558,.205),Vector3(0,1.423,-.208),22.,0],
        ["nape_face",Vector3(.27,1.475,-.912),Vector3(0,1.462,-.311),27.,0],
        ["nape_low",Vector3(-.44,1.504,-.062),Vector3(0,1.366,-.229),25.,-6],
        ["bar",Vector3(.64,.863,-.446),Vector3(.19,.867,-.446),.246],
        ["profile",Vector3(2.4,.532,-.068),Vector3(0,.532,-.068),1.22],
        ["wake",Vector3(1.98,.49,.79),Vector3(0,.36,.78),34.],
        ["tops",Vector3(.018,1.306,-.318),Vector3(0,.916,-.45),40.,5],
        ["topsfront",Vector3(.024,.906,-.763),Vector3(.12,.910,-.445),31.,5],
        ["topspad",Vector3(.057,.655,-.50),Vector3(.107,.908,-.444),32.,5],
        ["topspair",Vector3(.146,1.077,-.899),Vector3(0,.923,-.443),28.,5],
        ["topsarm",Vector3(.49,1.39,-.77),Vector3(.16,.967,-.405),36.,5],
        ["topsside",Vector3(.59,1.05,-.24),Vector3(.15,.915,-.428),36.,5],
        ["topsview",Vector3(0,1.53,.05),Vector3(0,.59,-2.35),70.,5],
        ["low",Vector3(.54,.835,-.535),Vector3(.19,.835,-.466),35.,-6],
        ["lowfront",Vector3(.29,.83,-.83),Vector3(.18,.834,-.493),33.,-6],
        ["lowview",Vector3(0,1.53,.05),Vector3(0,.59,-2.35),70.,-6],
        ["lowbody",Vector3(2.05,.94,-.621),Vector3(0,.975,-.210),33.,-6],
    ]:
        if OS.get_cmdline_user_args().has("--tops") and not shot[0].begins_with("tops"): continue
        if OS.get_cmdline_user_args().has("--nape") and not shot[0].begins_with("nape"): continue
        var rider=assembly.get_child(1)
        var wake=assembly.get_node("WheelTrails")
        wake.visible=shot[0]=="wake"
        if wake.visible:
            var shader=wake.multimesh.mesh.material
            shader.set_shader_parameter("motion",.92)
            shader.set_shader_parameter("power",.64)
            var rear=assembly.find_child("RearWheel",true,false)
            assert(shader.get_shader_parameter("hub").distance_to(assembly.to_local(rear.global_position))<.0001)
            assert(wake.multimesh.mesh.subdivide_depth>=16)
        rider.visible=shot.size()>4 or shot[0] in ["rider","shoe","grip","hoods","palm","knuckles","brake"]
        var eye=shot[0].ends_with("view")
        if shot.size()>4:
            view.FirstPerson=eye
            view._process(.01)
            for frame in 40:
                rider.FollowBars(shot[4],12.,true,false,.1)
                rider.Animate(2.1,0.,.75 if shot[4]<0 else 0.,.1)
        camera.position=shot[1]+assembly.get_child(1).position
        camera.basis=Basis.looking_at(shot[2]-shot[1])
        if shot[0] in ["profile","bar"]:
            camera.set_orthogonal(shot[3],.02,120.)
        else:
            camera.set_perspective(shot[3],.415 if eye else .02,120.)
        await RenderingServer.frame_post_draw
        await RenderingServer.frame_post_draw
        var image:=root.get_texture().get_image()
        if image.save_jpg(folder.path_join(shot[0]+".jpg"),.975)!=OK:
            quit(3)
            return
    quit()
