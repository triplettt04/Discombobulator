using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Draws 2 cards when the Hand empties instead of 1. </summary>
public class UnceasingTopUpgrade : CustomRelicUpgrade<UnceasingTop>
{
    public const string CardsKey = "Cards";

    public override IEnumerable<DynamicVar> ExtraVars => [new CardsVar(1)];

    protected override void Apply(UnceasingTop relic, int newLevel) => relic.DynamicVars[CardsKey].UpgradeValueBy(1);

    private static readonly Lazy<Func<PlayerTurnPhase, bool>?> IsValidPhase = UpgradePatching.Bind(
        "UnceasingTop.IsValidPhase", () => AccessTools.MethodDelegate<Func<PlayerTurnPhase, bool>>(
            AccessTools.Method(typeof(UnceasingTop), "IsValidPhase")));

    /// <summary> After the base game's draw, draws the extra cards under the same conditions. </summary>
    [HarmonyPatch(typeof(UnceasingTop), nameof(UnceasingTop.AfterHandEmptied))]
    internal static class Patch
    {
        private static void Postfix(UnceasingTop __instance, PlayerChoiceContext choiceContext, Player player, ref Task __result)
        {
            int extra = IntValue(__instance, CardsKey, 1) - 1;
            if (extra <= 0 || player != __instance.Owner || IsValidPhase.Value is not { } isValidPhase)
                return;

            __result = UpgradePatching.Then(__result, () => player.PlayerCombatState != null && 
                isValidPhase(player.PlayerCombatState.Phase) ? CardPileCmd.Draw(choiceContext, extra, player) : Task.CompletedTask);
        }
    }
}
