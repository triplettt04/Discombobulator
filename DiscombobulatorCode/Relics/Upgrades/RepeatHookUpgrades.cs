using HarmonyLib;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary>
/// When upgraded, a relic hook runs once more right after the base one, so all the base checks and effects apply again.
/// <see cref="Repeating"/> stops the repeat call from repeating itself: it's set while the repeat starts, which is when
/// Harmony's postfix on that call runs.
/// </summary>
internal static class HookRepeat
{
    private static bool _repeating;

    public static bool Repeating => _repeating;

    public static Task Then(Task original, Func<Task> again) =>
        UpgradePatching.Then(original, async () =>
        {
            Task repeat;
            _repeating = true;
            try { repeat = again(); }
            finally { _repeating = false; }
            await repeat;
        });
}

/// <summary> Adds a second Joy and Sadness at the start of each combat. </summary>
public class BizarreLampUpgrade : UpgradedFlagUpgrade<BizarreLamp>
{
    [HarmonyPatch(typeof(BizarreLamp), nameof(BizarreLamp.BeforeHandDraw))]
    private static class HookPatch
    {
        private static void Postfix(BizarreLamp __instance, Player player, PlayerChoiceContext choiceContext,
            ICombatState combatState, ref Task __result)
        {
            if (HookRepeat.Repeating || !IsUpgraded(__instance))
                return;
            __result = HookRepeat.Then(__result, () => __instance.BeforeHandDraw(player, choiceContext, combatState));
        }
    }
}

/// <summary> Triggers the passive ability of all Orbs twice when you lost HP during the previous turn. </summary>
public class EmotionChipUpgrade : UpgradedFlagUpgrade<EmotionChip>
{
    [HarmonyPatch(typeof(EmotionChip), nameof(EmotionChip.AfterPlayerTurnStart))]
    private static class HookPatch
    {
        private static void Postfix(EmotionChip __instance, PlayerChoiceContext choiceContext, Player player, ref Task __result)
        {
            if (HookRepeat.Repeating || !IsUpgraded(__instance))
                return;
            __result = HookRepeat.Then(__result, () => __instance.AfterPlayerTurnStart(choiceContext, player));
        }
    }
}
