using System.Text.RegularExpressions;
using Godot;
using MegaCrit.Sts2.Core.Nodes.RestSite;
using MegaCrit.Sts2.Core.Random;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// Lives on the Visuals node of the Discombobulator's rest-site scene. It stages the rig for the seat it lands in and
/// drives the rim-light shader (shaders/rest_site_firelight.gdshader). That shader has two materials: one on Visuals
/// (the gnome) and one on Visuals/Gun (the contraption).
/// <list type="bullet">
/// <item>Rim colour follows the act index, the same key the base characters use to pick their rest-site loop
/// (overgrowth / hive / glory). So any location in an act slot (the Underdocks is Act 1) matches the base cast.</item>
/// <item>Light direction is kept pointing at the fire in screen space. The room flips the right-hand seats after
/// adding the character (ControlRoot.scale.x = -1), so it is updated every frame rather than once in _Ready.</item>
/// <item>When the room puts the fire out (it hides the background's RestSiteLighting and plays the base characters'
/// light_off track), the rim fades out.</item>
/// <item>Back row (Character_3 / Character_4): the contraption is lifted by <see cref="BackRowLift"/> and masked by the
/// nearest background log, so the room's log reads in front of it. Its ground shadow is hidden.</item>
/// </list>
/// The ShaderMaterials are local to the scene, so each seated copy has its own.
/// </summary>
public partial class RestSiteRig : Node2D
{
    private static readonly Color[] ActRimColors = [new("dae446"), new("f8d139"), new("27cddd")];

    /// <summary>Direction toward the fire in this node's own space: forward (he faces it) and a little up.</summary>
    private static readonly Vector2 FireDirLocal = new(1f, -0.35f);

    private static readonly Regex LogName = new(@"^RestSite[LR]Log\d*$");

    private static readonly StringName RestAnim = new("rest");
    private static readonly StringName FireDir = new("fire_dir");
    private static readonly StringName RimColor = new("rim_color");
    private static readonly StringName Glow = new("glow");
    private static readonly StringName MaskOn = new("mask_on");
    private static readonly StringName MaskTex = new("mask_tex");
    private static readonly StringName MaskIx = new("mask_ix");
    private static readonly StringName MaskIy = new("mask_iy");
    private static readonly StringName MaskIo = new("mask_io");
    private static readonly StringName MaskSize = new("mask_size");

    /// <summary>How far the contraption is raised in the back row, in this node's (Visuals) units. Set by the builder.</summary>
    [Export] public float BackRowLift { get; set; }

    private ShaderMaterial? _bodyMaterial;
    private ShaderMaterial? _gunMaterial;
    private Node2D? _gun;
    private CanvasItem? _lighting;
    private TextureRect? _log;
    private float _glow = 1f;

    public override void _Ready()
    {
        _bodyMaterial = Material as ShaderMaterial;
        _gun = GetNodeOrNull<Node2D>("Gun");
        _gunMaterial = _gun?.Material as ShaderMaterial;
        var act = FindAncestor<NRestSiteCharacter>()?.Player?.RunState?.CurrentActIndex ?? 0;
        SetParam(RimColor, ActRimColors[Mathf.Clamp(act, 0, ActRimColors.Length - 1)]);
        UpdateDirection();
        StartAtRandomTime();
        // the room adds the background before the characters, but seat and flip are settled after AddChild
        CallDeferred(MethodName.StageForSeat);
    }

    public override void _Process(double delta)
    {
        UpdateDirection();
        var target = _lighting == null || _lighting.IsVisibleInTree() ? 1f : 0f;
        if (!Mathf.IsEqualApprox(_glow, target))
        {
            _glow = Mathf.MoveToward(_glow, target, (float)delta * 2f);
            SetParam(Glow, _glow);
        }
        if (_log != null && _gunMaterial != null && IsInstanceValid(_log))
        {
            var inv = _log.GetGlobalTransform().AffineInverse();
            _gunMaterial.SetShaderParameter(MaskIx, inv.X);
            _gunMaterial.SetShaderParameter(MaskIy, inv.Y);
            _gunMaterial.SetShaderParameter(MaskIo, inv.Origin);
            _gunMaterial.SetShaderParameter(MaskSize, _log.Size);
        }
    }

    /// <summary>Same as NRestSiteCharacter does for the Spine loops. Rng.Chaotic is the game's cosmetic RNG, so this
    /// doesn't touch the run's seeded rolls.</summary>
    private void StartAtRandomTime()
    {
        if (GetNodeOrNull<AnimationPlayer>("AnimationPlayer") is not { } player || !player.HasAnimation(RestAnim))
            return;
        player.Play(RestAnim);
        player.Seek(player.CurrentAnimationLength * Rng.Chaotic.NextFloat(), true);
    }

    private void StageForSeat()
    {
        var background = FindBackground();
        _lighting = background?.FindChild("RestSiteLighting", true, false) as CanvasItem;
        if (SeatNumber() < 3 || _gun == null)
            return;
        _gun.Position += new Vector2(0f, -BackRowLift);
        if (_gun.GetNodeOrNull<CanvasItem>("shadow") is { } shadow)
            shadow.Visible = false;
        _log = background == null ? null : NearestLog(background, _gun.GlobalPosition);
        if (_log != null && _gunMaterial != null)
        {
            _gunMaterial.SetShaderParameter(MaskTex, _log.Texture);
            _gunMaterial.SetShaderParameter(MaskOn, 1f);
        }
    }

    /// <summary>1..4 from the Character_N container the room seated us in; 0 if not in a rest-site room.</summary>
    private int SeatNumber()
    {
        for (var n = GetParent(); n != null; n = n.GetParent())
        {
            var name = n.Name.ToString();
            if (name.StartsWith("Character_") && int.TryParse(name["Character_".Length..], out var seat))
                return seat;
        }
        return 0;
    }

    /// <summary>The act's background scene: NRestSiteRoom puts it at child 0 of BgContainer, behind the seats.</summary>
    private Control? FindBackground()
    {
        for (var n = GetParent(); n != null; n = n.GetParent())
        {
            if (n.Name == "BgContainer")
                return n.GetChildCount() > 0 ? n.GetChild(0) as Control : null;
        }
        return null;
    }

    /// <summary>The background's own log nearest the contraption (direct children only: the copies under
    /// RestSiteLighting disappear when the fire goes out, the base logs don't).</summary>
    private static TextureRect? NearestLog(Control background, Vector2 near)
    {
        TextureRect? best = null;
        var bestDist = float.MaxValue;
        foreach (var child in background.GetChildren())
        {
            if (child is not TextureRect log || !log.Visible || log.Texture == null || !LogName.IsMatch(log.Name))
                continue;
            var centre = log.GetGlobalTransform() * (log.Size / 2f);
            var d = centre.DistanceSquaredTo(near);
            if (d < bestDist)
            {
                bestDist = d;
                best = log;
            }
        }
        return best;
    }

    private void UpdateDirection()
    {
        var dir = GlobalTransform.BasisXform(FireDirLocal).Normalized();
        SetParam(FireDir, dir);
    }

    private void SetParam(StringName param, Variant value)
    {
        _bodyMaterial?.SetShaderParameter(param, value);
        _gunMaterial?.SetShaderParameter(param, value);
    }

    private T? FindAncestor<T>() where T : class
    {
        for (var n = GetParent(); n != null; n = n.GetParent())
        {
            if (n is T t)
                return t;
        }
        return null;
    }
}
