using Godot;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.Vfx;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// Root of card_trail_discombobulator.tscn (built by art_src/character/build_vfx.py): the base game's card trail,
/// recoloured to brass with gear particles.
/// <para>
/// The scene can't point at the base game's scripts or textures: they aren't in this project, so the Godot export
/// drops them. It uses this subclass (and <see cref="DiscombobulatorCardTrailLine"/>) instead, and the base game's
/// textures are loaded here at runtime, before <see cref="NCardTrailVfx"/> starts its intro tween.
/// </para>
/// </summary>
public partial class DiscombobulatorCardTrail : NCardTrailVfx
{
    private static readonly (string Node, string Texture)[] BaseTextures =
    [
        ("Trails/OuterTrail", "res://images/packed/vfx/trail.png"),
        ("Trails/InnerTrail", "res://images/packed/vfx/trail2.png"),
        ("Sprites/LittleSparks", "res://images/vfx/vfx_ghostly_power_up/sparkle.png"),
        ("Sprites/Sprite2D2", "res://images/packed/vfx/small_card_silhouette.png"),
        ("Sprites/Sprite2D3", "res://images/packed/vfx/small_card_silhouette.png"),
    ];

    public override void _Ready()
    {
        foreach (var (nodePath, texturePath) in BaseTextures)
        {
            var node = GetNodeOrNull(nodePath);
            var texture = ResourceLoader.Load<Texture2D>(texturePath);
            if (node == null || texture == null)
            {
                Log.Warn($"Discombobulator card trail: couldn't set {nodePath} to {texturePath}.");
                continue;
            }
            node.Set(Line2D.PropertyName.Texture, texture);   // Line2D, CPUParticles2D and Sprite2D all name it "texture"
        }
        base._Ready();
    }
}
