extends SceneTree

# The script does not use a ride, sensors, local preferences or the database.
func _initialize():
    var camera = Camera3D.new()
    root.add_child(camera)
    camera.position = Vector3(0, 1.3, 1)
    camera.rotation_degrees.x = -14
    var failures = 0
    for shader in ["atlas", "structure", "helix", "cascade"]:
        var mat = ShaderMaterial.new()
        mat.shader = load("res://" + shader + ".gdshader")
        if not mat.shader or mat.shader.get_shader_uniform_list().is_empty():
            push_error("Could not compile " + shader)
            failures += 1
            continue
        var tile = MeshInstance3D.new()
        var mesh = PlaneMesh.new()
        mesh.size = Vector2(7.68, 12)
        mesh.subdivide_depth = 6
        var arrays = mesh.get_mesh_arrays()
        var uv = arrays[Mesh.ARRAY_TEX_UV]
        var color = PackedColorArray()
        for i in uv.size():
            uv[i] = uv[i] * Vector2(7.68, 12) - Vector2(3.84, 0)
            color.append(Color(0, 0, 1, 0))
        arrays[Mesh.ARRAY_TEX_UV] = uv
        arrays[Mesh.ARRAY_COLOR] = color
        arrays[Mesh.ARRAY_TEX_UV2] = uv
        var surface = ArrayMesh.new()
        surface.add_surface_from_arrays(Mesh.PRIMITIVE_TRIANGLES, arrays)
        tile.mesh = surface
        tile.position.z = -6
        tile.material_override = mat
        if shader == "atlas":
            for id in ["road_relief", "road_traces"]:
                var tex = load("res://" + id + ".png")
                var expected = Vector2(2048 if id == "road_relief" else 512, 2048)
                if not tex or tex.get_size() != expected or not tex.get_image().has_mipmaps():
                    push_error("Incorrect texture " + id)
                    failures += 1
                    continue
                mat.set_shader_parameter(id, tex)
            mat.set_shader_parameter("bike", Vector3.ZERO)
            mat.set_shader_parameter("forward_dir", Vector3(0, 0, -1))
        else:
            tile.position.z = -20
        root.add_child(tile)
    for i in 12:
        await process_frame
    print("Road materials: ", failures, " failures")
    quit(1 if failures else 0)
