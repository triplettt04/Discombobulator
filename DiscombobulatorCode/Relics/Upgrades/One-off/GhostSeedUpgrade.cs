using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary>
/// Also Exhausts ALL Strikes and Defends at the start of combat, before the first hand is drawn (the same cards the
/// base relic makes Ethereal: Basic Strikes and Defends).
/// </summary>
public class GhostSeedUpgrade : UpgradedFlagUpgrade<GhostSeed>
{
    private static bool IsBasicStrikeOrDefend(CardModel card) =>
        card.Rarity == CardRarity.Basic && (card.Tags.Contains(CardTag.Strike) || card.Tags.Contains(CardTag.Defend));

    private static async Task ExhaustAll(GhostSeed relic, Player player, PlayerChoiceContext context)
    {
        var cards = RazorToothUpgrade.CombatPiles.SelectMany(p => p.GetPile(player).Cards).Where(IsBasicStrikeOrDefend).ToList();
        if (cards.Count == 0)
            return;
        relic.Flash();
        context.PushModel(relic);
        try
        {
            foreach (CardModel card in cards)
                await CardCmd.Exhaust(context, card);
        }
        finally
        {
            context.PopModel(relic);
        }
    }

    [HarmonyPatch(typeof(Hook), nameof(Hook.BeforeHandDraw))]
    internal static class Patch
    {
        private static void Postfix(Player player, PlayerChoiceContext playerChoiceContext, ref Task __result)
        {
            if (player.PlayerCombatState == null || player.PlayerCombatState.TurnNumber > 1 || player.GetRelic<GhostSeed>() is not { } relic || !IsUpgraded(relic))
                return;
            __result = UpgradePatching.Then(__result, () => ExhaustAll(relic, player, playerChoiceContext));
        }
    }
}
