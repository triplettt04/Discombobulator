using Godot;

namespace Discombobulator.DiscombobulatorCode.Nodes;

public partial class MirrorRotationLayer : Control
{
    /// <summary> Layer to copy. Leave empty to use %RotationLayers. </summary>
    [Export] public NodePath? Source { get; set; }

    private Control? _source;

    public override void _Ready()
    {
        _source = Source is { IsEmpty: false }
            ? GetNodeOrNull<Control>(Source)
            : GetNodeOrNull<Control>("%RotationLayers");

        if (_source == null)
            GD.PushWarning($"{nameof(MirrorRotationLayer)} on {Name}: source layer not found.");
    }

    public override void _Process(double delta)
    {
        if (_source == null) return;

        PivotOffset = _source.PivotOffset;
        Rotation = _source.Rotation;

        var count = Math.Min(GetChildCount(), _source.GetChildCount());
        for (var i = 0; i < count; i++)
        {
            if (GetChild(i) is Control mine && _source.GetChild(i) is Control theirs)
            {
                mine.PivotOffset = theirs.PivotOffset;
                mine.Rotation = theirs.Rotation;
            }
        }
    }
}
