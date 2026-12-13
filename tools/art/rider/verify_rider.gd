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
    var hands := []
    for side in ["L","R"]:
        for joint in ["Elbow","Cuff","Palm"]:
            var bone=skeleton.find_bone(side+"_"+joint)
            if bone<0:
                _fail("Missing grip articulation")
                return
            hands.append(bone)
    var arms := rider.find_child("RoadArms", true, false) as MeshInstance3D
    if not _check_gloves(arms.mesh, hands, skeleton):
        _fail("Glove contact or hood attachment changed")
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
                    if pattern[j].y > 1.85 and weight > .001 and bones[4*j+k] not in [hands[1],hands[4]]:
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
        for joint in hands:
            if not skeleton.get_bone_global_pose(joint).is_equal_approx(Transform3D.IDENTITY):
                _fail("Grip moved during pedalling")
                return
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
    if not _check_transfers():
        _fail("Hands missed the bar")
        return
    quit(0)

func _check_transfers() -> bool:
    var avatar=load("res://rider/PelotonRider.cs").new()
    root.add_child(avatar)
    var rig=avatar.find_child("Skeleton3D",true,false)
    # Position of the grip axis inside the palm in the original hood pose.
    for pose in [[4.,Vector3(.113,.902,-.445)],[-6.,Vector3(.201,.814,-.484)],[0.,Vector3(.194,.915,-.505)]]:
        for i in 240:
            avatar.FollowBars(pose[0],12.,true,false,1./60)
            avatar.Animate(i*.11,0.,.75 if pose[0]<0 else 0.,1./60)
            if i<210: continue
            for side in [-1,1]:
                var name="L_Palm" if side<0 else "R_Palm"
                var palm=rig.get_bone_global_pose(rig.find_bone(name))
                var anchor=Vector3(side*.194,.915,-.505)
                var expected=pose[1]*Vector3(side,1,1)
                if (palm*anchor).distance_to(expected)>.001: return false
                var index=rig.get_bone_global_pose(rig.find_bone("L_Index" if side<0 else "R_Index"))
                var joint=Vector3(side*.211,.937,-.530)
                if (index*joint).distance_to(palm*joint)>.001: return false
                var pad=Vector3(side*.196,.894,-.568)
                if pose[0]<0 and -(index*pad).z>.533: return false
                if pose[0]>0:
                    var cuff=rig.get_bone_global_pose(rig.find_bone("L_Cuff" if side<0 else "R_Cuff"))
                    var wrist=cuff*Vector3(side*.201,.953,-.451)
                    if absf(wrist.x-expected.x)>.012: return false
    print("Both hands settled on tops, drops and hoods.")
    return true

func _check_gloves(mesh: Mesh, hands: Array, rig: Skeleton3D) -> bool:
    for surface in mesh.get_surface_count():
        if mesh.surface_get_material(surface).resource_name != "Glove / woven back":
            continue
        var arrays := mesh.surface_get_arrays(surface)
        var points := Array(arrays[Mesh.ARRAY_VERTEX])
        var bones: PackedInt32Array = arrays[Mesh.ARRAY_BONES]
        var weights: PackedFloat32Array = arrays[Mesh.ARRAY_WEIGHTS]
        for i in points.size():
            var start=1 if points[i].x<0 else 4
            for k in 4:
                var finger=rig.find_bone("L_Index" if start==1 else "R_Index")
                if finger<0 or (weights[4*i+k]>.001 and bones[4*i+k] not in [hands[start],hands[start+1],finger]):
                    return false
        # Palm saddle, opposed thumb, index on blade, folded fingers.
        for side in [-1,1]:
            for p in [Vector3(.194,.933,-.505), Vector3(.178,.917,-.501),
                      Vector3(.199,.900,-.563), Vector3(.193,.897,-.514)]:
                p.x *= side
                if not points.any(func(v): return v.distance_to(p)<.005):
                    return false
        return true
    return false

func _fail(message: String) -> void:
    push_error(message)
    quit(1)
