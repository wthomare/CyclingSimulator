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
        check(links.instance_count == 58, "Incorrect link count")
    var gears := [bike.crank, bike.cassette, bike.guide, bike.tension]
    var teeth := [50, 20, -12, 16]
    for frame in 64:
        var first := Vector3.ZERO
        var previous := Vector3.ZERO
        var contact := [false, false, false, false]
        for i in 116:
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

func verify_model(assembly: Node3D) -> void:
    # Measure the actual end faces of both pedal spindles in the imported
    # crank, independently of the pedal origins driven by set_motion.
    var crank: MeshInstance3D = assembly.get_node("Crank")
    var lower := [Vector2.INF,Vector2.INF]
    var upper := [-Vector2.INF,-Vector2.INF]
    for v in crank.mesh.get_faces():
        if absf(absf(v.x) - .107) < .0001:
            var side := int(v.x > 0)
            lower[side] = lower[side].min(Vector2(v.y,v.z))
            upper[side] = upper[side].max(Vector2(v.y,v.z))
    for i in 2:
        check(lower[i].is_finite(), "Pedal spindle missing")
        if lower[i].is_finite():
            var axis: Vector2 = (lower[i] + upper[i]) * .5
            check(axis.distance_to(Vector2((i*2-1)*.1725,0)) < .0001, "Spindle centre off by more than 0.1 mm")
            print("Spindle radius (mm) ", snapped(axis.length() * 1000, .001))
    var cockpit: MeshInstance3D = assembly.get_node("Cockpit")
    check(cockpit.get_aabb().end.y < .965 and cockpit.get_aabb().position.z > -.585,
            "Control envelope too tall or too far forward")
    var chassis: MeshInstance3D = assembly.get_node("Chassis")
    var top := Array(chassis.mesh.get_faces()).filter(func(v): return absf(v.z+.142)<.005 and v.y>.75)
    check(not top.is_empty() and top.all(func(v): return absf(v.x)<.018), "Top tube width")
    # Exclude the seat post, whose bevel reaches 910.44 mm.
    var seat := Array(chassis.mesh.get_faces()).filter(func(v): return v.y>.915 and v.z>.06)
    check(not seat.any(func(v): return absf(v.x)<.006 and v.z>.15 and v.z<.24), "Saddle channel blocked")
    for sign_x in [-1,1]:
        for mount in [Vector3(.011,.93,.089),Vector3(.043,.936,.253)]:
            mount.x *= sign_x
            check(seat.any(func(v): return v.distance_to(mount)<.005), "Missing saddle rail mount")
    var points := Array(cockpit.mesh.get_faces())
    var tape=[]
    for surface in cockpit.mesh.get_surface_count():
        if cockpit.mesh.surface_get_material(surface).resource_name=="tape":
            tape=Array(cockpit.mesh.surface_get_arrays(surface)[Mesh.ARRAY_VERTEX])
    for side in [-1,1]:
        for contact in [Vector3(side*.111,.915,-.445),Vector3(side*.198,.805,-.438)]:
            check(tape.any(func(v): return v.distance_to(contact)<.009),"Tape missing from wing or drop")
    check(points.all(func(v): return absf(v.x)<.219), "Excessive handlebar flare")
    # The top of the one-piece wing stays flat through the stem.
    var crown := points.filter(func(v): return absf(v.x)<.035 and v.z<-.420)
    check(not crown.is_empty() and crown.all(func(v): return v.y<.911), "Protruding stem clamp")
    var cap := Vector3(0,.842,-.352) + Vector3(0,1,.275).normalized() * .0558
    check(points.any(func(v): return v.distance_to(cap)<.003), "Missing steerer cap")
    check(points.all(func(v): return absf(v.x)<.16 or v.y>.81 or v.z<-.400),
            "Long drop extends behind the bar-end plugs")
    for sign_x in [-1, 1]:
        var wing: Vector3 = Vector3(sign_x*.062,.910,-.450)
        check(points.any(func(v): return v.distance_to(wing)<.004), "Missing wing shoulder")
        var stay: Vector3 = Vector3(sign_x*.034,.610,.164)
        check(Array(chassis.mesh.get_faces()).any(func(v): return v.distance_to(stay)<.014),
                "Dropped seatstay missing")
        for centre in [Vector3(.198,.788,-.405),Vector3(.195,.835,-.498),Vector3(.194,.858,-.503)]:
            centre.x *= sign_x
            for dx in [-.013,.013]:
                var edge: Vector3 = centre + Vector3.RIGHT * dx
                check(points.any(func(v): return v.distance_to(edge)<.003), "Compact road bend changed")
        for point in [Vector3(.187,.957,-.557), Vector3(.213,.809,-.533), Vector3(.194,.861,-.528)]:
            point.x *= sign_x
            check(points.any(func(v): return v.distance_to(point) < .005), "Missing hood, brake or paddle")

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
        check(absf(wheel.get_aabb().position.y + wheel.global_position.y) < 0.001, "Tyre misses road")
        check(absf(wheel.get_aabb().size.y - 0.68) < 0.001, "Unexpected wheel diameter")
        # Sample frame vertices and edge midpoints against a 30 mm tyre envelope.
        var points: PackedVector3Array = bike.chassis.mesh.get_faces()
        var gap := INF
        var nearest := Vector3.ZERO
        for i in points.size():
            var next := i+1 if i%3!=2 else i-2
            for p: Vector3 in [points[i],(points[i]+points[next])*.5]:
                if absf(p.x)>.04:
                    continue
                var radial := Vector2(p.y-wheel.position.y,p.z-wheel.position.z).length()
                var clear := Vector2(p.x,radial-.325).length()-.015
                if clear<gap:
                    gap=clear
                    nearest=p
        print(wheel.name," sampled tyre clearance (mm) ", snapped(gap*1000,.01)," at ",nearest)
        check(gap>.003,"Frame too close to tyre")
    check(absf(rear.position.distance_to(centre)-.445)<.0001, "Chainstay length")
    check(absf(front.position.distance_to(centre)-.579)<.0001, "Front centre")
    check(absf(rear.position.y-centre.y-.072)<.0001, "Bracket drop")
    check(absf(rear.position.z-front.position.z-1.01364)<.0001, "Unexpected wheelbase")
    check(rear.position.is_equal_approx(bike.cassette.position), "Cassette off axle")
    verify_model(assembly)
    verify_drive(bike)
    for phase: float in [0.0, PI / 2, PI, TAU, 31.7]:
        bike.set_motion(1.7, phase)
        var target := Vector3(0.105, 0.1725 * cos(phase), -0.1725 * sin(phase))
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
        print("Bike passed: spindles, frame, saddle, stem, drops, controls, 64 x 116 links, 4 gears, full revolution, contact, wheelbase, coasting, camera visibility.")
    bike.free()
    quit(1 if failed else 0)
