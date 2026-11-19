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
        foreach (var relicId in SlottedRelicCatalog.SlottedIds(player).ToList())
        {
            var legacyRelic = player.Relics.FirstOrDefault(r => r.Id == relicId);
            if (legacyRelic != null)
            {
                legacyRelic.Status = RelicStatus.Normal;
                SlottedRelicCatalog.TakeFromRelics(player, legacyRelic);
            }

            //Insert slotted relics into combat
            var slottedRelic = SlottedRelicCatalog.Create(relicId);
            await OrbCmd.Channel(choiceContext, slottedRelic, player);
        }
    }
}