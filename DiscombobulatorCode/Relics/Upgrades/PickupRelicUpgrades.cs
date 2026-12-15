using Discombobulator.DiscombobulatorCode.SlottedRelics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Map;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary> Upon-pickup relics: every upgrade (any number of them) performs the pickup effect again. </summary>
public abstract class RepeatPickupUpgrade<TRelic> : CustomRelicUpgrade<TRelic> where TRelic : RelicModel
{
    public override int MaxLevel => int.MaxValue;

    protected override async Task OnUpgraded(TRelic relic, int newLevel)
    {
        relic.Flash();
        await Repeat(relic);
    }

    /// <summary> The pickup effect; the relic's own by default. </summary>
    protected virtual Task Repeat(TRelic relic) => relic.AfterObtained();
}

public class DowsingRodUpgrade : RepeatPickupUpgrade<DowsingRod>;
public class ElectricShrympUpgrade : RepeatPickupUpgrade<ElectricShrymp>;
public class GlassEyeUpgrade : RepeatPickupUpgrade<GlassEye>;
public class JewelryBoxUpgrade : RepeatPickupUpgrade<JewelryBox>;
public class LeadPaperweightUpgrade : RepeatPickupUpgrade<LeadPaperweight>;
public class LostCofferUpgrade : RepeatPickupUpgrade<LostCoffer>;
public class MassiveScrollUpgrade : RepeatPickupUpgrade<MassiveScroll>;
public class NeowsSacrificeUpgrade : RepeatPickupUpgrade<NeowsSacrifice>;
public class NeowsTormentUpgrade : RepeatPickupUpgrade<NeowsTorment>;
public class NutritiousSoupUpgrade : RepeatPickupUpgrade<NutritiousSoup>;
public class PaelsHornUpgrade : RepeatPickupUpgrade<PaelsHorn>;
public class PandorasBoxUpgrade : RepeatPickupUpgrade<PandorasBox>;
public class ScrollBoxesUpgrade : RepeatPickupUpgrade<ScrollBoxes>;
public class SmallCapsuleUpgrade : RepeatPickupUpgrade<SmallCapsule>;
public class StorybookUpgrade : RepeatPickupUpgrade<Storybook>;
public class TanxsWhistleUpgrade : RepeatPickupUpgrade<TanxsWhistle>;
public class DollysMirrorUpgrade : RepeatPickupUpgrade<DollysMirror>;

/// <summary>
/// Upgrades your last Basic Strike and Defend again. The base effect picks the last ones even if they're already
/// Upgraded, which would do nothing the second time, so this picks the last ones that can still be Upgraded.
/// </summary>
public class NeowsTalismanUpgrade : RepeatPickupUpgrade<NeowsTalisman>
{
    protected override Task Repeat(NeowsTalisman relic)
    {
        var basics = PileType.Deck.GetPile(relic.Owner).Cards.Where(c => c.Rarity == CardRarity.Basic && c.IsUpgradable).ToList();
        foreach (var tag in new[] { CardTag.Strike, CardTag.Defend })
        {
            if (basics.LastOrDefault(c => c.Tags.Contains(tag)) is { } card)
                CardCmd.Upgrade(card);
        }
        return Task.CompletedTask;
    }
}

/// <summary> Loses all Gold again, and the next card reward is Enchanted with Glam again. </summary>
public class SilkenTressUpgrade : RepeatPickupUpgrade<SilkenTress>
{
    private static readonly Action<SilkenTress, bool> SetIsUsed =
        AccessTools.MethodDelegate<Action<SilkenTress, bool>>(AccessTools.PropertySetter(typeof(SilkenTress), "IsUsed"));

    protected override async Task Repeat(SilkenTress relic)
    {
        SetIsUsed(relic, false);
        relic.Status = RelicStatus.Normal;
        await relic.AfterObtained();
    }
}

/// <summary>
/// The pickup effect replaces the current Act's Map; repeating it mid-Act would rebuild the Map under you, so the
/// upgrade gives the NEXT Act the special path as well (nothing past the final Act). The relic keeps its own act;
/// the extra one is saved in <see cref="SlottedRelicsSpire.RelicUses"/> as act index + 1.
/// </summary>
public class GoldenCompassUpgrade : RepeatPickupUpgrade<GoldenCompass>
{
    private static int ExtraAct(GoldenCompass relic) => SlottedRelicsSpire.RelicUses[relic] - 1;

    protected override Task Repeat(GoldenCompass relic)
    {
        SlottedRelicsSpire.RelicUses[relic] = relic.Owner.RunState.CurrentActIndex + 2;
        return Task.CompletedTask;
    }

    [HarmonyPatch(typeof(GoldenCompass), nameof(GoldenCompass.ModifyGeneratedMap))]
    internal static class MapPatch
    {
        private static void Postfix(GoldenCompass __instance, IRunState runState, int actIndex, ref ActMap __result)
        {
            if (actIndex >= 0 && actIndex == ExtraAct(__instance) && actIndex != __instance.GoldenPathAct)
                __result = new GoldenPathActMap(runState);
        }
    }

    [HarmonyPatch(typeof(GoldenCompass), nameof(GoldenCompass.ModifyUnknownMapPointRoomTypes))]
    internal static class UnknownRoomsPatch
    {
        private static void Postfix(GoldenCompass __instance, ref IReadOnlySet<RoomType> __result)
        {
            if (__instance.Owner.RunState.CurrentActIndex == ExtraAct(__instance))
                __result = new HashSet<RoomType> { RoomType.Event };
        }
    }
}
