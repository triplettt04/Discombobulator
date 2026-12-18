using System.Reflection;
using HarmonyLib;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

// Relics that add 1 to a count (plays, hits, Orb triggers) when they apply: upgraded, they add 2. Each hook takes the
// count as its last argument, so one patch adds the relic's var instead of the 1. The var names match each relic's
// text override in relics.json.

/// <summary> The first card each combat is played 2 extra times. </summary>
public class ThrowingAxeUpgrade() : ExtraVarUpgrade<ThrowingAxe>(PlaysKey, 1, 1)
{
    public const string PlaysKey = "Plays";
}

/// <summary> Multi-hit Attacks hit 2 additional times. </summary>
public class ThumbscrewUpgrade() : ExtraVarUpgrade<Thumbscrew>(HitsKey, 1, 1)
{
    public const string HitsKey = "Hits";
}

/// <summary> The rightmost Orb triggers its passive 2 additional times. </summary>
public class GoldPlatedCablesUpgrade() : ExtraVarUpgrade<GoldPlatedCables>(TriggersKey, 1, 1)
{
    public const string TriggersKey = "Triggers";
}

internal static class ExtraTriggers
{
    private static readonly Dictionary<Type, string> Keys = new()
    {
        [typeof(ThrowingAxe)] = ThrowingAxeUpgrade.PlaysKey,
        [typeof(Thumbscrew)] = ThumbscrewUpgrade.HitsKey,
        [typeof(GoldPlatedCables)] = GoldPlatedCablesUpgrade.TriggersKey,
    };

    [HarmonyPatch]
    private static class Patch
    {
        private static IEnumerable<MethodBase> TargetMethods() =>
        [
            AccessTools.Method(typeof(ThrowingAxe), nameof(ThrowingAxe.ModifyCardPlayCount)),
            AccessTools.Method(typeof(Thumbscrew), nameof(Thumbscrew.ModifyAttackHitCount)),
            AccessTools.Method(typeof(GoldPlatedCables), nameof(GoldPlatedCables.ModifyOrbPassiveTriggerCounts)),
        ];

        private static void Postfix(RelicModel __instance, object[] __args, ref int __result)
        {
            int count = (int)__args[^1];
            if (__result != count && Keys.TryGetValue(__instance.GetType(), out var key))
                __result = count + CustomRelicUpgrade.IntValue(__instance, key, 1);
        }
    }
}
