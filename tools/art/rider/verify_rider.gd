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
    if not _check_nape(portrait.mesh):
        _fail("Missing hair taper or discontinuous neck profile")
        return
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
    # Moving an unused bone is invisible. Check the actual imported skin
    # bindings, including the portrait, independently of the motion tests.
    var influences={}
    for section in ["RoadArms","RoadUpper","RoadLower","Portrait","Eyes"]:
        var part=rider.find_child(section,true,false) as MeshInstance3D
        for surface in part.mesh.get_surface_count():
            var data=part.mesh.surface_get_arrays(surface)
            for index in data[Mesh.ARRAY_WEIGHTS].size():
                var weight=data[Mesh.ARRAY_WEIGHTS][index]
                if weight<0 or not is_finite(weight):
                    _fail("Invalid skin influence in "+section)
                    return
                if weight>.01:
                    var binding=data[Mesh.ARRAY_BONES][index]
                    influences[part.skin.get_bind_name(binding)]=true
    for label in ["Lumbar","Thoracic","Neck","CervicalMid","CervicalUpper","L_Scapula","R_Scapula","L_Eye","R_Eye"]:
        if not influences.has(label):
            _fail("No skin influence for "+label)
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
                    if pattern[j].y > 1.98 and weight > .001 and bones[4*j+k] not in [hands[1],hands[4]]:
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
    if not _check_stability():
        _fail("Upper body stability, articulation or attachment failed")
        return
    if not _check_load():
        _fail("Dynamic contact or head stabilisation failed")
        return
    if not _check_activity():
        _fail("Missing neck mobility, alternating contraction or respiratory recovery")
        return
    quit(0)

func _check_nape(mesh: Mesh) -> bool:
    # Compare corresponding midline sections of the imported hair and skin.
    # Use interpolation because cutting the hairline adds new edge vertices.
    var skin: Array[Vector2]=[]
    var hair: Array[Vector2]=[]
    for surface in mesh.get_surface_count():
        var mat=mesh.surface_get_material(surface) as BaseMaterial3D
        if not mat: continue
        var is_hair=mat.resource_name.begins_with("Short hair")
        if is_hair:
            if not mat.albedo_texture or mat.transparency==BaseMaterial3D.TRANSPARENCY_DISABLED:
                return false
        elif not mat.resource_name.begins_with("Portrait"):
            continue
        var points: PackedVector3Array=mesh.surface_get_arrays(surface)[Mesh.ARRAY_VERTEX]
        for p in points:
            if absf(p.x)<.0008 and p.z>-.230 and p.y<1.48:
                var section=Vector2(p.y,p.z)
                if is_hair: hair.append(section)
                elif not skin.has(section): skin.append(section)
    if skin.size()<12 or hair.size()<5: return false
    skin.sort()
    var peak=0.
    var edge=INF
    var slope=0.
    for i in range(1,skin.size()):
        var a=skin[i-1]
        var b=skin[i]
        if b.x-a.x<.0001: continue
        if a.x>1.38:
            slope=maxf(slope,absf((b.y-a.y)/(b.x-a.x)))
        for p in hair:
            if p.x<a.x or p.x>b.x: continue
            var lift=p.y-remap(p.x,a.x,b.x,a.y,b.y)
            peak=maxf(peak,lift)
            edge=minf(edge,lift)
    print("Hair relief mm ",edge*1000," to ",peak*1000," nape max slope ",slope)
    return edge>=0. and edge<.0015 and peak>.004 and peak<.009 and slope<.85

func _check_activity() -> bool:
    var rider=load("res://rider/PelotonRider.cs").new()
    root.add_child(rider)
    var rig=rider.find_child("Skeleton3D",true,false)
    var head=rig.find_bone("Head")
    var chest=rig.find_bone("Shoulders")
    var eye=rig.find_bone("R_Eye")
    if eye<0: return false
    var centre=Vector3(.031724,1.498964,-.3652865)
    var phase=0.
    var low=INF
    var high=-INF
    var amplitude=[0.,0.,0.]
    var legs=[Vector4.ZERO,Vector4.ZERO]
    var drift=0.
    var delay=0.
    var peaks=[0,0,0]
    var last=0.
    for i in 2400:
        var stage=0 if i<360 else (1 if i<1200 else 2)
        rider.Pedalling=stage==1
        rider.Effort=1. if stage==1 else 0.
        if stage==1: phase=fmod(phase+TAU/48.,TAU)
        rider.Animate(phase,0.,0.,1./60.)
        var skull=rig.get_bone_global_pose(head)
        var relative=(rig.get_bone_global_pose(chest).basis.inverse()*skull.basis).get_euler().x
        drift=maxf(drift,(skull*centre).distance_to(rig.get_bone_global_pose(eye)*centre))
        var breath=rider.RespiratoryLoad()
        if stage==1:
            low=minf(low,relative)
            high=maxf(high,relative)
        if i<360 or (i>=840 and i<1200) or i>=2040:
            amplitude[stage]=maxf(amplitude[stage],absf(breath.x))
            if breath.x>0 and last<=0: peaks[stage]+=1
        if i>=1200 and i<1320: delay=maxf(delay,absf(breath.x))
        last=breath.x
        for j in 2:
            var load=rider.MuscleLoad(j==1)
            if not load.is_finite(): return false
            if i>=1260 and load.length()>.001: return false
            if i>840 and stage==1:
                legs[j]=legs[j].max(load)
                if load.x>.65 and rider.MuscleLoad(j==0).x>.08: return false
    rider.queue_free()
    print("2400 poses. Neck pitch span deg ",rad_to_deg(high-low)," eye centre drift mm ",drift*1000,
          " breaths/6s ",peaks," amplitudes ",amplitude," early recovery ",delay," muscle peaks ",legs)
    for leg in legs:
        for i in 4:
            if leg[i]<.75: return false
    return drift<.0001 and high-low>deg_to_rad(8.) and high-low<deg_to_rad(30.) and amplitude[0]>.25 and amplitude[1]>.90 and delay>.65 and amplitude[2]<.48 and peaks[1]>peaks[0] and peaks[1]>peaks[2]

func _check_load() -> bool:
    # Swing the entire bicycle about the tyres. Measure relative to the road
    # to catch a rider who is stable only in the bike's rotating local frame.
    var rider=load("res://rider/PelotonRider.cs").new()
    root.add_child(rider)
    var rig=rider.find_child("Skeleton3D",true,false)
    var cleat=-Vector3(0,.077,.105).rotated(Vector3.RIGHT,-.045)
    var max_foot=0.
    var max_joint=0.
    var max_sway=0.
    var dt=1./60.
    var phase=0.
    for mode in [[52.,8.,1.,0.],[68.,7.,1.,0.],[82.,6.,1.,0.],[78.,6.,0.,0.],[120.,0.,0.,0.],[92.,-8.,0.,1.],[0.,-5.,0.,.75],[0.,0.,0.,0.]]:
        var rpm=mode[0]
        var stand=mode[2]
        rider.Pedalling=rpm>0
        rider.Effort=.95 if rpm>0 else 0.
        for i in 360:
            phase=fmod(phase+dt*rpm*TAU/60.,TAU)
            var bank=.046*stand*sin(phase)+(.29*sin(i*dt*1.6) if mode[3]>0 else 0.)
            rider.Bend=lerpf(rider.Bend,bank,1.-exp(-5.*dt))
            rider.FollowBars(mode[1],14.,true,stand>0,dt)
            rider.Animate(phase,stand,mode[3],dt)
            var helmet=rig.get_bone_global_pose(rig.find_bone("Head"))
            var world=Basis(Vector3.BACK,rider.Bend)*helmet.basis
            if stand>0 and i>120:
                max_sway=maxf(max_sway,absf(world.get_euler().z))
            for side in [-1,1]:
                var prefix="L_" if side<0 else "R_"
                var ankle=rig.get_bone_global_pose(rig.find_bone(prefix+"Foot"))
                var pedal=Vector3(side*.105,.31+side*.1725*cos(phase),-side*.1725*sin(phase))
                max_foot=maxf(max_foot,(ankle*cleat).distance_to(pedal))
                var arm=rig.get_bone_global_pose(rig.find_bone(prefix+"UpperArm"))
                var clavicle=rig.get_bone_global_pose(rig.find_bone(prefix+"Clavicle"))
                var pivot=Vector3(side*.18,1.306,-.239)
                max_joint=maxf(max_joint,(arm*pivot).distance_to(clavicle*pivot))
    print("2880 poses, dynamic cleats mm ",max_foot*1000," shoulder mm ",max_joint*1000," standing skull roll deg ",rad_to_deg(max_sway))
    rider.queue_free()
    return max_foot<=.002 and max_joint<=.001 and max_sway<deg_to_rad(2.)

func _check_stability() -> bool:
    var previous=Vector3.ZERO
    for hz in [30,60,120]:
        var rider=load("res://rider/PelotonRider.cs").new()
        root.add_child(rider)
        rider.Pedalling=true
        rider.Effort=.82
        var rig=rider.find_child("Skeleton3D",true,false)
        var bones={}
        for label in ["Pelvis","Lumbar","Thoracic","Shoulders","Neck","CervicalMid","CervicalUpper","Head","L_Clavicle","R_Clavicle","L_UpperArm","R_UpperArm","L_Elbow","R_Elbow","L_Cuff","R_Cuff"]:
            bones[label]=rig.find_bone(label)
            if bones[label]<0: return false
        var dt=1./hz
        var max_joint=0.
        var max_roll=0.
        var max_skull=0.
        var tip=Vector3(0,1.56,-.39)
        var last=Vector3.ZERO
        var worst=0.
        for frame in 20*hz:
            var t=(frame+1)*dt
            var standing=t>=5 and t<9
            var grade=7 if t>=4 and t<13 else (-7 if t>=13 and t<18 else 0)
            rider.Bend=.15*sin(t*2.)*smoothstep(10.,11.,t)
            rider.FollowBars(grade,14.,true,standing,dt)
            rider.Animate(t*TAU*1.35,float(standing),float(grade<0),dt)
            var chest=rig.get_bone_global_pose(bones.Shoulders)*rig.get_bone_global_rest(bones.Shoulders).affine_inverse()
            var skull=rig.get_bone_global_pose(bones.Head)
            var neck=rig.get_bone_global_pose(bones.Neck)
            var c7=Vector3(0,1.346,-.224)
            var head=Vector3(0,1.452,-.260)
            max_joint=maxf(max_joint,(chest*c7).distance_to(neck*c7))
            var chain=[rig.get_bone_global_pose(bones.Pelvis),rig.get_bone_global_pose(bones.Lumbar),
                rig.get_bone_global_pose(bones.Thoracic),chest,neck,rig.get_bone_global_pose(bones.CervicalMid),
                rig.get_bone_global_pose(bones.CervicalUpper),skull]
            var pivots=[Vector3(0,1.076,.101),Vector3(0,1.175,.015),Vector3(0,1.264,-.104),
                c7,Vector3(0,1.385,-.242),Vector3(0,1.423,-.253),head]
            for j in pivots.size():
                max_joint=maxf(max_joint,(chain[j]*pivots[j]).distance_to(chain[j+1]*pivots[j]))
            for side in [-1,1]:
                var prefix="L_" if side<0 else "R_"
                var arm=rig.get_bone_global_pose(bones[prefix+"UpperArm"])
                var clavicle=rig.get_bone_global_pose(bones[prefix+"Clavicle"])
                var forearm=rig.get_bone_global_pose(bones[prefix+"Elbow"])
                var cuff=rig.get_bone_global_pose(bones[prefix+"Cuff"])
                var elbow=Vector3(side*.218,1.055,-.182)
                var wrist=Vector3(side*.201,.953,-.451)
                var root_joint=Vector3(side*.180,1.306,-.239)
                var sternum=Vector3(side*.022,1.303,-.265)
                max_joint=maxf(max_joint,(clavicle*sternum).distance_to(chest*sternum))
                max_joint=maxf(max_joint,(arm*root_joint).distance_to(clavicle*root_joint))
                max_joint=maxf(max_joint,(arm*elbow).distance_to(forearm*elbow))
                max_joint=maxf(max_joint,(forearm*wrist).distance_to(cuff*wrist))
            if t>2 and t<4:
                max_roll=maxf(max_roll,absf(chest.basis.get_euler().z))
                max_skull=maxf(max_skull,absf(skull.basis.get_euler().z))
            if frame>0: worst=maxf(worst,(skull*tip).distance_to(last)/dt)
            last=skull*tip
            if not last.is_finite(): return false
        print("Torso ",hz," Hz, joints mm ",max_joint*1000," roll chest/head ",max_roll," / ",max_skull," peak m/s ",worst," convergence mm ",0 if hz==30 else previous.distance_to(last)*1000)
        if max_joint>.001 or max_roll<.004 or max_skull>max_roll*.5 or worst>1.5: return false
        if hz!=30 and previous.distance_to(last)>.003: return false
        previous=last
        rider.queue_free()
    return true

func _check_transfers() -> bool:
    var avatar=load("res://rider/PelotonRider.cs").new()
    root.add_child(avatar)
    var rig=avatar.find_child("Skeleton3D",true,false)
    var hands=avatar.find_child("RoadArms",true,false) as MeshInstance3D
    if hands.get_blend_shape_count()!=21: return false
    var one_at_a_time=false
    var opened=[false,false]
    # Position of the grip axis inside the palm in the original hood pose.
    for pose in [[4.,Vector3(.113,.902,-.445)],[-3.,Vector3(.198,.794,-.442)],[-6.,Vector3(.196,.816,-.484)],[0.,Vector3(.194,.915,-.505)]]:
        for i in 265:
            avatar.FollowBars(pose[0],12.,true,false,1./60)
            avatar.Animate(i*.11,0.,.75 if pose[0]<0 else 0.,1./60)
            var left=hands.get_blend_shape_value(0)
            var right=hands.get_blend_shape_value(1)
            for side in 2:
                var release=hands.get_blend_shape_value(2+side)
                if release>.95: opened[side]=true
                if release+hands.get_blend_shape_value(side)>1.0001: return false
                if i>=210 and release>.001: return false
            if left>.999 and right<.001: one_at_a_time=true
            if left>.001 and left<.999 and right>.001 and right<.999: return false
            if i<240: continue
            var amount=1. if pose[0]>0 else 0.
            if absf(left-amount)>.0001 or absf(right-amount)>.0001: return false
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
                if pose[0]<0 and (index*pad).distance_to(palm*pad)>.001: return false
                if pose[0]>0:
                    var cuff=rig.get_bone_global_pose(rig.find_bone("L_Cuff" if side<0 else "R_Cuff"))
                    var wrist=cuff*Vector3(side*.201,.953,-.451)
                    if absf(wrist.x-expected.x)>.012: return false
    print("Both hands settled on tops, drops and hoods. Independent transfer: ",one_at_a_time)
    return one_at_a_time and opened.all(func(value): return value)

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
