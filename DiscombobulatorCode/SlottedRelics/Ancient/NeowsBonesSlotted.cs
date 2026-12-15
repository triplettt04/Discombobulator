using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class NeowsBonesSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<NeowsBones>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var pool = new[] { PileType.Hand, PileType.Draw, PileType.Discard }
            .SelectMany(p => p.GetPile(Owner).Cards)
            .Where(c => c.Type is CardType.Curse or CardType.Status)
            .ToList();

        for (int i = 0; i < Amount(DynamicVars.Cards); i++)
        {
            if (pool.Count == 0)
                break;
            
            var card = Owner.RunState.Rng.CombatCardSelection.NextItem(pool);
            if (card == null)
                break;
            
            pool.Remove(card);
            await CardCmd.Exhaust(choiceContext, card);
        }
    }
}
