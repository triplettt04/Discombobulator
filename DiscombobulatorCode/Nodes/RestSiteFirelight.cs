using Godot;
using MegaCrit.Sts2.Core.Nodes.RestSite;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// Lives on the Visuals node of the Discombobulator's rest-site scene and drives its rim-light shader
/// (shaders/rest_site_firelight.gdshader):
/// <list type="bullet">
/// <item>The rim colour follows the act, matching the base characters' rest-site loops (overgrowth / hive / glory).</item>
/// <item>The light direction is kept pointing at the fire in screen space. The room flips the right-hand seats after
/// adding the character (ControlRoot.scale.x = -1), so it is updated every frame rather than once in _Ready.</item>
/// </list>
/// The ShaderMaterial is local to the scene, so each seated copy has its own.
/// </summary>
public partial class RestSiteFirelight : Node2D
{
    private static readonly Color[] ActRimColors = [new("dae446"), new("f8d139"), new("27cddd")];

    /// <summary>Direction toward the fire in this node's own space: forward (he faces it) and a little up.</summary>
    private static readonly Vector2 FireDirLocal = new(1f, -0.35f);

    private static readonly StringName FireDir = new("fire_dir");
    private static readonly StringName RimColor = new("rim_color");

    private ShaderMaterial? _material;

    public override void _Ready()
    {
        _material = Material as ShaderMaterial;
        if (_material == null)
            return;
        var character = FindRestSiteCharacter();
        var act = character?.Player?.RunState?.CurrentActIndex ?? 0;
        _material.SetShaderParameter(RimColor, ActRimColors[Mathf.Clamp(act, 0, ActRimColors.Length - 1)]);
        UpdateDirection();
    }

    public override void _Process(double delta) => UpdateDirection();

    private void UpdateDirection()
    {
        _material?.SetShaderParameter(FireDir, GlobalTransform.BasisXform(FireDirLocal).Normalized());
    }

    private NRestSiteCharacter? FindRestSiteCharacter()
    {
        for (var n = GetParent(); n != null; n = n.GetParent())
        {
            if (n is NRestSiteCharacter c)
                return c;
        }
        return null;
    }
}
