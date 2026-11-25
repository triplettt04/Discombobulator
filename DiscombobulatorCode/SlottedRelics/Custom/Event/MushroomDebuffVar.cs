using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Custom.Event;

/// <summary> Text var for the debuffs a Mycologist slotted relic uses, worked out when the description is shown. </summary>
public sealed class MushroomDebuffVar(Func<DiscombobulatorSlottedRelic, string> describe) : StringVar(Key)
{
    public const string Key = "Debuff";

    public override string ToString() =>
        _owner is DiscombobulatorSlottedRelic relic ? describe(relic) : Fallback;

    private static string Fallback => new LocString("relics", "DISCOMBOBULATOR-MYCOLOGIST.aDebuff").GetFormattedText();

    /// <summary> "[blue]4[/blue] Poison or [blue]3[/blue] Mangle" (or without amounts), or "a debuff" if there are none. </summary>
    public static string Describe(DiscombobulatorSlottedRelic relic, List<MushroomPower.MushroomPowers> powers,
        Func<MushroomPower.MushroomPowers, decimal>? amount)
    {
        if (powers.Count == 0)
            return Fallback;

        return string.Join(" or ", powers.Select(p => amount != null
            ? $"[blue]{amount(p):0.##}[/blue] [gold]{MushroomPool.Title(p)}[/gold]"
            : $"[gold]{MushroomPool.Title(p)}[/gold]"));
    }
}
