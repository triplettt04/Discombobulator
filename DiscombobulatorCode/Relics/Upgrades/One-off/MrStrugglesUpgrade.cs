using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Deals the turn number plus 3 damage to ALL enemies. </summary>
public class MrStrugglesUpgrade() : ExtraVarUpgrade<MrStruggles>(DamageKey, 0, 3)
{
    public const string DamageKey = "Damage";

    public static int AddBonus(int turnNumber, MrStruggles relic) => turnNumber + IntValue(relic, DamageKey, 0);

    /// <summary> The damage (the turn number) → turn number + bonus. </summary>
    [HarmonyPatch]
    internal static class Patch
    {
        private static MethodBase TargetMethod() =>
            UpgradePatching.AsyncMoveNext(AccessTools.Method(typeof(MrStruggles), nameof(MrStruggles.AfterPlayerTurnStart)));

        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions, MethodBase original) =>
            UpgradePatching.AdjustCallResult(instructions, original, 1,
                AccessTools.PropertyGetter(typeof(PlayerCombatState), nameof(PlayerCombatState.TurnNumber)),
                AccessTools.Method(typeof(MrStrugglesUpgrade), nameof(AddBonus)));
    }
}
