using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class RadiantPearlSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<RadiantPearl>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new RepeatVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await CardPileCmd.AddGeneratedCardToCombat(UpgradeIfRelicUpgraded(CombatState.CreateCard<Luminesce>(Owner)), PileType.Hand, Owner);
    }

    // Upgrading upgrades the Luminesce instead of adding a Repeat.
    protected override void OnUpgrade() { }
}
