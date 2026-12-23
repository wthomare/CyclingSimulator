extends SceneTree
# Run with Godot --headless --path src/Game --script <absolute path>.
# This test changes only the preview and never saves the portrait.
func _initialize():
    call_deferred("_test")

func _test():
    var view = SubViewportContainer.new()
    root.add_child(view)
    var viewport = SubViewport.new()
    view.add_child(viewport)
    var rider = load("res://rider/PelotonRider.cs").new()
    viewport.add_child(rider)
    var rig = rider.find_child("Skeleton3D",true,false)
    var bottle = rider.get_node("Bidon")
    var gloves=rider.find_child("RoadArms",true,false)
    # Inspect the actual targets on both surfaces. A correct skeleton can
    # still have a detached sleeve if absolute shapes store zeroes.
    var absolute=gloves.mesh.blend_shape_mode==Mesh.BLEND_SHAPE_MODE_NORMALIZED
    for surface in gloves.mesh.get_surface_count():
        var shapes=gloves.mesh.surface_get_blend_shape_arrays(surface)
        var rest=gloves.mesh.surface_get_arrays(surface)[Mesh.ARRAY_VERTEX]
        if shapes.size()!=21:
            quit(20)
            return
        if surface==1:
            # Weld UV seam duplicates by rest position. Verify all morphs
            # preserve the weld, and count the connected shells per pair.
            var reps={}
            var links={}
            var copies=[]
            for k in rest.size():
                if rest[k] in reps:
                    copies.append([k,reps[rest[k]]])
                else:
                    reps[rest[k]]=k
                    links[k]=[]
            for shape in shapes:
                var active=shape[Mesh.ARRAY_VERTEX]
                for pair in copies:
                    if active[pair[0]].distance_to(active[pair[1]])>.00001:
                        push_error("Glove seam splits in a morph")
                        quit(25)
                        return
            var indices=gloves.mesh.surface_get_arrays(surface)[Mesh.ARRAY_INDEX]
            for k in range(0,indices.size(),3):
                for j in 3:
                    var a=reps[rest[indices[k+j]]]
                    var b=reps[rest[indices[k+(j+1)%3]]]
                    links[a].append(b)
                    links[b].append(a)
            var seen={}
            var shells=0
            for key in links:
                if key in seen: continue
                shells+=1
                var stack=[key]
                while not stack.is_empty():
                    var vertex=stack.pop_back()
                    if vertex in seen: continue
                    seen[vertex]=true
                    stack.append_array(links[vertex])
            print("Connected glove shells ",shells)
            if shells!=2:
                quit(26)
                return
        for j in range(4,12):
            var maximum=0.
            var target=shapes[j][Mesh.ARRAY_VERTEX]
            for k in rest.size():
                var delta=target[k]-rest[k] if absolute else target[k]
                if (surface==0 or rest[k].y>0.96 or (rest[k].x>0)!=(j>=8)) and delta.length()>.00001:
                    push_error("Finger target moves unrelated geometry: "+str([surface,j,k,delta]))
                    quit(23)
                    return
                maximum=maxf(maximum,delta.length())
            if surface==1 and (maximum < .001 or maximum > .0035):
                push_error("Finger target "+str(j)+" "+str(maximum))
                quit(21)
                return
    print("Finger isolation OK across both arm surfaces")
    var individual=false
    var dock = bottle.transform
    var prev = dock
    var palm = rig.find_bone("R_Palm")
    var skull = rig.find_bone("Head")
    var collar = rig.find_bone("R_Clavicle")
    var arm = rig.find_bone("R_UpperArm")
    var joint = Vector3(.18,1.306,-.239)
    var grip = Vector3(.194,.915,-.505)
    var sip_frames = 0
    var drift = 0.
    var step = 0.
    var slip = 0.
    var wrist = Vector3(.201,.953,-.451)
    var wrist_jump = 0.
    var last_wrist = wrist
    rider.Pedalling = true
    rider.Effort = .8
    for i in 550:
        rider.FollowBars(0.,8.,true,false,1./60)
        if i==120: rider.RequestDrink()
        rider.Animate(i*.14,0.,0.,1./60)
        individual = individual or abs(gloves.get_blend_shape_value(8)-gloves.get_blend_shape_value(11))>.15
        var current = rig.get_bone_global_pose(palm)*wrist
        wrist_jump = maxf(wrist_jump,last_wrist.distance_to(current))
        last_wrist = current
        var distance = (rig.get_bone_global_pose(skull)*Vector3(0,1.431,-.404)).distance_to(bottle.transform*Vector3(0,.123,0))
        if distance < .001: sip_frames+=1
        if bottle.position.distance_to(dock.origin)>.001:
            slip=maxf(slip,(rig.get_bone_global_pose(palm)*grip).distance_to(bottle.transform*Vector3(.034,.037,.006)))
        drift=maxf(drift,(rig.get_bone_global_pose(collar)*joint).distance_to(rig.get_bone_global_pose(arm)*joint))
        step=maxf(step,bottle.position.distance_to(prev.origin))
        prev=bottle.transform
    print("Drink frames ",sip_frames,", hand slip mm ",slip*1000,", shoulder drift mm ",drift*1000,", wrist step mm ",wrist_jump*1000,", bottle step mm ",step*1000,", fatigue ",rider.Fatigue)
    if rider.Drinking or not bottle.transform.is_equal_approx(dock) or sip_frames<50 or slip>.001 or drift>.006 or step>.06 or wrist_jump>.065 or rider.Fatigue<=0.:
        quit(1)
        return
    # Keep both hands on the bars during the climb. As soon as a
    # suitable straight appears the automatic drink becomes eligible.
    rider.Effort=.6
    for i in 4800:
        rider.FollowBars(6.,4.,true,true,.1)
        rider.Animate(i*.58,1.,0.,.1)
    if rider.Drinking or rider.Fatigue<.08:
        quit(5)
        return
    rider.FollowBars(0.,8.,true,false,.1)
    if not rider.Drinking:
        quit(6)
        return
    if not individual:
        quit(22)
        return
    var before = rider.find_child("Portrait",true,false).mesh
    rider.EditFace()
    var layer = view.get_node("Visage")
    var sliders = layer.find_children("*","HSlider",true,false)
    if sliders.size()!=4 or layer.get_viewport()!=root:
        quit(2)
        return
    for slider in sliders: slider.value = 0
    var neutral = rider.find_child("Portrait",true,false).mesh
    for slider in sliders: slider.value = 100
    var after = rider.find_child("Portrait",true,false).mesh
    var displacement = 0.
    for j in neutral.get_surface_count():
        var a = neutral.surface_get_arrays(j)
        var b = after.surface_get_arrays(j)
        if a[Mesh.ARRAY_BONES]!=b[Mesh.ARRAY_BONES] or a[Mesh.ARRAY_WEIGHTS]!=b[Mesh.ARRAY_WEIGHTS]:
            quit(3)
            return
        for i in a[Mesh.ARRAY_VERTEX].size():
            displacement=maxf(displacement,a[Mesh.ARRAY_VERTEX][i].distance_to(b[Mesh.ARRAY_VERTEX][i]))
    print("Portrait maximum displacement mm ",displacement*1000)
    rider.EditFace()
    if layer.visible or displacement<.004 or displacement>.016 or not before:
        quit(4)
        return
    quit(0)
