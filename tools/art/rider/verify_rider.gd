extends SceneTree
## Run with Godot --headless --path src/Game --script <absolute path to this file>.
## Optional override after "--" accepts a different res:// path for isolated imports.

func _initialize() -> void:
    call_deferred("_verify")

func _verify() -> void:
    var args := OS.get_cmdline_user_args()
    var path := "res://rider/peloton.glb" if args.is_empty() else args[0]
    var scene := load(path) as PackedScene
    if scene == null:
        _fail("Missing imported cyclist scene")
        return
    var rider := scene.instantiate()
    root.add_child(rider)
    for surface_name in ["RoadArms", "RoadUpper", "RoadLower", "Portrait", "Eyes", "Eyewear"]:
        if not rider.find_child(surface_name, true, false) is MeshInstance3D:
            _fail("Missing mesh " + surface_name)
            return
    var portrait := rider.find_child("Portrait", true, false) as MeshInstance3D
    var eyes := rider.find_child("Eyes", true, false) as MeshInstance3D
    var eyewear := rider.find_child("Eyewear", true, false) as MeshInstance3D
    if not portrait.get_aabb().encloses(eyes.get_aabb()):
        _fail("The eyeballs fall outside the head bounds")
        return
    var clear_lens := false
    for surface in eyewear.mesh.get_surface_count():
        var material := eyewear.mesh.surface_get_material(surface) as BaseMaterial3D
        if material and material.transparency in [BaseMaterial3D.TRANSPARENCY_ALPHA, BaseMaterial3D.TRANSPARENCY_ALPHA_DEPTH_PRE_PASS] and material.albedo_color.a < .25:
            clear_lens = true
    if not clear_lens:
        _fail("The eyewear needs a transparent lens for visible eyes")
        return
    var player := rider.find_child("AnimationPlayer", true, false) as AnimationPlayer
    var skeleton := rider.find_child("Skeleton3D", true, false) as Skeleton3D
    if not player or not skeleton or not player.has_animation("Pedalling"):
        _fail("Missing rig or pedalling clip")
        return
    var shoulders := skeleton.find_bone("Shoulders")
    if shoulders < 0:
        _fail("Missing shoulder articulation")
        return
    for section in ["RoadArms","RoadUpper","RoadLower"]:
        var mesh := (rider.find_child(section,true,false) as MeshInstance3D).mesh
        var found := false
        for index in mesh.get_surface_count():
            if mesh.surface_get_material(index).resource_name != "Race cut":
                continue
            var arrays := mesh.surface_get_arrays(index)
            if arrays[Mesh.ARRAY_TEX_UV2] == null or arrays[Mesh.ARRAY_WEIGHTS] == null:
                _fail("Missing tailoring coordinates or skin at "+section)
                return
            var pattern: PackedVector2Array = arrays[Mesh.ARRAY_TEX_UV2]
            var weights: PackedFloat32Array = arrays[Mesh.ARRAY_WEIGHTS]
            var bones: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
            for j in pattern.size():
                var total := 0.0
                for k in 4:
                    var weight := weights[4*j+k]
                    total+=weight
                    if pattern[j].y > 1.85 and weight > .001 and bones[4*j+k] != skeleton.find_bone("Hoods"):
                        _fail("The cuff must stay fixed on the handlebar")
                        return
                if absf(total-1.0)>.001:
                    _fail("Invalid skin weights at "+section)
                    return
            found = true
        if not found:
            _fail("Missing race kit at "+section)
            return
    player.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
    player.play("Pedalling")
    var max_error := 0.0
    var max_roll := 0.0
    # The cleat is below and ahead of the ankle in the model's rest frame.
    var cleat := -Vector3(0, .077, .105).rotated(Vector3.RIGHT, -.045)
    for i in range(97):
        var turns := float(i) / 96.0
        player.seek(turns, true)
        var roll := skeleton.get_bone_pose_rotation(shoulders).get_euler().z
        max_roll=maxf(max_roll,absf(roll))
        if i in [0,96] and absf(roll)>.001:
            _fail("Shoulders outside neutral position at cycle boundary")
            return
        for side in [-1.0, 1.0]:
            var bone := skeleton.find_bone("R_Foot" if side > 0 else "L_Foot")
            if bone < 0:
                _fail("Missing ankle")
                return
            var pedal := Vector3(side * .105, .31 + side * .1725 * cos(turns * TAU), -side * .1725 * sin(turns * TAU))
            var actual := skeleton.get_bone_global_pose(bone) * cleat
            max_error = maxf(max_error, actual.distance_to(pedal))
    print("97 poses, both cleats, maximum pedal error ", snapped(max_error * 1000, .001), " mm.")
    if max_roll<.015 or max_roll>.025:
        _fail("Unexpected shoulder roll")
        return
    if max_error > .002:
        _fail("Pedal contact error exceeds 2 mm")
        return
    quit(0)

func _fail(message: String) -> void:
    push_error(message)
    quit(1)
