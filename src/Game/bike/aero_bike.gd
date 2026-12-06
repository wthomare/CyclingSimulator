extends Node3D
## Baked aero road bike. Animation is visual only, in metres and crank radians.

@onready var chassis: MeshInstance3D = $Assembly/Chassis
@onready var front_wheel: MeshInstance3D = $Assembly/FrontWheel
@onready var rear_wheel: MeshInstance3D = $Assembly/RearWheel
@onready var crank: MeshInstance3D = $Assembly/Crank
@onready var right_pedal: MeshInstance3D = $Assembly/PedalRight
@onready var left_pedal: MeshInstance3D = $Assembly/PedalLeft

func set_motion(metres: float, phase: float) -> void:
    var wheel_angle := fmod(-metres / 0.34, TAU)
    front_wheel.rotation.x = wheel_angle
    rear_wheel.rotation.x = wheel_angle
    crank.rotation.x = -phase
    var offset := Vector3(0, 0.17 * cos(phase), -0.17 * sin(phase))
    right_pedal.position = Vector3(0.105, 0.31, 0) + offset
    left_pedal.position = Vector3(-0.105, 0.31, 0) - offset

func set_first_person(enabled: bool) -> void:
    chassis.visible = not enabled
    front_wheel.visible = not enabled
    rear_wheel.visible = not enabled
    crank.visible = not enabled
    left_pedal.visible = not enabled
    right_pedal.visible = not enabled
