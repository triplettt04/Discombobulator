using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary> Also Upgrades ALL your Attacks and Skills at the start of combat, before the first hand is drawn. </summary>
public class RazorToothUpgrade : UpgradedFlagUpgrade<RazorTooth>
{
    public static readonly PileType[] CombatPiles = [PileType.Draw, PileType.Hand, PileType.Discard];

    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeHandDraw))]
    internal static class Patch
    {
        private static void Postfix(Player player, ref Task __result)
        {
            if (player.PlayerCombatState == null || player.PlayerCombatState.TurnNumber > 1 || player.GetRelic<RazorTooth>() is not { } relic || !IsUpgraded(relic))
                return;
            __result = UpgradePatching.Then(__result, () =>
            {
                var cards = CombatPiles.SelectMany(p => p.GetPile(player).Cards)
                    .Where(c => c.Type is CardType.Attack or CardType.Skill && c.IsUpgradable).ToList();
                if (cards.Count > 0)
                {
                    relic.Flash();
                    CardCmd.Upgrade(cards, CardPreviewStyle.None);
                }
                return Task.CompletedTask;
            });
        }
    }
}
