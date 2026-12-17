using System.Reflection.Emit;
using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rewards;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Each card reward can be rerolled twice instead of once. </summary>
public class DriftwoodUpgrade : CustomRelicUpgrade<Driftwood>
{
    public const string RerollsKey = "Rerolls";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(RerollsKey, 1)];

    protected override void Apply(Driftwood relic, int newLevel) => relic.DynamicVars[RerollsKey].UpgradeValueBy(1);

    /// <summary> Rerolls left per card reward, for rewards that allow more than one. </summary>
    private static readonly ConditionalWeakTable<CardReward, StrongBox<int>> RerollsLeft = new();

    /// <summary> Replaces Reroll's <c>CanReroll = false</c>: stays true while rerolls are left. </summary>
    public static bool KeepReroll(CardReward reward) => RerollsLeft.TryGetValue(reward, out var left) && --left.Value > 0;

    [HarmonyPatch(typeof(Driftwood), nameof(Driftwood.TryModifyRewardsLate))]
    internal static class RewardsPatch
    {
        private static void Postfix(Driftwood __instance, List<Reward> rewards, bool __result)
        {
            int rerolls = IntValue(__instance, RerollsKey, 1);
            if (!__result || rerolls <= 1)
                return;
            foreach (CardReward reward in rewards.OfType<CardReward>())
            {
                if (!RerollsLeft.TryGetValue(reward, out _))
                    RerollsLeft.Add(reward, new StrongBox<int>(rerolls));
            }
        }
    }

    [HarmonyPatch(typeof(CardReward), nameof(CardReward.Reroll))]
    internal static class RerollPatch
    {
        private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            var setter = AccessTools.PropertySetter(typeof(CardReward), nameof(CardReward.CanReroll));
            var list = instructions.ToList();
            bool replaced = false;
            for (int i = 1; i < list.Count; i++)
            {
                if (!replaced && list[i].Calls(setter) && list[i - 1].opcode == OpCodes.Ldc_I4_0)
                {
                    // this.CanReroll = false  →  this.CanReroll = KeepReroll(this)
                    list[i - 1].opcode = OpCodes.Ldarg_0;
                    list.Insert(i, new CodeInstruction(OpCodes.Call, AccessTools.Method(typeof(DriftwoodUpgrade), nameof(KeepReroll))));
                    replaced = true;
                }
            }
            if (!replaced)
                MainFile.Logger.Warn("Driftwood upgrade: couldn't find CanReroll = false in CardReward.Reroll.");
            return list;
        }
    }
}
