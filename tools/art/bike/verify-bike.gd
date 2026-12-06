extends SceneTree
## Run with Godot --headless --path src/Game --script <absolute path to this script>.

var failed := false

func _initialize() -> void:
    call_deferred("verify")

func check(condition: bool, message: String) -> void:
    if not condition:
        failed = true
        push_error(message)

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
    bike.set_motion(0.34 * PI / 2, freewheel_phase)
    check(right.position.is_equal_approx(pose), "Coasting moved pedals")
    check((front.basis * Vector3.UP).is_equal_approx(Vector3.FORWARD), "Wheel moves in wrong direction")
    check(front.basis.is_equal_approx(rear.basis), "Wheel angles disagree")
    for first_person: bool in [true, false]:
        bike.set_first_person(first_person)
        for component in assembly.get_children():
            check(component.visible == (not first_person or component.name == &"Cockpit"),
                    "Wrong visibility for " + str(component.name))
    if not failed:
        print("Bike passed: contact, wheelbase, pedal and crank phase, coasting, camera visibility.")
    bike.free()
    quit(1 if failed else 0)
