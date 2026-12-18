using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary>
/// "Gain [E] at the start of each turn" relics: the upgrade adds "Every 2nd turn, gain [E]" instead of a whole extra
/// Energy every turn (and leaves the relic's other numbers alone). The bonus only
/// comes on a turn the relic is already giving Energy, so Pael's Flesh before turn 3 and an extinguished Pumpkin
/// Candle give nothing. The line is added under the relic's own description (<see cref="UpgradedLine"/>).
/// </summary>
public abstract class EveryOtherTurnEnergyUpgrade<TRelic> : CustomRelicUpgrade<TRelic> where TRelic : RelicModel
{
    public override IEnumerable<DynamicVar> ExtraVars => [new EnergyVar(EveryOtherTurnEnergy.BonusKey, 0)];

    protected override void Apply(TRelic relic, int newLevel) =>
        relic.DynamicVars[EveryOtherTurnEnergy.BonusKey].UpgradeValueBy(1);

    public override LocString? UpgradedLine(RelicModel relic) =>
        new("static_hover_tips", "DISCOMBOBULATOR-UPGRADE_EFFECT.everyOtherTurnEnergy");
}

public class BloodSoakedRoseUpgrade : EveryOtherTurnEnergyUpgrade<BloodSoakedRose>;
public class EctoplasmUpgrade : EveryOtherTurnEnergyUpgrade<Ectoplasm>;
public class PaelsFleshUpgrade : EveryOtherTurnEnergyUpgrade<PaelsFlesh>;
public class PhilosophersStoneUpgrade : EveryOtherTurnEnergyUpgrade<PhilosophersStone>;
public class PrismaticGemUpgrade : EveryOtherTurnEnergyUpgrade<PrismaticGem>;
public class PumpkinCandleUpgrade : EveryOtherTurnEnergyUpgrade<PumpkinCandle>;
public class SozuUpgrade : EveryOtherTurnEnergyUpgrade<Sozu>;
public class SpikedGauntletsUpgrade : EveryOtherTurnEnergyUpgrade<SpikedGauntlets>;
public class WhisperingEarringUpgrade : EveryOtherTurnEnergyUpgrade<WhisperingEarring>;

internal static class EveryOtherTurnEnergy
{
    public const string BonusKey = "BonusEnergy";

    [HarmonyPatch]
    private static class MaxEnergyPatch
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
            new[]
            {
                typeof(BloodSoakedRose), typeof(Ectoplasm), typeof(PaelsFlesh), typeof(PhilosophersStone),
                typeof(PrismaticGem), typeof(PumpkinCandle), typeof(Sozu), typeof(SpikedGauntlets),
                typeof(WhisperingEarring),
            }.Select(t => AccessTools.Method(t, nameof(RelicModel.ModifyMaxEnergy)));

        private static void Postfix(RelicModel __instance, Player player, decimal amount, ref decimal __result)
        {
            // Not this relic's owner, or the relic gives nothing this turn.
            if (__result <= amount)
                return;
            int bonus = CustomRelicUpgrade.IntValue(__instance, BonusKey, 0);
            if (bonus > 0 && player.PlayerCombatState?.TurnNumber is { } turn && turn % 2 == 0)
                __result += bonus;
        }
    }
}
