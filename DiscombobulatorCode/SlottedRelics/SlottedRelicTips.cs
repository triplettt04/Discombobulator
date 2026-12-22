using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.Relics.Upgrades;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics;

/// <summary>
/// The one place that builds what hover tips say about slotting a relic. A relic has a single main tip: its normal
/// description, then a "Slotted" section (effect, live preview, Repeat, Cooldown). Keyword and card tips go after it.
/// Which node shows which tips is handled separately by <see cref="Nodes.NodeHoverTips"/>.
/// </summary>
public static class SlottedRelicTips
{
    private const string TipLocTable = "rest_site_ui";
    private const string SectionLocTable = "static_hover_tips";
    private const string SectionLocKey = "DISCOMBOBULATOR-SLOTTED_SECTION";
    // BaseLib's "from which mod" line, which stays at the very end of a tip.
    private const string ModSourceTag = "[color=#8a8a8a]";

    /// <summary> Tip for an empty relic slot, instead of the base game's "Orb Slot" one. </summary>
    public static IHoverTip EmptySlot => new HoverTip(
        new LocString(SectionLocTable, "DISCOMBOBULATOR-EMPTY_RELIC_SLOT.title"),
        new LocString(SectionLocTable, "DISCOMBOBULATOR-EMPTY_RELIC_SLOT.description"));

    /// <summary> The relic's main tip: normal description plus its "Slotted" section (or "can't be slotted"). </summary>
    public static IHoverTip Merged(RelicModel relic) => Merge(relic.HoverTip, relic);

    /// <summary> Adds <paramref name="relic"/>'s "Slotted" section (or "can't be slotted") to its own tip. </summary>
    public static IHoverTip Merge(IHoverTip relicTip, RelicModel relic) =>
        Merge(relicTip, Section(relic) ?? Header + "\n" + UnslottableText);

    /// <summary> Adds an already-built <see cref="Section(RelicModel)"/> to a relic's own tip. </summary>
    public static IHoverTip Merge(IHoverTip relicTip, string section) => AddText(relicTip, "\n\n" + section);

    /// <summary>
    /// The "Slotted" section's text, or null if the relic can't be slotted. <paramref name="previewDoubled"/> shows it
    /// as if it were already doubled.
    /// </summary>
    public static string? Section(RelicModel relic, bool previewDoubled = false)
    {
        if (SlottedFor(relic) is not { } slotted)
            return null;
        if (previewDoubled)
            slotted.IsDoubled = true;
        return Section(slotted, liveCooldown: false);
    }

    /// <summary>
    /// Main tip for a filled slot outside combat: the relic at its slotted upgrade level, with the one-time effects of
    /// upgrades bought while slotted (in green, as they're still to come). Falls back to only the slotted description
    /// if the relic's own tip can't be built.
    /// </summary>
    public static IHoverTip ForSlot(Player player, DiscombobulatorSlottedRelic slotted)
    {
        try
        {
            var relic = SlottedRelicCatalog.RelicFormForDisplay(player, slotted.RelicId);
            IHoverTip tip = relic.HoverTip;
            if (PendingEffectLine(player, relic) is { } line)
                tip = AddText(tip, "\n" + UpgradePreviewText.Highlight("", line));
            return Merge(tip, relic);
        }
        catch (Exception e)
        {
            Log.Warn($"Slotted relic tips: couldn't build the relic tip for {slotted.RelicId}: {e.Message}");
            return Standalone(slotted);
        }
    }

    /// <summary> Tips for a slotted relic in combat: only its slotted effect, with the current cooldown, then keywords. </summary>
    public static List<IHoverTip> ForOrb(DiscombobulatorSlottedRelic slotted)
    {
        var tip = new HoverTip(slotted, slotted.DynamicDescription);
        tip.Description = Body(slotted, liveCooldown: true);
        return [tip, .. slotted.ExtraTips];
    }

    /// <summary> Slotted tip for screens that already print the relic's normal description outside of a tip. </summary>
    public static IHoverTip Standalone(RelicModel relic) =>
        SlottedFor(relic) is { } slotted
            ? Standalone(slotted)
            : new HoverTip(new LocString(SectionLocTable, SectionLocKey + ".unslottable"));

    private static IHoverTip Standalone(DiscombobulatorSlottedRelic slotted)
    {
        var tip = new HoverTip(slotted, slotted.DynamicDescription);
        var title = new LocString(TipLocTable, "SLOT_RELIC_SCREEN.slotted_tip_title");
        title.Add("Name", slotted.Title.GetFormattedText());
        tip.Title = title.GetFormattedText();
        tip.Description = Body(slotted, liveCooldown: false);
        return tip;
    }

    /// <summary>
    /// The relic's slotted form for display, or null if it can't be slotted. An inventory relic (mutable) uses its own
    /// upgrade level and its owner's permanent changes to it; a canonical relic uses the base version.
    /// </summary>
    private static DiscombobulatorSlottedRelic? SlottedFor(RelicModel relic)
    {
        if (!SlottedRelicCatalog.IsSlottable(relic))
            return null;
        if (!relic.IsMutable)
            return SlottedRelicCatalog.ForRelic(relic);

        var slotted = SlottedRelicCatalog.Create(relic.Id, RelicUpgrades.GetLevel(relic));
        if (relic._owner is { } owner)
        {
            slotted.ForPlayer = owner;
            SlottedRelicModifications.Apply(owner, slotted);
        }
        return slotted;
    }

    /// <summary>
    /// "Once unslotted, ..." for the one-time effects of upgrades bought while <paramref name="relic"/> was slotted,
    /// or null if none are waiting. Unslotting runs them, so this never outlasts the next unslot.
    /// </summary>
    private static string? PendingEffectLine(Player player, RelicModel relic)
    {
        int count = SlottedRelicsSpire.PendingSlottedUpgradeEffects[player]?.Count(id => id == relic.Id) ?? 0;
        if (count == 0 || RelicUpgradeRegistry.For(relic.Id)?.UpgradeEffectText(relic) is not { } effect)
            return null;

        var line = new LocString(SectionLocTable, "DISCOMBOBULATOR-UPGRADE_EFFECT.linePending");
        line.Add("Effect", effect.GetFormattedText());
        line.Add("Count", count);
        return line.GetFormattedText();
    }

    private static string Header => new LocString(SectionLocTable, SectionLocKey + ".header").GetFormattedText();

    private static string Section(DiscombobulatorSlottedRelic slotted, bool liveCooldown) =>
        Header + "\n" + Body(slotted, liveCooldown);

    /// <summary> Effect, live preview, Repeat, Cooldown, then the relic's note if it has one (More Pebbles). </summary>
    private static string Body(DiscombobulatorSlottedRelic slotted, bool liveCooldown)
    {
        var body = slotted.DynamicDescription.GetFormattedText() + "\n" + CooldownText(slotted, liveCooldown);
        return slotted.Note is { } note ? body + "\n" + note.GetFormattedText() : body;
    }

    private static string CooldownText(DiscombobulatorSlottedRelic slotted, bool live)
    {
        var cooldown = live
            ? new LocString(SectionLocTable, SectionLocKey + ".cooldownLive")
            : new LocString(TipLocTable, "SLOT_RELIC_SCREEN.slotted_tip_cooldown");
        cooldown.Add("HasInfiniteCooldown", slotted.HasInfiniteCooldown);
        cooldown.Add("MaxCooldown", slotted.MaxCooldown);
        if (live)
        {
            cooldown.Add("OnCooldown", slotted.CurrentCooldown > 0);
            cooldown.Add("CurrentCooldown", slotted.CurrentCooldown);
            cooldown.Add("IsInfiniteCooldown", slotted.HasInfiniteCooldown && slotted.CurrentCooldown != 0);
        }
        return cooldown.GetFormattedText();
    }

    private static string UnslottableText =>
        new LocString(SectionLocTable, SectionLocKey + ".unslottable").GetFormattedText();

    /// <summary> Adds text at the end of a tip, but above BaseLib's "from which mod" line. </summary>
    private static IHoverTip AddText(IHoverTip tip, string text)
    {
        if (tip is not HoverTip hoverTip)
            return tip;

        int noteStart = hoverTip.Description.LastIndexOf("\n" + ModSourceTag, StringComparison.Ordinal);
        hoverTip.Description = noteStart < 0
            ? hoverTip.Description + text
            : hoverTip.Description.Insert(noteStart, text);
        return hoverTip;
    }
}
