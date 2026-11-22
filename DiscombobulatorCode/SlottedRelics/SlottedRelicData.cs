using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics;

public class SlottedRelicsSpire
{
    public static readonly SavedSpireField<Player, List<ModelId>> SlottedRelics = new(() => [], "DISCOMBOBULATOR-SLOTTED_RELICS");
    public static readonly SavedSpireField<Player, List<ModelId>> RestSiteTally = new(() => [], "DISCOMBOBULATOR-REST_SITE_TALLY");
    public static readonly SavedSpireField<Player, int> LastTalliedFloor = new(() => -1, "DISCOMBOBULATOR-LAST_TALLIED_REST_FLOOR");

    public static readonly SavedSpireField<Player, List<ModelId>> SlottedRelicLevels = new(() => [], "DISCOMBOBULATOR-SLOTTED_RELIC_LEVELS");
    public static readonly SavedSpireField<RelicModel, int> RelicLevel = new(() => 0, "DISCOMBOBULATOR-RELIC_LEVEL");
    public static readonly SpireField<RelicModel, int> AppliedRelicLevel = new(() => 0);

    /// <summary> Relic slots bought from the merchant, on top of the character's base slots. </summary>
    public static readonly SavedSpireField<Player, int> ExtraSlots = new(() => 0, "DISCOMBOBULATOR-EXTRA_SLOTS");

    static SlottedRelicsSpire()
    {
        RelicLevel.CopyOnClone((_, dst, level) => RelicLevel[dst] = level);
        AppliedRelicLevel.CopyOnClone((_, dst, level) => AppliedRelicLevel[dst] = level);
    }
}

public static class SlottedRelicUpgrades
{
    public static int Level(Player player, ModelId relicId) =>
        SlottedRelicsSpire.SlottedRelicLevels[player]?.Count(id => id == relicId) ?? 0;

    public static void SetLevel(Player player, ModelId relicId, int level)
    {
        var levels = SlottedRelicsSpire.SlottedRelicLevels[player] ?? [];
        levels.RemoveAll(id => id == relicId);
        levels.AddRange(Enumerable.Repeat(relicId, Math.Max(level, 0)));
        SlottedRelicsSpire.SlottedRelicLevels[player] = levels;
    }

    public static bool CanUpgrade(Player player, ModelId relicId) =>
        Level(player, relicId) < SlottedRelicCatalog.ForRelic(relicId).MaxUpgradeLevel;

    public static bool Upgrade(Player player, ModelId relicId)
    {
        if (!CanUpgrade(player, relicId))
            return false;

        SetLevel(player, relicId, Level(player, relicId) + 1);

        var orbs = player.PlayerCombatState?.OrbQueue.Orbs
            .OfType<DiscombobulatorSlottedRelic>()
            .Where(s => s.RelicId == relicId) ?? [];
        foreach (var slotted in orbs)
        {
            slotted.UpgradeInternal();
            Nodes.SlottedRelicNodes.FindOrb(slotted)?.UpdateVisuals(isEvoking: false);
        }

        return true;
    }

    public static void Apply(Player player, DiscombobulatorSlottedRelic slotted) =>
        slotted.ApplyUpgradeLevels(Level(player, slotted.RelicId));
}

public static class SlottedRelicRestSiteTally
{
    public static int Count(Player player, ModelId relicId) =>
        SlottedRelicsSpire.RestSiteTally[player]?.Count(id => id == relicId) ?? 0;

    public static void Record(Player player, ModelId relicId)
    {
        var tally = SlottedRelicsSpire.RestSiteTally[player] ?? [];
        tally.Add(relicId);
        SlottedRelicsSpire.RestSiteTally[player] = tally;
    }

    public static void RecordSlotted(Player player)
    {
        int floor = player.RunState.TotalFloor;
        if (SlottedRelicsSpire.LastTalliedFloor[player] == floor)
            return;

        SlottedRelicsSpire.LastTalliedFloor[player] = floor;
        foreach (var relicId in SlottedRelicCatalog.SlottedIds(player))
            Record(player, relicId);
    }
}

public class SlottedRelicSingleton() : CustomSingletonModel(HookType.Combat)
{
    /// <summary>
    /// Load the player's slotted relics into orb slots
    /// </summary>
    public override async Task BeforeSideTurnStart(
        PlayerChoiceContext choiceContext,
        CombatSide side,
        IReadOnlyList<Creature> participants,
        ICombatState combatState)
    {
        foreach (var creature in participants)
        {
            if (creature.IsPlayer && creature.Player is { } player && player.PlayerCombatState?.TurnNumber <= 1)
                await LoadSlottedRelics(choiceContext, player);
        }
    }

    private static async Task LoadSlottedRelics(PlayerChoiceContext choiceContext, Player player)
    {
        // Bought slots aren't part of the character's orb slots, so add them for this combat.
        if (SlottedRelicsSpire.ExtraSlots[player] > 0 && player.PlayerCombatState is { } combatState)
        {
            int missing = SlottedRelicCatalog.SlotCount(player) - combatState.OrbQueue.Capacity;
            if (missing > 0)
                await OrbCmd.AddSlots(player, missing);
        }

        foreach (var relicId in SlottedRelicCatalog.SlottedIds(player).ToList())
        {
            var legacyRelic = player.Relics.FirstOrDefault(r => r.Id == relicId);
            if (legacyRelic != null)
            {
                legacyRelic.Status = RelicStatus.Normal;
                SlottedRelicCatalog.TakeFromRelics(player, legacyRelic);
            }

            //Insert slotted relics into combat
            var slottedRelic = SlottedRelicCatalog.Create(relicId, player);
            await OrbCmd.Channel(choiceContext, slottedRelic, player);
        }
    }
}