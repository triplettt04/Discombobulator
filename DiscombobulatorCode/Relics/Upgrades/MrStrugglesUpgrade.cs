using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary> Deals the turn number plus 3 damage to ALL enemies. </summary>
public class MrStrugglesUpgrade : CustomRelicUpgrade<MrStruggles>
{
    public const string DamageKey = "Damage";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(DamageKey, 0)];

    protected override void Apply(MrStruggles relic, int newLevel) => relic.DynamicVars[DamageKey].UpgradeValueBy(3);

    /// <summary> Same as the base hook with the bonus added. </summary>
    private static async Task Strike(MrStruggles relic, PlayerChoiceContext choiceContext, Player player, int bonus)
    {
        relic.Flash();
        var combatState = player.Creature.CombatState;
        await CreatureCmd.Damage(choiceContext, combatState.HittableEnemies, player.PlayerCombatState.TurnNumber + bonus,
            ValueProp.Unpowered, player.Creature);
    }

    [HarmonyPatch(typeof(MrStruggles), nameof(MrStruggles.AfterPlayerTurnStart))]
    internal static class Patch
    {
        private static bool Prefix(MrStruggles __instance, PlayerChoiceContext choiceContext, Player player, ref Task __result)
        {
            int bonus = IntValue(__instance, DamageKey, 0);
            if (bonus <= 0)
                return true;
            __result = player == __instance.Owner ? Strike(__instance, choiceContext, player, bonus) : Task.CompletedTask;
            return false;
        }
    }
}
