using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Heals the first 2 times you lose HP on your turn instead of the first time. </summary>
public class DemonTongueUpgrade : CustomRelicUpgrade<DemonTongue>
{
    public const string TimesKey = "Times";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(TimesKey, 1)];

    protected override void Apply(DemonTongue relic, int newLevel) => relic.DynamicVars[TimesKey].UpgradeValueBy(1);

    private static readonly Lazy<AccessTools.FieldRef<DemonTongue, bool>?> TriggeredThisTurn = UpgradePatching.Bind(
        "DemonTongue._triggeredThisTurn", () => AccessTools.FieldRefAccess<DemonTongue, bool>("_triggeredThisTurn"));

    private sealed class Counter
    {
        public int ExtraTriggers;
    }

    private static readonly ConditionalWeakTable<DemonTongue, Counter> Counters = new();

    /// <summary>
    /// Before a trigger the base game would skip as already used this turn, clears its flag if extra triggers remain.
    /// The checks mirror the base game's, so an extra trigger is only spent on a heal that will happen.
    /// </summary>
    [HarmonyPatch(typeof(DemonTongue), nameof(DemonTongue.AfterDamageReceived))]
    internal static class TriggerPatch
    {
        private static void Prefix(DemonTongue __instance, Creature target, DamageResult result)
        {
            int extra = IntValue(__instance, TimesKey, 1) - 1;
            if (extra <= 0 || TriggeredThisTurn.Value is not { } triggered || !triggered(__instance))
                return;

            var owner = __instance.Owner.Creature;
            if (owner.CombatState?.CurrentSide != owner.Side || target != owner || result.UnblockedDamage <= 0)
                return;

            var counter = Counters.GetOrCreateValue(__instance);
            if (counter.ExtraTriggers >= extra)
                return;

            counter.ExtraTriggers++;
            triggered(__instance) = false;
        }
    }

    [HarmonyPatch(typeof(DemonTongue), nameof(DemonTongue.BeforeSideTurnStart))]
    internal static class ResetPatch
    {
        private static void Postfix(DemonTongue __instance, IReadOnlyList<Creature> participants)
        {
            if (participants.Contains(__instance.Owner.Creature))
                Counters.GetOrCreateValue(__instance).ExtraTriggers = 0;
        }
    }
}
