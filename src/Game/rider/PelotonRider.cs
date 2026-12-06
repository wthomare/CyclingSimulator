using System;
using System.Linq;
using Godot;

/// <summary>Visual road cyclist fitted to the metre-scale contact points of the bicycle.</summary>
public partial class PelotonRider : Node3D
{
    private AnimationPlayer? _pedalling;
    private MeshInstance3D[] _body = Array.Empty<MeshInstance3D>();
    private bool _firstPerson;
    private double _phase;

    public override void _Ready()
    {
        var model = GD.Load<PackedScene>("res://rider/peloton.glb").Instantiate<Node3D>();
        AddChild(model);
        _body = new[] { "RoadUpper", "RoadLower", "Portrait", "Eyes", "Eyewear" }
            .Select(name => model.FindChild(name, true, false) as MeshInstance3D
                ?? throw new InvalidOperationException($"Maillage cycliste absent : {name}."))
            .ToArray();
        SetFirstPerson(_firstPerson);
        _pedalling = model.FindChild("AnimationPlayer", true, false) as AnimationPlayer
            ?? throw new InvalidOperationException("AnimationPlayer absent du modèle cycliste.");
        _pedalling.CallbackModeProcess = AnimationMixer.AnimationCallbackModeProcess.Manual;
        _pedalling.Play("Pedalling");
        Pedal(_phase);
    }

    /// <summary>Drives the authored cycle. Phase zero places the right pedal at the top.</summary>
    public void Pedal(double radians)
    {
        _phase = radians;
        double turns = radians / Math.Tau;
        _pedalling?.Seek(turns - Math.Floor(turns), update: true);
    }

    public void SetFirstPerson(bool enabled)
    {
        _firstPerson = enabled;
        foreach (var mesh in _body)
            mesh.Visible = !enabled;
    }
}
