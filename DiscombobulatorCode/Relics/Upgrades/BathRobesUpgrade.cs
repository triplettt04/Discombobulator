using Discombobulator.DiscombobulatorCode.SlottedRelics;
using HarmonyLib;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Rooms;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades;

/// <summary>
/// Heals at the start of the next 2 Boss combats instead of the next one. Heals used are counted in
/// <see cref="SlottedRelicsSpire.RelicUses"/>; the relic's own WasUsed marks it spent once they're all used.
/// </summary>
public class BathRobesUpgrade : CustomRelicUpgrade<BathRobes>
{
    public const string UsesKey = "Uses";

    public override IEnumerable<DynamicVar> ExtraVars => [new DynamicVar(UsesKey, 1)];

    protected override void Apply(BathRobes relic, int newLevel) => relic.DynamicVars[UsesKey].UpgradeValueBy(1);

    /// <summary> Upgrading a spent Bath Robes counts its one heal and brings it back for the rest. </summary>
    protected override Task OnUpgraded(BathRobes relic, int newLevel)
    {
        if (!relic.WasUsed)
            return Task.CompletedTask;
        SlottedRelicsSpire.RelicUses[relic] = Math.Max(SlottedRelicsSpire.RelicUses[relic], 1);
        if (SlottedRelicsSpire.RelicUses[relic] < IntValue(relic, UsesKey, 1))
        {
            relic.WasUsed = false;
            relic.Status = RelicStatus.Normal;
        }
        return Task.CompletedTask;
    }

    private static async Task Heal(BathRobes relic, int uses)
    {
        var creature = relic.Owner.Creature;
        relic.Flash();
        await CreatureCmd.Heal(creature, creature.MaxHp - creature.CurrentHp);
        SlottedRelicsSpire.RelicUses[relic]++;
        if (SlottedRelicsSpire.RelicUses[relic] >= uses)
            relic.WasUsed = true;
    }

    /// <summary> Same as the base hook, but only spent once every heal is used. </summary>
    [HarmonyPatch(typeof(BathRobes), nameof(BathRobes.BeforeCombatStart))]
    internal static class Patch
    {
        private static bool Prefix(BathRobes __instance, ref Task __result)
        {
            int uses = IntValue(__instance, UsesKey, 1);
            if (uses <= 1)
                return true;
            var owner = __instance.Owner;
            __result = !__instance.WasUsed && !owner.Creature.IsDead && owner.RunState.CurrentRoom.RoomType == RoomType.Boss
                ? Heal(__instance, uses)
                : Task.CompletedTask;
            return false;
        }
    }
}
