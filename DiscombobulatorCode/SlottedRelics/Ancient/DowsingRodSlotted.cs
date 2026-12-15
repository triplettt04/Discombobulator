using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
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
    protected override IEnumerable<DynamicVar> CanonicalVars => [new RepeatVar(1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        CardCmd.PreviewCardPileAdd(await CardPileCmd.AddGeneratedCardToCombat(
            UpgradeIfRelicUpgraded(CombatState.CreateCard<Abundance>(Owner)),
            PileType.Discard,
            Owner,
            CardPilePosition.Random));
    }

    // Upgrading upgrades the Abundance instead of adding a Repeat.
    protected override void OnUpgrade() { }
}
