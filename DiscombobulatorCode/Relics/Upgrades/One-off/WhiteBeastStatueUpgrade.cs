using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Hooks;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rewards;
using MegaCrit.Sts2.Core.Rooms;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Combat rewards always have 2 Potions instead of 1. </summary>
public class WhiteBeastStatueUpgrade : CustomRelicUpgrade<WhiteBeastStatue>
{
    public const string PotionsKey = "Potions";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(PotionsKey, 1)];

    protected override void Apply(WhiteBeastStatue relic, int newLevel) => relic.DynamicVars[PotionsKey].UpgradeValueBy(1);

    /// <summary>
    /// The base relic only forces the usual potion drop; the extra ones are added here. White Beast Statue has no
    /// rewards hook of its own, so this runs after the others.
    /// </summary>
    [HarmonyPatch(typeof(Hook), nameof(Hook.ModifyRewards))]
    internal static class Patch
    {
        private static void Postfix(Player player, List<Reward> rewards, AbstractRoom? room, ref IEnumerable<AbstractModel> __result)
        {
            if (room == null || !room.RoomType.IsCombatRoom() || player.GetRelic<WhiteBeastStatue>() is not { } statue)
                return;
            int potions = IntValue(statue, PotionsKey, 1);
            if (potions <= 1)
                return;
            for (int i = 1; i < potions; i++)
                rewards.Add(new PotionReward(player));
            __result = [.. __result, statue];
        }
    }
}
