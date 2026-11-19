using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class SneckoEyeSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<SneckoEye>()
)
{
    public override Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var slither = ModelDb.Enchantment<Slither>();
        foreach (var card in PileType.Hand.GetPile(Owner).Cards.Where(slither.CanEnchant).ToList())
        {
            card.EnergyCost.SetThisCombat(Owner.RunState.Rng.CombatEnergyCosts.NextInt(4), false);
            NCard.FindOnTable(card)?.PlayRandomizeCostAnim();
        }
        return Task.CompletedTask;
    }
}
