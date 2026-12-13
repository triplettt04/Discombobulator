using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Event;

public class DarkstonePeriaptSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<DarkstonePeriapt>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new MaxHpVar(10)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await CreatureCmd.GainMaxHp(Owner.Creature, Amount(DynamicVars.MaxHp));
        
        var card = Owner.RunState.Rng.CombatCardSelection.NextItem(
            [.. PileType.Hand.GetPile(Owner).Cards.Where(c => !c.Keywords.Contains(CardKeyword.Eternal))]);
        if (card == null)
            return;
        
        await RerollCmd.RerollInto(choiceContext, card, CombatState.CreateCard<Clumsy>(Owner), this);
    }
}
