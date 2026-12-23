extends SceneTree

func _initialize():
    var check=load("res://physics/JoltCheck.cs").new()
    quit(0 if check.Verify() else 1)
