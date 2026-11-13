using BaseLib.Abstracts;
using BaseLib.Utils;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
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
        Player? player = LocalContext.GetMe(combatState);
        if (player==null || !participants.Contains(player.Creature) || player.PlayerCombatState?.TurnNumber > 1)
            return;
        
        var slottedRelics = SlottedRelicsSpire.SlottedRelics[player];
        if (slottedRelics == null)
        {
            slottedRelics = [];
            SlottedRelicsSpire.SlottedRelics[player] = slottedRelics;
        }
            
        foreach (var modelId in slottedRelics)
        {
            //Insert slotted relics into combat
            var slottedRelic = ModelDb.GetById<DiscombobulatorSlottedRelic>(modelId).ToMutable();
            await OrbCmd.Channel(new BlockingPlayerChoiceContext(), slottedRelic, player);
            
            //Disable the associated relic
            var relic = player.Relics.FirstOrDefault(r => r.Id == ((DiscombobulatorSlottedRelic)slottedRelic).RelicId);
            if (relic != null)
                relic.Status = RelicStatus.Disabled;
        }
    }
}