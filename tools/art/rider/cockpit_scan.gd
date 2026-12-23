extends SceneTree

# Extract the exact cockpit and the skin matrices, including morph weights,
# so the offline clearance check can use the actual vertices on every frame.
func _initialize(): call_deferred("run")

func put(file,points):
    file.store_32(points.size())
    file.store_buffer(points.to_byte_array())

func run():
    var avatar=load("res://rider/PelotonRider.cs").new()
    root.add_child(avatar)
    var bike=load("res://bike/AeroBike.tscn").instantiate()
    root.add_child(bike)
    var cockpit=bike.get_node("Assembly/Cockpit")
    var rig=avatar.find_child("Skeleton3D",true,false)
    var arms=avatar.find_child("RoadArms",true,false)
    var skin=arms.skin
    var m=arms.mesh
    var f=FileAccess.open(OS.get_environment("CYCLING_SCAN"),FileAccess.WRITE)
    put(f,cockpit.transform*cockpit.mesh.get_faces())
    var glove=m.surface_get_arrays(1)
    put(f,glove[Mesh.ARRAY_VERTEX])
    put(f,glove[Mesh.ARRAY_BONES])
    put(f,glove[Mesh.ARRAY_WEIGHTS])
    var morphs=m.surface_get_blend_shape_arrays(1)
    f.store_32(morphs.size())
    f.store_32(m.blend_shape_mode==Mesh.BLEND_SHAPE_MODE_NORMALIZED)
    for shape in morphs: put(f,shape[Mesh.ARRAY_VERTEX])
    var bones=[]
    for i in skin.get_bind_count():
        var id=rig.find_bone(skin.get_bind_name(i))
        if id<0: id=skin.get_bind_bone(i)
        bones.append(id)
    f.store_32(bones.size())
    avatar.Pedalling=true
    var rpm=90.
    if not OS.get_cmdline_user_args().is_empty(): rpm=OS.get_cmdline_user_args()[0].to_float()
    var grips="--grips" in OS.get_cmdline_user_args()
    for i in range(-120,1120 if grips else 350):
        var grade=[0.,5.,-6.,-3.][maxi(0,i)/280] if grips else 0.
        avatar.FollowBars(grade,12. if grips else 8.,true,false,1./60)
        if i==0 and not grips: avatar.RequestDrink()
        avatar.Animate(i*TAU*rpm/3600.,0.,0.,1./60)
        if i<0: continue
        for j in morphs.size(): f.store_float(arms.get_blend_shape_value(j))
        for j in bones.size()+1:
            var tr=avatar.get_node("Bidon").transform if j==bones.size() else rig.get_bone_global_pose(bones[j])*skin.get_bind_pose(j)
            f.store_buffer(PackedVector3Array([tr.basis.x,tr.basis.y,tr.basis.z,tr.origin]).to_byte_array())
    f.close()
    quit()
