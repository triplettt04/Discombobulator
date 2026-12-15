using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary> Still upgrades card rewards if you took 5 or less damage in combat (instead of none). </summary>
public class LavaLampUpgrade : CustomRelicUpgrade<LavaLamp>
{
    public const string DamageKey = "Damage";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(DamageKey, 0)];

    protected override void Apply(LavaLamp relic, int newLevel) => relic.DynamicVars[DamageKey].UpgradeValueBy(5);

    /// <summary>
    /// Damage taken this combat. Not saved: after a mid-combat reload it counts from 0 again, but a combat that had
    /// already gone over keeps the relic's own saved flag.
    /// </summary>
    private static readonly ConditionalWeakTable<LavaLamp, StrongBox<int>> DamageTaken = new();

    [HarmonyPatch(typeof(LavaLamp), nameof(LavaLamp.AfterRoomEntered))]
    internal static class RoomPatch
    {
        private static void Postfix(LavaLamp __instance) => DamageTaken.AddOrUpdate(__instance, new StrongBox<int>(0));
    }

    /// <summary> Same checks as the base hook, but only marks the combat once the total goes over the allowance. </summary>
    [HarmonyPatch(typeof(LavaLamp), nameof(LavaLamp.AfterDamageReceived))]
    internal static class DamagePatch
    {
        private static bool Prefix(LavaLamp __instance, Creature target, DamageResult result, ValueProp props, ref Task __result)
        {
            int allowance = IntValue(__instance, DamageKey, 0);
            if (allowance <= 0)
                return true;

            __result = Task.CompletedTask;
            if (__instance.Owner.RunState.CurrentRoom is not CombatRoom || target != __instance.Owner.Creature ||
                result.UnblockedDamage <= 0 || props.HasFlag(ValueProp.Unblockable))
                return false;

            var taken = DamageTaken.GetOrCreateValue(__instance);
            taken.Value += result.UnblockedDamage;
            if (taken.Value > allowance)
                __instance.TookDamageThisCombat = true;
            return false;
        }
    }
}
