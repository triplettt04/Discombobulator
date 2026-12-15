using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Shop;

public class TheAbacusSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 2,
    currentCooldown: 0,
    relicId: ModelDb.GetId<TheAbacus>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(0),
        new CalculationExtraVar(1),
        new CalculatedBlockVar(ValueProp.Unpowered).WithMultiplier((card, _) => PileType.Discard.GetPile(card.Owner).Cards.Count)
    ];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await CreatureCmd.GainBlock(Owner.Creature, Amount(DynamicVars.CalculatedBlock), ValueProp.Unpowered, null);
    }
    
    protected override void OnUpgrade() => DynamicVars[MaxCooldownKey].UpgradeValueBy(-1);
}
