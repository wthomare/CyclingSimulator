extends SceneTree

# Run from the repository with --path src/Game --script <absolute path to this file>.
# CYCLING_ART_OUTPUT is a temporary directory. Add -- --film to write a 30 fps sequence.
var folder: String
var view
var camera: Camera3D
var assembly: Node3D
var phase_light: SpotLight3D

func _initialize():
    call_deferred("exercise")

func check(condition: bool, message: String) -> bool:
    if not condition:
        push_error(message)
        quit(3)
    return condition

func capture(filename: String):
    await RenderingServer.frame_post_draw
    var image := root.get_texture().get_image()
    if not check(image != null and not image.is_empty(), "Missing rendered pixels"):
        return
    var path := folder.path_join(filename)
    var result := image.save_jpg(path, .97) if filename.ends_with(".jpg") else image.save_png(path)
    check(result == OK, "Could not write " + filename)

func position_camera(eye: Vector3, target: Vector3, fov: float):
    camera.position = eye
    camera.basis = Basis.looking_at(target - eye)
    camera.fov = fov

func exercise():
    folder = OS.get_environment("CYCLING_ART_OUTPUT")
    if not check(DirAccess.dir_exists_absolute(folder), "Set CYCLING_ART_OUTPUT to an existing directory"):
        return
    view = load("res://CircuitView.cs").new()
    root.add_child(view)
    view.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
    await process_frame
    var viewport: SubViewport = view.get_child(0)
    camera = viewport.get_camera_3d()
    assembly = view.find_child("Assembly", true, false)
    phase_light = view.find_child("PortalReflection", true, false)
    if not check(camera != null and assembly != null and phase_light != null, "Missing camera, rig or lighting"):
        return
    # Drive a fixed phase without involving the trainer or the activity database.
    view.set_process(false)
    view.Observe(0.0, 76.0, true)
    view._process(.23)
    var rear_eye := camera.position
    var torso: MeshInstance3D = assembly.find_child("RoadUpper", true, false)
    var arms: MeshInstance3D = assembly.find_child("RoadArms", true, false)
    if not check(not phase_light.visible and torso.is_visible_in_tree(), "Unexpected initial lighting or avatar"):
        return
    view.Observe(15.0, 76.0, true)
    view._process(1.0)
    if not check(phase_light.visible and phase_light.light_energy > 2.0, "Portal did not illuminate the subject"):
        return
    await capture("suivi.png")
    view.FirstPerson = true
    view._process(0.0)
    var rider_meshes := assembly.get_child(1).find_children("*", "MeshInstance3D", true, false)
    if not check(rider_meshes.all(func(m): return m.is_visible_in_tree() == (m == arms)) and camera.current, "Unexpected cockpit body or gloves"):
        return
    await capture("guidon.png")
    view.FirstPerson = false
    view.RotateView(1.48)
    view._process(0.0)
    var meshes := assembly.find_children("*", "MeshInstance3D", true, false)
    if not check(torso.is_visible_in_tree() and camera.position.z < 0 and meshes.size() > 2 and meshes.all(func(m): return m.layers == 2), "Missing side view, subject meshes or light layers"):
        return
    await capture("trois-quarts.png")
    view.CentreView()
    view._process(0.0)
    if not check(camera.position.is_equal_approx(rear_eye), "Exterior camera failed to re-centre"):
        return
    position_camera(Vector3(1.25, 1.62, -1.24), Vector3(0, 1.22, -.24), 37)
    await capture("detail.png")
    if OS.get_cmdline_user_args().has("--portraits"):
        view.CentreView()
        view.RotateView(2.51)
        view.ZoomView(6)
        view._process(0.0)
        if not check(camera.fov < 37 and camera.position.z < -.8, "Portrait zoom did not reach the face"):
            return
        await capture("face.png")
        view.RotateView(-.57)
        view._process(0.0)
        await capture("portrait.png")
        var glasses: Node3D = assembly.find_child("Eyewear", true, false)
        if not check(glasses != null and glasses.is_visible_in_tree(), "Missing glasses in the close-up"):
            return
        glasses.visible = false
        await capture("sans-verre.png")
        view.RotateView(-1.0)
        view._process(0.0)
        await capture("profil.png")
        glasses.visible = true
        view.Observe(0.0, 0.0, true)
        view.RotateView(.85)
        view._process(1.0)
        await capture("lumiere-naturelle.png")
        view.Observe(15.0, 0.0, true)
        view.RotateView(-.85)
        view._process(1.0)
        if OS.get_cmdline_user_args().has("--portrait-film"):
            var previous := 0.0
            for frame in range(120):
                var weight := smoothstep(0, 119, frame)
                var azimuth := 1.65 + 1.35 * weight
                view.RotateView(azimuth - (1.57 if frame == 0 else previous))
                previous = azimuth
                view.Observe(15.0, 72.0, true)
                view._process(1.0/30)
                await capture("angle%04d.jpg" % frame)
    if OS.get_cmdline_user_args().has("--film"):
        print("Recording simulated passage")
        for i in range(210):
            var t := i / 30.0
            var metres := 1.0 + 4.0*t
            # One second integration interval for distance, 1/30 s for crank phase.
            view.Observe(metres, 0.0, true)
            view._process(1.0)
            view.Observe(metres, 76.0, true)
            view._process(1.0/30)
            var mix_value := smoothstep(.7, 6.4, t)
            var angle := lerpf(-.72, .82, mix_value)
            var orbit := Vector3(2.85*cos(angle), 1.22+.22*mix_value, 2.85*sin(angle))
            position_camera(orbit, Vector3(0,.82,-.06), 42)
            await capture("frame%04d.jpg" % i)
    print("ART_PASS: follow camera, cockpit, portal illumination and subject meshes")
    quit()
