using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Event;

public class FragrantMushroomSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 0,
    currentCooldown: 0,
    relicId: ModelDb.GetId<FragrantMushroom>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new HpLossVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await CreatureCmd.Damage(choiceContext, Owner.Creature, Amount(DynamicVars.HpLoss), ValueProp.Unblockable | ValueProp.Unpowered, null, null);
        var cards = PileType.Hand.GetPile(Owner).Cards.Where(c => c.IsUpgradable).ToList();
        foreach (var card in cards)
            CardCmd.Upgrade(card);
    }
}
