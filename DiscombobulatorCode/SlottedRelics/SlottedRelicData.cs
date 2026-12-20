using BaseLib.Abstracts;
using BaseLib.Utils;
using Discombobulator.DiscombobulatorCode.Extensions;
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
    public static readonly SavedSpireField<Player, List<ModelId>> SlottedRelics = ModelIdListField.Create("DISCOMBOBULATOR-SLOTTED_RELICS");
    public static readonly SavedSpireField<Player, List<ModelId>> RestSiteTally = ModelIdListField.Create("DISCOMBOBULATOR-REST_SITE_TALLY");
    public static readonly SavedSpireField<Player, int> LastTalliedFloor = new(() => -1, "DISCOMBOBULATOR-LAST_TALLIED_REST_FLOOR");

    public static readonly SavedSpireField<Player, List<ModelId>> SlottedRelicLevels = ModelIdListField.Create("DISCOMBOBULATOR-SLOTTED_RELIC_LEVELS");
    public static readonly SavedSpireField<RelicModel, int> RelicLevel = new(() => 0, "DISCOMBOBULATOR-RELIC_LEVEL");
    public static readonly SpireField<RelicModel, int> AppliedRelicLevel = new(() => 0);

    /// <summary> Uses of an upgraded relic spent so far (Bath Robes+ heals). </summary>
    public static readonly SavedSpireField<RelicModel, int> RelicUses = new(() => 0, "DISCOMBOBULATOR-RELIC_USES");

    /// <summary> The extra Act an upgraded Golden Compass gives the special path, or -1. </summary>
    public static readonly SavedSpireField<RelicModel, int> ExtraGoldenPathAct = new(() => -1, "DISCOMBOBULATOR-EXTRA_GOLDEN_PATH_ACT");

    /// <summary> Relic upgrade effects (CustomRelicUpgrade.OnUpgraded) queued but not run yet. </summary>
    public static readonly SavedSpireField<RelicModel, int> PendingUpgradeEffects = new(() => 0, "DISCOMBOBULATOR-PENDING_UPGRADE_EFFECTS");

    /// <summary> Upgrade effects queued by upgrades bought while the relic is slotted, one entry per upgrade. They run once it's unslotted. </summary>
    public static readonly SavedSpireField<Player, List<ModelId>> PendingSlottedUpgradeEffects = ModelIdListField.Create("DISCOMBOBULATOR-PENDING_SLOTTED_UPGRADE_EFFECTS");

    /// <summary>
    /// Relic upgrade effects that have run and did something, so the relic's description keeps a line for them.
    /// A count rather than the text: relic fields are part of the multiplayer checksum, and text depends on language.
    /// </summary>
    public static readonly SavedSpireField<RelicModel, int> AppliedUpgradeEffects = new(() => 0, "DISCOMBOBULATOR-APPLIED_UPGRADE_EFFECTS");

    /// <summary> <see cref="AppliedUpgradeEffects"/> of slotted relics, one entry per effect, until they're unslotted. </summary>
    public static readonly SavedSpireField<Player, List<ModelId>> SlottedAppliedUpgradeEffects = ModelIdListField.Create("DISCOMBOBULATOR-SLOTTED_APPLIED_UPGRADE_EFFECTS");

    /// <summary> Relic slots bought from the merchant, on top of the character's base slots. </summary>
    public static readonly SavedSpireField<Player, int> ExtraSlots = new(() => 0, "DISCOMBOBULATOR-EXTRA_SLOTS");

    /// <summary> Relic slots given up (Rusted Workbench's Overclock). Kept apart from <see cref="ExtraSlots"/>, which prices the slot service. </summary>
    public static readonly SavedSpireField<Player, int> LostSlots = new(() => 0, "DISCOMBOBULATOR-LOST_SLOTS");

    /// <summary> Relic slots gained from events (The Relic Fence's Pry Open). Kept apart from <see cref="ExtraSlots"/>, which prices the slot service. </summary>
    public static readonly SavedSpireField<Player, int> GainedSlots = new(() => 0, "DISCOMBOBULATOR-GAINED_SLOTS");

    /// <summary> Permanent max Cooldown reductions by relic id, one entry per point (Rusted Workbench's Tune Up). </summary>
    public static readonly SavedSpireField<Player, List<ModelId>> CooldownReductions = ModelIdListField.Create("DISCOMBOBULATOR-COOLDOWN_REDUCTIONS");

    /// <summary> Permanent max Cooldown increases by relic id, one entry per point (The Relic Fence's trades). </summary>
    public static readonly SavedSpireField<Player, List<ModelId>> CooldownPenalties = ModelIdListField.Create("DISCOMBOBULATOR-COOLDOWN_PENALTIES");

    /// <summary> Relics whose Siphon effect permanently triggers twice (Rusted Workbench's Overclock). </summary>
    public static readonly SavedSpireField<Player, List<ModelId>> DoubledRelics = ModelIdListField.Create("DISCOMBOBULATOR-DOUBLED_RELICS");

    static SlottedRelicsSpire()
    {
        RelicLevel.CopyOnClone((_, dst, level) => RelicLevel[dst] = level);
        AppliedRelicLevel.CopyOnClone((_, dst, level) => AppliedRelicLevel[dst] = level);
        RelicUses.CopyOnClone((_, dst, uses) => RelicUses[dst] = uses);
        ExtraGoldenPathAct.CopyOnClone((_, dst, act) => ExtraGoldenPathAct[dst] = act);
        AppliedUpgradeEffects.CopyOnClone((_, dst, count) => AppliedUpgradeEffects[dst] = count);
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

    /// <summary> How many of a slotted relic's upgrade effects ran before it was slotted (<see cref="SlottedRelicsSpire.AppliedUpgradeEffects"/>). </summary>
    public static int AppliedEffects(Player player, ModelId relicId) =>
        SlottedRelicsSpire.SlottedAppliedUpgradeEffects[player]?.Count(id => id == relicId) ?? 0;

    public static void SetAppliedEffects(Player player, ModelId relicId, int count)
    {
        var applied = SlottedRelicsSpire.SlottedAppliedUpgradeEffects[player] ?? [];
        applied.RemoveAll(id => id == relicId);
        applied.AddRange(Enumerable.Repeat(relicId, Math.Max(count, 0)));
        SlottedRelicsSpire.SlottedAppliedUpgradeEffects[player] = applied;
    }

    /// <param name="source">What gave the upgrade, for analytics (<see cref="Analytics.ModAnalytics.SlottedRelicUpgraded"/>).</param>
    public static bool Upgrade(Player player, ModelId relicId, string? source = null)
    {
        if (!CanUpgrade(player, relicId))
            return false;

        SetLevel(player, relicId, Level(player, relicId) + 1);
        Analytics.ModAnalytics.SlottedRelicUpgraded(player, relicId, source);
        Relics.RelicUpgrades.QueueSlottedEffect(player, relicId);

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

public static class SlottedRelicModifications
{
    public static int CooldownReduction(Player player, ModelId relicId) =>
        SlottedRelicsSpire.CooldownReductions[player]?.Count(id => id == relicId) ?? 0;

    public static void ReduceCooldown(Player player, ModelId relicId, int amount)
    {
        var reductions = SlottedRelicsSpire.CooldownReductions[player] ?? [];
        reductions.AddRange(Enumerable.Repeat(relicId, amount));
        SlottedRelicsSpire.CooldownReductions[player] = reductions;
    }

    public static int CooldownPenalty(Player player, ModelId relicId) =>
        SlottedRelicsSpire.CooldownPenalties[player]?.Count(id => id == relicId) ?? 0;

    public static void IncreaseCooldown(Player player, ModelId relicId, int amount)
    {
        var penalties = SlottedRelicsSpire.CooldownPenalties[player] ?? [];
        penalties.AddRange(Enumerable.Repeat(relicId, amount));
        SlottedRelicsSpire.CooldownPenalties[player] = penalties;
    }

    public static bool IsDoubled(Player player, ModelId relicId) =>
        SlottedRelicsSpire.DoubledRelics[player]?.Contains(relicId) ?? false;

    public static void SetDoubled(Player player, ModelId relicId)
    {
        var doubled = SlottedRelicsSpire.DoubledRelics[player] ?? [];
        if (!doubled.Contains(relicId))
            doubled.Add(relicId);
        SlottedRelicsSpire.DoubledRelics[player] = doubled;
    }

    public static void Apply(Player player, DiscombobulatorSlottedRelic slotted)
    {
        int change = CooldownPenalty(player, slotted.RelicId) - CooldownReduction(player, slotted.RelicId);
        if (change != 0)
        {
            slotted.MaxCooldown = Math.Max(slotted.MaxCooldown + change, 0);
            slotted.CurrentCooldown = Math.Min(slotted.CurrentCooldown, slotted.MaxCooldown);
        }
        slotted.IsDoubled = IsDoubled(player, slotted.RelicId);
    }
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
        if (player.PlayerCombatState is { } combatState &&
            (SlottedRelicsSpire.ExtraSlots[player] > 0 || SlottedRelicsSpire.GainedSlots[player] > 0 ||
             SlottedRelicsSpire.LostSlots[player] > 0))
        {
            int missing = SlottedRelicCatalog.SlotCount(player) - combatState.OrbQueue.Capacity;
            if (missing > 0)
                await OrbCmd.AddSlots(player, missing);
            else if (missing < 0)
                OrbCmd.RemoveSlots(player, -missing);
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