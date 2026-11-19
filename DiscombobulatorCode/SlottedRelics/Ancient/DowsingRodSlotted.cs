using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class DowsingRodSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 4,
    currentCooldown: 0,
    relicId: ModelDb.GetId<DowsingRod>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await CardPileCmd.AddGeneratedCardToCombat(CombatState.CreateCard<Abundance>(Owner), PileType.Draw, Owner, CardPilePosition.Random);
    }
}
