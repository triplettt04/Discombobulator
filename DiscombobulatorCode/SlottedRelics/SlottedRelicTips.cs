using System.Text.RegularExpressions;
using Discombobulator.DiscombobulatorCode.Relics;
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
public static partial class SlottedRelicTips
{
    private const string TipLocTable = "rest_site_ui";
    private const string SectionLocTable = "static_hover_tips";
    private const string SectionLocKey = "DISCOMBOBULATOR-SLOTTED_SECTION";
    private const string GreyTag = "[color=#8a8a8a]";
    private const string GreyCloseTag = "[/color]";

    // The game's colour tags paint over a colour set around them, so grey text can't contain any.
    [GeneratedRegex(@"\[/?(?:aqua|blue|gold|green|orange|pink|purple|red|yellow|color(?:=[^\]]*)?)\]")]
    private static partial Regex ColorTagRegex();

    /// <summary>
    /// The relic's main tip: normal description plus its "Slotted" section (or a "can't be slotted" line).
    /// <paramref name="dimNormal"/> greys out the normal description, for a relic whose normal effect is disabled.
    /// </summary>
    public static IHoverTip Merged(RelicModel relic, bool dimNormal = false)
    {
        var tip = relic.HoverTip;
        if (dimNormal)
            tip.Description = Grey(tip.Description);
        return Merge(tip, relic);
    }

    /// <summary> Adds <paramref name="relic"/>'s "Slotted" section (or "can't be slotted" line) to its own tip. </summary>
    public static IHoverTip Merge(IHoverTip relicTip, RelicModel relic) =>
        Section(relic) is { } section
            ? Merge(relicTip, section)
            : AddText(relicTip, "\n" + Grey(UnslottableText));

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
    /// Main tip for a filled slot outside combat: the relic at its slotted upgrade level. Falls back to only the
    /// slotted description if the relic's own tip can't be built.
    /// </summary>
    public static IHoverTip ForSlot(Player player, DiscombobulatorSlottedRelic slotted, bool dimNormal)
    {
        try
        {
            return Merged(SlottedRelicCatalog.RelicFormForDisplay(player, slotted.RelicId), dimNormal);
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
        tip.Description = Section(slotted, liveCooldown: true);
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

    private static string Section(DiscombobulatorSlottedRelic slotted, bool liveCooldown) =>
        new LocString(SectionLocTable, SectionLocKey + ".header").GetFormattedText() + "\n" + Body(slotted, liveCooldown);

    /// <summary> Effect, live preview, Repeat, Cooldown, then the description's grey note if it has one. </summary>
    private static string Body(DiscombobulatorSlottedRelic slotted, bool liveCooldown)
    {
        var (description, note) = SplitGreyNote(slotted.DynamicDescription.GetFormattedText());
        return description + "\n" + CooldownText(slotted, liveCooldown) + note;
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

    private static string Grey(string text) => GreyTag + ColorTagRegex().Replace(text, "") + GreyCloseTag;

    /// <summary> Adds text at the end of a tip, but above a closing grey line (BaseLib's "from which mod" line). </summary>
    private static IHoverTip AddText(IHoverTip tip, string text)
    {
        if (tip is not HoverTip hoverTip)
            return tip;

        int noteStart = hoverTip.Description.LastIndexOf("\n" + GreyTag, StringComparison.Ordinal);
        hoverTip.Description = noteStart < 0
            ? hoverTip.Description + text
            : hoverTip.Description.Insert(noteStart, text);
        return hoverTip;
    }

    /// <summary> Takes the grey note (with its line break) out of a description. Repeat and preview lines can follow it. </summary>
    private static (string Description, string Note) SplitGreyNote(string description)
    {
        int start = description.IndexOf("\n" + GreyTag, StringComparison.Ordinal);
        int close = start < 0 ? -1 : description.IndexOf(GreyCloseTag, start, StringComparison.Ordinal);
        if (close < 0)
            return (description, "");

        int end = close + GreyCloseTag.Length;
        return (description.Remove(start, end - start), description[start..end]);
    }
}
