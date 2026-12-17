using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.CardPools;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Colorless cards in card rewards come Upgraded. </summary>
public class DingyRugUpgrade : UpgradedFlagUpgrade<DingyRug>
{
    /// <summary>
    /// Dingy Rug has no card-options hook of its own, so this runs after all the others (Lava Lamp, Glitter…) for
    /// card rewards.
    /// </summary>
    [HarmonyPatch(typeof(Hook), nameof(Hook.TryModifyCardRewardOptions))]
    internal static class Patch
    {
        private static void Postfix(Player player, List<CardCreationResult> cardRewardOptions, CardCreationOptions creationOptions,
            ref List<AbstractModel> modifiers, ref bool __result)
        {
            if (player.GetRelic<DingyRug>() is not { } rug || !IsUpgraded(rug) ||
                !creationOptions.Flags.HasFlag(CardCreationFlags.IsCardReward))
                return;

            bool changed = false;
            foreach (CardCreationResult option in cardRewardOptions)
            {
                if (option.Card.Pool is ColorlessCardPool && UpgradedRewards.Upgrade(option, rug))
                    changed = true;
            }
            if (!changed)
                return;
            modifiers.Add(rug);
            __result = true;
        }
    }
}
