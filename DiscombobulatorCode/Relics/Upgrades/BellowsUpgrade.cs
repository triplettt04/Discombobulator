using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary> The first 2 Hands you draw each combat are Upgraded instead of the first. </summary>
public class BellowsUpgrade : CustomRelicUpgrade<Bellows>
{
    public const string HandsKey = "Hands";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(HandsKey, 1)];

    protected override void Apply(Bellows relic, int newLevel) => relic.DynamicVars[HandsKey].UpgradeValueBy(1);

    /// <summary> Same as the base hook with the turn limit raised. </summary>
    [HarmonyPatch(typeof(Bellows), nameof(Bellows.AfterPlayerTurnStart))]
    internal static class Patch
    {
        private static bool Prefix(Bellows __instance, Player player, ref Task __result)
        {
            int hands = IntValue(__instance, HandsKey, 1);
            if (hands <= 1)
                return true;

            __result = Task.CompletedTask;
            if (player != __instance.Owner || player.PlayerCombatState.TurnNumber > hands)
                return false;
            __instance.Flash();
            CardCmd.Upgrade(PileType.Hand.GetPile(player).Cards, CardPreviewStyle.HorizontalLayout);
            return false;
        }
    }
}
