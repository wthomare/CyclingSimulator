extends Node3D
## Baked aero road bike. Animation is visual only, in metres and crank radians.

@onready var chassis: MeshInstance3D = $Assembly/Chassis
@onready var front_wheel: MeshInstance3D = $Assembly/FrontWheel
@onready var rear_wheel: MeshInstance3D = $Assembly/RearWheel
@onready var crank: MeshInstance3D = $Assembly/Crank
@onready var right_pedal: MeshInstance3D = $Assembly/PedalRight
@onready var left_pedal: MeshInstance3D = $Assembly/PedalLeft
@onready var cassette: MeshInstance3D = $Assembly/Cassette
@onready var guide: MeshInstance3D = $Assembly/GuidePulley
@onready var tension: MeshInstance3D = $Assembly/TensionPulley

const PITCH := .0127
const CRANK_LENGTH := .1725
const LINKS := 116
const SAMPLES := 64
const TEETH := [50, 20, -12, 16]
var chain: Array[MultiMesh] = []
var motion: Array[PackedFloat32Array] = []
var travel := 0.0
var last_phase := 0.0
var last_frame := -1

func _ready() -> void:
    for template: MeshInstance3D in [$Assembly/InnerLink, $Assembly/OuterLink]:
        var group := MultiMeshInstance3D.new()
        var links := MultiMesh.new()
        links.transform_format = MultiMesh.TRANSFORM_3D
        links.mesh = template.mesh
        links.instance_count = LINKS >> 1
        group.name = str(template.name) + "s"
        group.layers = 2
        group.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
        group.multimesh = links
        group.custom_aabb = AABB(Vector3(.04,.12,-.115),Vector3(.022,.31,.69))
        chain.append(links)
        template.free()
        $Assembly.add_child(group)
    _bake_chain()
    set_motion(0.,0.)

# Common tangents and pitch circles in the drive plane. A negative radius
# reverses the wrap at the upper pulley.
func _bake_chain() -> void:
    var centres: Array[Vector2] = []
    var radii: Array[float] = []
    var angles: Array[float] = []
    for gear: MeshInstance3D in [crank,cassette,guide,tension]:
        centres.append(Vector2(gear.position.y,gear.position.z))
        radii.append(PITCH*TEETH[radii.size()]/TAU)
    for i in 4:
        var j := (i+1)%4
        var offset := centres[j]-centres[i]
        angles.append(offset.angle()-acos((radii[i]-radii[j])/offset.length()))
    var pins := PackedVector2Array()
    var step := PITCH*2/SAMPLES
    var length := 0.0
    for i in 4:
        var incoming := angles[i-1]
        var direction := signf(radii[i])
        var arc := fposmod((angles[i]-incoming)*direction,TAU)*absf(radii[i])
        while pins.size()*step < length+arc:
            var a := incoming+(pins.size()*step-length)/radii[i]
            pins.append(centres[i]+Vector2.from_angle(a)*radii[i])
        length+=arc
        var normal := Vector2.from_angle(angles[i])
        var start := centres[i]+normal*radii[i]
        var j := (i+1)%4
        var span := start.distance_to(centres[j]+normal*radii[j])
        while pins.size()*step < length+span:
            pins.append(start+Vector2(-normal.y,normal.x)*(pins.size()*step-length))
        length+=span
    assert(absf(length-LINKS*PITCH)<.00001)
    pins.resize(LINKS*SAMPLES >> 1)
    # Precompute two pitches, shared by every pair of links.
    for frame in SAMPLES:
        for side in 2:
            var buffer := PackedFloat32Array()
            buffer.resize(12*(LINKS >> 1))
            for i in (LINKS >> 1):
                var index := posmod(i*SAMPLES+side*(SAMPLES >> 1)-frame,pins.size())
                var a := pins[index]
                var b := pins[(index+(SAMPLES >> 1))%pins.size()]
                var axis := (b-a)/PITCH
                var mid := (a+b)*.5
                # Row-major transform. Scale along the chord to keep adjacent pins coincident.
                var k := i*12
                buffer[k]=1.
                buffer[k+3]=guide.position.x
                buffer[k+5]=axis.y
                buffer[k+6]=axis.x
                buffer[k+7]=mid.x
                buffer[k+9]=-axis.x
                buffer[k+10]=axis.y
                buffer[k+11]=mid.y
            motion.append(buffer)

func set_motion(metres: float, phase: float) -> void:
    var wheel_angle := fmod(-metres / 0.34, TAU)
    front_wheel.rotation.x = wheel_angle
    rear_wheel.rotation.x = wheel_angle
    crank.rotation.x = -phase
    var offset := Vector3(0, CRANK_LENGTH * cos(phase), -CRANK_LENGTH * sin(phase))
    right_pedal.position = Vector3(0.105, 0.31, 0) + offset
    left_pedal.position = Vector3(-0.105, 0.31, 0) - offset
    # Keep turns across a wrapped crank phase. The freehub is independent of wheel travel.
    travel=fposmod(travel+fposmod(phase-last_phase,TAU)*50./TAU,240.)
    last_phase=phase
    cassette.rotation.x=-travel*TAU/20.
    guide.rotation.x=travel*TAU/12.
    tension.rotation.x=-travel*TAU/16.
    var frame := roundi(travel*SAMPLES*.5)%SAMPLES
    if frame!=last_frame:
        for i in 2:
            chain[i].buffer=motion[frame*2+i]
        last_frame=frame

func set_first_person(enabled: bool) -> void:
    chassis.visible = not enabled
    front_wheel.visible = not enabled
    rear_wheel.visible = not enabled
    crank.visible = not enabled
    left_pedal.visible = not enabled
    right_pedal.visible = not enabled
    cassette.visible = not enabled
    guide.visible = not enabled
    tension.visible = not enabled
    $Assembly/InnerLinks.visible = not enabled
    $Assembly/OuterLinks.visible = not enabled
