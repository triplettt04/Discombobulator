using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Godot;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Orbs;
using MegaCrit.Sts2.Core.Nodes.Relics;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// The green "+" in the top-left corner of upgraded relics and slotted relics. Shown whenever the relic's title has a "+".
/// </summary>
public partial class UpgradeBadge : Label
{
    private const string NodeName = "DiscombobulatorUpgradeBadge";
    private const string FontPath = "res://themes/kreon_bold_glyph_space_one.tres";
    private static readonly Color BadgeOutlineColor = new(0.15f, 0.1409f, 0.111f);

    /// <summary> Centre of the "+" in the relic scene (68x68, origin top-left). </summary>
    private static readonly Vector2 RelicCenter = new(13, 13);
    private const int RelicFontSize = 34;

    /// <summary> Centre of the "+" in the orb scene (origin at the orb's centre, radius ~30). </summary>
    private static readonly Vector2 OrbCenter = new(-25, -21);
    private const int OrbFontSize = 36;

    /// <summary> The relic to follow, for badges on relic icons. Orbs are refreshed by their own visual updates. </summary>
    private RelicModel? _relic;

    public static void Refresh(NRelic node)
    {
        // Canonical relics (relic collection) are never upgraded.
        var relic = node._model is { IsMutable: true } model ? model : null;
        var badge = node.GetNodeOrNull<UpgradeBadge>(NodeName);
        if (badge == null)
        {
            if (relic == null)
                return;
            badge = Create(RelicCenter, RelicFontSize);
            node.AddChild(badge);
        }

        badge._relic = relic;
        badge.Visible = relic != null && RelicUpgrades.ShowsUpgraded(relic);
    }

    public static void Refresh(NOrb orb)
    {
        bool upgraded = orb.Model is DiscombobulatorSlottedRelic { IsUpgraded: true };
        var badge = orb.GetNodeOrNull<UpgradeBadge>(NodeName);
        if (badge == null)
        {
            if (!upgraded)
                return;
            badge = Create(OrbCenter, OrbFontSize);
            orb.AddChild(badge);
        }

        badge.Visible = upgraded;
    }

    private static UpgradeBadge Create(Vector2 center, int fontSize)
    {
        var size = Vector2.One * fontSize * 1.5f;
        var badge = new UpgradeBadge
        {
            Name = NodeName,
            Text = "+",
            MouseFilter = MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center
        };
        badge.AddThemeFontOverride("font", ResourceLoader.Load<Font>(FontPath));
        badge.AddThemeFontSizeOverride("font_size", fontSize);
        badge.AddThemeColorOverride("font_color", StsColors.green);
        badge.AddThemeColorOverride("font_outline_color", BadgeOutlineColor);
        badge.AddThemeConstantOverride("outline_size", 14);
        badge.Size = size;
        badge.Position = center - size / 2;
        return badge;
    }

    public override void _EnterTree() => RelicUpgrades.LevelChanged += OnLevelChanged;

    public override void _ExitTree() => RelicUpgrades.LevelChanged -= OnLevelChanged;

    private void OnLevelChanged(RelicModel relic)
    {
        if (relic == _relic)
            Visible = RelicUpgrades.ShowsUpgraded(relic);
    }
}