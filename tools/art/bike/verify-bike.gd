extends SceneTree
## Run with Godot --headless --path src/Game --script <absolute path to this script>.

var failed := false

func _initialize() -> void:
    call_deferred("verify")

func check(condition: bool, message: String) -> void:
    if not condition:
        failed = true
        push_error(message)

func verify_drive(bike) -> void:
    check(bike.chain.size() == 2 and bike.motion.size() == 128, "Missing chain samples")
    for links: MultiMesh in bike.chain:
        check(links.instance_count == 64, "Incorrect link count")
    var gears := [bike.crank, bike.cassette, bike.guide, bike.tension]
    var teeth := [50, 20, -12, 16]
    for frame in 64:
        var first := Vector3.ZERO
        var previous := Vector3.ZERO
        var contact := [false, false, false, false]
        for i in 128:
            var m: PackedFloat32Array = bike.motion[frame * 2 + i % 2]
            var k := (i >> 1) * 12
            var centre := Vector3(m[k+3], m[k+7], m[k+11])
            var half := Vector3(m[k+2], m[k+6], m[k+10]) * .00635
            var pin := centre - half
            if i == 0:
                first = pin
            elif previous.distance_to(pin) > .00001:
                check(false, "Chain gap at sample %d, link %d" % [frame, i])
                return
            check(pin.is_finite() and half.length() >= .0062 and half.length() < .00636, "Distorted link")
            for j in 4:
                var axis: Vector3 = gears[j].position
                axis.x = .051
                if absf(pin.distance_to(axis) - .0127 * absi(teeth[j]) / TAU) < .0002:
                    contact[j] = true
            previous = centre + half
        check(previous.distance_to(first) < .00001 and not contact.has(false), "Chain off drive")
    for i in range(1, 121):
        bike.set_motion(0., TAU * (i % 120) / 120.)
    check(bike.last_frame == 0 and is_equal_approx(bike.travel, 50.), "Lost a crank revolution")
    bike.set_motion(0., TAU - .02)
    var before := [bike.cassette.basis, bike.guide.basis, bike.tension.basis]
    bike.set_motion(0., .02)
    for i in range(1, 4):
        var expected: Basis = before[i-1].rotated(Vector3.RIGHT, -.04 * 50 / teeth[i])
        check(gears[i].basis.is_equal_approx(expected), "Drive jumps on phase wrap")

func verify() -> void:
    var bike = load("res://bike/AeroBike.tscn").instantiate()
    root.add_child(bike)
    var assembly: Node3D = bike.get_node("Assembly")
    var front: MeshInstance3D = assembly.get_node("FrontWheel")
    var rear: MeshInstance3D = assembly.get_node("RearWheel")
    var right: MeshInstance3D = assembly.get_node("PedalRight")
    var left: MeshInstance3D = assembly.get_node("PedalLeft")
    var centre := Vector3(0, 0.31, 0)
    for wheel: MeshInstance3D in [front, rear]:
        check(absf(wheel.get_aabb().position.y + wheel.position.y) < 0.001, "Tyre misses road")
        check(absf(wheel.get_aabb().size.y - 0.68) < 0.001, "Unexpected wheel diameter")
    check(is_equal_approx(rear.position.z - front.position.z, 1.02), "Unexpected wheelbase")
    verify_drive(bike)
    for phase: float in [0.0, PI / 2, PI, TAU, 31.7]:
        bike.set_motion(1.7, phase)
        var target := Vector3(0.105, 0.17 * cos(phase), -0.17 * sin(phase))
        check(right.position.is_equal_approx(centre + target), "Right pedal contact lost")
        check(left.position.is_equal_approx(centre - target), "Left pedal contact lost")
        var crank: Node3D = assembly.get_node("Crank")
        check((crank.basis * Vector3.UP).is_equal_approx(Vector3(0, cos(phase), -sin(phase))), "Crank phase differs from feet")
    var freewheel_phase := 0.38
    bike.set_motion(0.0, freewheel_phase)
    var pose := right.position
    var drive := [bike.last_frame, bike.cassette.basis, bike.guide.basis, bike.tension.basis]
    bike.set_motion(0.34 * PI / 2, freewheel_phase)
    check(drive == [bike.last_frame, bike.cassette.basis, bike.guide.basis, bike.tension.basis], "Coasting moved chain")
    check(right.position.is_equal_approx(pose), "Coasting moved pedals")
    check((front.basis * Vector3.UP).is_equal_approx(Vector3.FORWARD), "Wheel moves in wrong direction")
    check(front.basis.is_equal_approx(rear.basis), "Wheel angles disagree")
    for first_person: bool in [true, false]:
        bike.set_first_person(first_person)
        for component in assembly.get_children():
            check(component.visible == (not first_person or component.name == &"Cockpit"),
                    "Wrong visibility for " + str(component.name))
    if not failed:
        print("Bike passed: 64 x 128 links, 4 gears, full revolution, contact, wheelbase, coasting, camera visibility.")
    bike.free()
    quit(1 if failed else 0)
