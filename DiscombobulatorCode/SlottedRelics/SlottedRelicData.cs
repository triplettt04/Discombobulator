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