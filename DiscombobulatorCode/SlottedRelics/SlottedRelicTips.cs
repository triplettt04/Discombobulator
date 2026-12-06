using Discombobulator.DiscombobulatorCode.Relics;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics;

/// <summary>
/// What hover tips say about slotting a relic, in one place so every screen describes it the same way.
/// Which node shows which tips is handled separately by <see cref="Nodes.NodeHoverTips"/>.
/// The in-combat cooldown tip stays on <see cref="DiscombobulatorSlottedRelic.CooldownHoverTip"/>.
/// </summary>
public static class SlottedRelicTips
{
    private const string TipLocTable = "rest_site_ui";
    private const string GreyNoteTag = "[color=#8a8a8a]";

    /// <summary> "Can't be slotted" tip. </summary>
    public static IHoverTip Unslottable =>
        new HoverTip(
            new LocString("static_hover_tips", "DISCOMBOBULATOR-NOT_SLOTTABLE.title"),
            new LocString("static_hover_tips", "DISCOMBOBULATOR-NOT_SLOTTABLE.description"),
            null);

    /// <summary>
    /// Out-of-combat tip describing what the relic does when slotted, or null if it can't be slotted. An inventory
    /// relic (mutable) shows its own upgrade level; a canonical relic shows the base version.
    /// </summary>
    public static IHoverTip? Slotted(RelicModel relic)
    {
        if (!SlottedRelicCatalog.IsSlottable(relic))
            return null;

        var slotted = relic.IsMutable
            ? SlottedRelicCatalog.Create(relic.Id, RelicUpgrades.GetLevel(relic))
            : SlottedRelicCatalog.ForRelic(relic);
        if (relic.IsMutable)
            slotted.ForPlayer = relic.Owner;
        return Slotted(slotted);
    }

    /// <summary> The same tip for an already-built slotted relic (e.g. one a player has slotted). </summary>
    public static IHoverTip Slotted(DiscombobulatorSlottedRelic slotted)
    {
        var hoverTip = new HoverTip(slotted, slotted.DynamicDescription);

        var slottedTitle = new LocString(TipLocTable, "SLOT_RELIC_SCREEN.slotted_tip_title");
        slottedTitle.Add("Name", slotted.Title.GetFormattedText());
        hoverTip.Title = slottedTitle.GetFormattedText();

        var cooldown = new LocString(TipLocTable, "SLOT_RELIC_SCREEN.slotted_tip_cooldown");
        cooldown.Add("HasInfiniteCooldown", slotted.HasInfiniteCooldown);
        cooldown.Add("MaxCooldown", slotted.MaxCooldown);
        hoverTip.Description = InsertBeforeGreyNote(hoverTip.Description, cooldown.GetFormattedText());
        return hoverTip;
    }

    /// <summary> Slotted tip as a list: one tip, or empty if the relic can't be slotted. </summary>
    public static List<IHoverTip> SlottedList(RelicModel relic) => Slotted(relic) is { } tip ? [tip] : [];

    /// <summary> What a relic says about slotting: the slotted tip, or the "can't be slotted" tip. </summary>
    public static IHoverTip ForRelic(RelicModel relic) => Slotted(relic) ?? Unslottable;

    /// <summary>
    /// Tips for a filled slot outside combat: the slotted tip (with its max cooldown), then the relic's own tip at
    /// its slotted upgrade level.
    /// </summary>
    public static List<IHoverTip> ForSlot(Player player, DiscombobulatorSlottedRelic slotted)
    {
        List<IHoverTip> tips = [Slotted(slotted)];
        try
        {
            tips.Add(SlottedRelicCatalog.RelicFormForDisplay(player, slotted.RelicId).HoverTip);
        }
        catch (Exception e)
        {
            Log.Warn($"Slotted relic tips: couldn't build the relic tip for {slotted.RelicId}: {e.Message}");
        }
        return tips;
    }

    private static string InsertBeforeGreyNote(string description, string line)
    {
        int noteStart = description.LastIndexOf("\n" + GreyNoteTag, StringComparison.Ordinal);
        return noteStart < 0
            ? description + "\n" + line
            : description.Insert(noteStart, "\n" + line);
    }
}
