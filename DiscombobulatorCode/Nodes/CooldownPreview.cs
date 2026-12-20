using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Patches;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Nodes.Orbs;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// While a slotted relic is hovered or focused during a Cooldown pick, its orb's cooldown numbers show what they
/// would become, in green. The changed number tells the player what the pick does without relying on colour.
/// <see cref="NOrb.UpdateVisuals"/> puts the real numbers back.
/// </summary>
public static class CooldownPreview
{
    private static readonly Dictionary<MegaLabel, (Color Before, NOrb Orb)> Tinted = new();

    public static void Show(NOrb orb, DiscombobulatorSlottedRelic relic, CooldownType type, int amount)
    {
        Hide(orb);

        int max = relic.MaxCooldown;
        int current = relic.CurrentCooldown;
        if (type == CooldownType.Max)
        {
            max = Math.Max(max - amount, 0);
            current = Math.Min(current, max);
        }
        else
        {
            current = Math.Max(current - amount, 0);
        }

        if (max != relic.MaxCooldown)
            SetLabel(orb, SlottedRelicVisualPatch.PassiveLabel(orb), max);
        if (current != relic.CurrentCooldown)
            SetLabel(orb, SlottedRelicVisualPatch.EvokeLabel(orb), current);
    }

    public static void Hide(NOrb orb)
    {
        bool any = false;
        foreach (var label in new[] { SlottedRelicVisualPatch.PassiveLabel(orb), SlottedRelicVisualPatch.EvokeLabel(orb) })
        {
            if (label == null || !Tinted.Remove(label, out var entry))
                continue;
            any = true;
            if (GodotObject.IsInstanceValid(label))
                label.Modulate = entry.Before;
        }

        if (any && GodotObject.IsInstanceValid(orb))
            orb.UpdateVisuals(isEvoking: false);
    }

    /// <summary> Restores every label still showing a preview (end of the pick, or combat end). </summary>
    public static void HideAll()
    {
        var orbs = Tinted.Values.Select(e => e.Orb).Distinct().ToList();
        foreach (var (label, entry) in Tinted)
        {
            if (GodotObject.IsInstanceValid(label))
                label.Modulate = entry.Before;
        }
        Tinted.Clear();

        foreach (var orb in orbs)
        {
            if (GodotObject.IsInstanceValid(orb))
                orb.UpdateVisuals(isEvoking: false);
        }
    }

    private static void SetLabel(NOrb orb, MegaLabel? label, int value)
    {
        if (label == null || !GodotObject.IsInstanceValid(label))
            return;

        Tinted.TryAdd(label, (label.Modulate, orb));
        label.Visible = true;
        label.SetTextAutoSize(value.ToString("0"));
        label.Modulate = StsColors.green;
    }
}
