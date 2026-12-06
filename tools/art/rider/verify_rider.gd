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
    for surface_name in ["RoadArms", "RoadUpper", "RoadLower"]:
        if not rider.find_child(surface_name, true, false) is MeshInstance3D:
            _fail("Missing mesh " + surface_name)
            return
    var player := rider.find_child("AnimationPlayer", true, false) as AnimationPlayer
    var skeleton := rider.find_child("Skeleton3D", true, false) as Skeleton3D
    if not player or not skeleton or not player.has_animation("Pedalling"):
        _fail("Missing rig or pedalling clip")
        return
    player.callback_mode_process = AnimationMixer.ANIMATION_CALLBACK_MODE_PROCESS_MANUAL
    player.play("Pedalling")
    var max_error := 0.0
    # The cleat is below and ahead of the ankle in the model's rest frame.
    var cleat := -Vector3(0, .077, .105).rotated(Vector3.RIGHT, -.045)
    for i in range(97):
        var turns := float(i) / 96.0
        player.seek(turns, true)
        for side in [-1.0, 1.0]:
            var bone := skeleton.find_bone("R_Foot" if side > 0 else "L_Foot")
            if bone < 0:
                _fail("Missing ankle")
                return
            var pedal := Vector3(side * .105, .31 + side * .17 * cos(turns * TAU), -side * .17 * sin(turns * TAU))
            var actual := skeleton.get_bone_global_pose(bone) * cleat
            max_error = maxf(max_error, actual.distance_to(pedal))
    print("97 poses, both cleats, maximum pedal error ", snapped(max_error * 1000, .001), " mm.")
    if max_error > .002:
        _fail("Pedal contact error exceeds 2 mm")
        return
    quit(0)

func _fail(message: String) -> void:
    push_error(message)
    quit(1)
