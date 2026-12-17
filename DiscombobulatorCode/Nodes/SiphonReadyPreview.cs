using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Discombobulator.DiscombobulatorCode.Vars;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Orbs;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// While a card that Siphons and/or changes Cooldown is held, gives every slotted relic it can affect a steady
/// glow, the same way the base game previews which orbs a card will evoke.
/// </summary>
public static class SiphonReadyPreview
{
    private sealed record Entry(NOrb Orb, OutlineGlow Glow, bool OutlineWasVisible);

    private static readonly List<Entry> Active = [];

    public static bool AffectsSlottedRelics(CardModel? card) =>
        card != null && (card.DynamicVars.ContainsKey(SiphonVar.Key) || card.DynamicVars.ContainsKey(CooldownVar.Key));

    private static bool CanAffect(CardModel card, DiscombobulatorSlottedRelic relic)
    {
        if (card.DynamicVars.ContainsKey(SiphonVar.Key) && SiphonCmd.IsReady(relic))
            return true;

        if (!card.DynamicVars.TryGetValue(CooldownVar.Key, out var var) || var is not CooldownVar cooldown)
            return false;

        return cooldown.Increases
            ? SiphonCmd.CanIncreaseCooldown(relic)
            : SiphonCmd.CanReduceCooldown(relic, cooldown.Type);
    }

    public static void Show(CardModel card)
    {
        Hide();
        if (!AffectsSlottedRelics(card) || card.Owner.PlayerCombatState is not { } combatState)
            return;

        foreach (var relic in combatState.OrbQueue.Orbs.OfType<DiscombobulatorSlottedRelic>())
        {
            if (!CanAffect(card, relic))
                continue;

            NOrb? nOrb = SlottedRelicNodes.FindOrb(relic);
            if (nOrb?._outline is not { } outline || !GodotObject.IsInstanceValid(outline) || !nOrb.IsInsideTree())
                continue;

            bool wasVisible = outline.Visible;
            outline.Visible = true;
            var glow = new OutlineGlow(nOrb, outline, tintSource: true);
            glow.Start(OutlineGlow.IdleColor, pulse: false);
            Active.Add(new Entry(nOrb, glow, wasVisible));
        }
    }

    public static void Hide()
    {
        foreach (var entry in Active)
        {
            entry.Glow.Stop();
            if (GodotObject.IsInstanceValid(entry.Orb) && entry.Orb._outline is { } outline && GodotObject.IsInstanceValid(outline))
                outline.Visible = entry.OutlineWasVisible;
        }
        Active.Clear();
    }

    /// <summary> NOrb.UpdateVisuals hides the outline; keep it on while the preview is showing. </summary>
    public static void OnOrbVisualsUpdated(NOrb orb)
    {
        foreach (var entry in Active)
        {
            if (entry.Orb == orb && orb._outline is { } outline && GodotObject.IsInstanceValid(outline))
                outline.Visible = true;
        }
    }
}
