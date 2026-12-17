using System.Runtime.CompilerServices;
using HarmonyLib;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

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

    /// <summary>
    /// The base hook marks the combat as soon as damage counts. When it does, add that damage to the total and undo
    /// the mark while the total is within the allowance.
    /// </summary>
    [HarmonyPatch(typeof(LavaLamp), nameof(LavaLamp.AfterDamageReceived))]
    internal static class DamagePatch
    {
        private static void Prefix(LavaLamp __instance, out bool __state) => __state = __instance.TookDamageThisCombat;

        private static void Postfix(LavaLamp __instance, DamageResult result, bool __state)
        {
            int allowance = IntValue(__instance, DamageKey, 0);
            if (allowance <= 0 || __state || !__instance.TookDamageThisCombat)
                return;

            var taken = DamageTaken.GetOrCreateValue(__instance);
            taken.Value += result.UnblockedDamage;
            if (taken.Value <= allowance)
                __instance.TookDamageThisCombat = false;
        }
    }
}
