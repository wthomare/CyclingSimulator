extends SceneTree
# Evaluate the actual skin and morph targets at matching raglan seam vertices.
# No renderer, Bluetooth connection or user profile is required.
func _initialize():
    call_deferred("test")

func garment(part):
    var m=part.mesh
    for s in m.get_surface_count():
        if m.surface_get_material(s).resource_name!="Race cut": continue
        var arrays=m.surface_get_arrays(s)
        var morph=[]
        for shape in m.surface_get_blend_shape_arrays(s):
            morph.append(shape[Mesh.ARRAY_VERTEX])
        return {"triangles":arrays[Mesh.ARRAY_INDEX],"points":arrays[Mesh.ARRAY_VERTEX],"bones":arrays[Mesh.ARRAY_BONES],
                "weights":arrays[Mesh.ARRAY_WEIGHTS],"morph":morph,"part":part,
                "absolute":m.blend_shape_mode==Mesh.BLEND_SHAPE_MODE_NORMALIZED}
    return {}

func vertex(data,i,transforms):
    var rest=data.points[i]
    var v=rest
    for k in data.morph.size():
        var target=data.morph[k][i]
        v+=(target-rest if data.absolute else target)*data.part.get_blend_shape_value(k)
    var result=Vector3.ZERO
    for k in range(i*4,i*4+4):
        if data.weights[k]>0:
            result+=data.weights[k]*(transforms[data.bones[k]]*v)
    return result

func test():
    var avatar=load("res://rider/PelotonRider.cs").new()
    root.add_child(avatar)
    var rig=avatar.find_child("Skeleton3D",true,false)
    var shirt=garment(avatar.find_child("RoadUpper",true,false))
    var arms=garment(avatar.find_child("RoadArms",true,false))
    var skin=arms.part.skin
    var index={}
    for i in shirt.points.size(): index[shirt.points[i]]=i
    var pairs=[]
    for j in arms.points.size():
        if index.has(arms.points[j]): pairs.append([index[arms.points[j]],j])
    print("Matching seam vertices ",pairs.size())
    if pairs.size()<12:
        quit(2)
        return
    var bones=[]
    for i in skin.get_bind_count():
        var id=rig.find_bone(skin.get_bind_name(i))
        if id<0: id=skin.get_bind_bone(i)
        if id<0:
            quit(3)
            return
        bones.append(id)
    # Inspect the skin around the socket too. Two matching seam vertices
    # can coincide even when the triangles beside the seam are stretched.
    var edges=[]
    for part in [shirt,arms]:
        var tris=part.triangles
        for i in range(0,tris.size(),3):
            var a=tris[i]
            var b=tris[i+1]
            var p=part.points[a]
            if p.distance_to(Vector3(.18,1.306,-.239))>.112: continue
            var length=p.distance_to(part.points[b])
            if length>.005 and i%21==0: edges.append([part,a,b,length])
    var elbows=[]
    for i in range(0,arms.triangles.size(),21):
        var a=arms.triangles[i]
        var b=arms.triangles[i+1]
        var p=arms.points[a]
        if Vector3(absf(p.x),p.y,p.z).distance_to(Vector3(.218,1.055,-.182))>.082: continue
        var length=p.distance_to(arms.points[b])
        if length>.003: elbows.append([a,b,length])
    var elbow_stretch=0.
    var max_socket_gap=0.
    var sockets=[]
    for side in [-1,1]:
        var chain=[]
        for joint in ["Clavicle","Scapula","Deltoid","Hinge","UpperArm"]:
            var bone=rig.find_bone(("L_" if side<0 else "R_")+joint)
            if bone<0:
                quit(5)
                return
            chain.append(bone)
        sockets.append([Vector3(side*.180,1.306,-.239),chain])
    var max_stretch=0.
    var max_gap=0.
    var max_step=0.
    var max_left=0.
    var max_wrist=0.
    var queued=false
    var drinking=false
    var left=rig.find_bone("L_Palm")
    var fore=rig.find_bone("R_Elbow")
    var palm=rig.find_bone("R_Palm")
    var last=null
    var wrist=Vector3(.201,.953,-.451)
    avatar.Pedalling=true
    avatar.Effort=.67
    for frame in 900:
        var grade=4. if frame<100 else (7. if frame<540 else (-6. if frame<770 else 0.))
        var standing=frame>=220 and frame<540
        avatar.FollowBars(grade,12.,true,standing,1./60)
        if frame==56:
            avatar.RequestDrink()
            queued=avatar.DrinkQueued
        avatar.Animate(frame*.143,float(standing),float(grade<0),1./60)
        if avatar.Drinking:
            drinking=true
            var point=Vector3(-.194,.915,-.505)
            max_left=maxf(max_left,(rig.get_bone_global_pose(left)*point).distance_to(point))
        var pos=rig.get_bone_global_pose(palm)*wrist
        if last!=null: max_step=maxf(max_step,last.distance_to(pos))
        last=pos
        max_wrist=maxf(max_wrist,pos.distance_to(rig.get_bone_global_pose(fore)*wrist))
        # The secondary muscle driver and both arm axes share the socket,
        # even while the right hand leaves the bars to lift the bottle.
        for socket in sockets:
            var pivot=rig.get_bone_global_pose(socket[1][0])*socket[0]
            for bone in socket[1]:
                var center=rig.get_bone_global_pose(bone)*socket[0]
                max_socket_gap=maxf(max_socket_gap,pivot.distance_to(center))
        if frame%3!=0: continue
        var transforms=[]
        for k in bones.size():
            transforms.append(rig.get_bone_global_pose(bones[k])*skin.get_bind_pose(k))
        if frame%12==0:
            for edge in elbows:
                var a=vertex(arms,edge[0],transforms)
                var b=vertex(arms,edge[1],transforms)
                elbow_stretch=maxf(elbow_stretch,a.distance_to(b)/edge[2])
            for edge in edges:
                var a=vertex(edge[0],edge[1],transforms)
                var b=vertex(edge[0],edge[2],transforms)
                max_stretch=maxf(max_stretch,a.distance_to(b)/edge[3])
        for pair in pairs:
            max_gap=maxf(max_gap,vertex(shirt,pair[0],transforms).distance_to(vertex(arms,pair[1],transforms)))
    print("Sampled elbow edges ",elbows.size()," max length ratio ",elbow_stretch)
    print("Shoulder joint gap mm ",1000*max_socket_gap)
    print("Sampled shoulder edges ",edges.size()," max length ratio ",max_stretch)
    print("Seam mm ",1000*max_gap," left grip mm ",1000*max_left," wrist gap mm ",1000*max_wrist," step mm ",1000*max_step," queued ",queued," drank ",drinking)
    quit(0 if elbows.size()>100 and elbow_stretch<2 and max_socket_gap<.0001 and edges.size()>20 and max_stretch<2 and queued and drinking and not avatar.Drinking and max_gap<.001 and max_left<.001 and max_wrist<.001 and max_step<.045 else 4)
