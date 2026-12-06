extends Node

func _ready() -> void:
    var args := OS.get_cmdline_user_args()
    var scene := "res://Bench.tscn" if args.has("--benchmark") or args.has("--bench") else "res://RideScreen.tscn"
    get_tree().change_scene_to_file.call_deferred(scene)
