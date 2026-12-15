using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Shop;

public class KifudaSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 0,
    currentCooldown: 0,
    relicId: ModelDb.GetId<Kifuda>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(0),
        new CalculationExtraVar(3),
        new CalculatedBlockVar(ValueProp.Unpowered).WithMultiplier((card, _) => BlockFor(card.Owner))
    ];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {   
        await CreatureCmd.GainBlock(Owner.Creature, Amount(DynamicVars.CalculatedBlock), ValueProp.Unpowered, null);
    }
    
    private static int BlockFor(Player player) => PileType.Hand.GetPile(player).Cards.Count(c => c.Type is CardType.Skill);

    protected override bool AddPreviewVars(LocString preview, Player player)
    {
        if (player.Creature.CombatState == null)
            return false;
        preview.Add("Block", BlockFor(player));
        return true;
    }
}
