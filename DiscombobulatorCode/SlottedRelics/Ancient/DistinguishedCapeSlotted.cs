using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class DistinguishedCapeSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<DistinguishedCape>()
)
{
    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await CardPileCmd.AddGeneratedCardToCombat(UpgradeIfRelicUpgraded(CombatState.CreateCard<Apparition>(Owner)), PileType.Draw, Owner, CardPilePosition.Random);
        await CardPileCmd.AddGeneratedCardToCombat(CombatState.CreateCard<Clumsy>(Owner), PileType.Discard, Owner);
    }

    // Upgrading upgrades the Apparition only; the Clumsy is unchanged.
    protected override void OnUpgrade() { }
}
