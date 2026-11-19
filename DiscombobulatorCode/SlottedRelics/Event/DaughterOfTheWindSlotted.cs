using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Event;

public class DaughterOfTheWindSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 2,
    currentCooldown: 0,
    relicId: ModelDb.GetId<DaughterOfTheWind>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var count = CombatManager.Instance.History.CardPlaysFinished
            .Count(e => e.CardPlay.Player == Owner && e.CardPlay.Card.Type == CardType.Attack);
        if (count == 0)
            return;
        await CreatureCmd.GainBlock(Owner.Creature, 1 * count, ValueProp.Unpowered, null);
    }
}
