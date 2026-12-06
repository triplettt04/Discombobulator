using Discombobulator.DiscombobulatorCode.Cards.Token;
using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.Relics.Basic;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Custom.Basic;

public class RelicShapedPebbleSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 0,
    currentCooldown: 0,
    relicId: ModelDb.GetId<RelicShapedPebble>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new RepeatVar(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromCard<Pebble>(IsUpgraded)
    ];

    public override async Task Passive(PlayerChoiceContext choiceContext, Creature? target)
    {
        await Pebble.CreateInHand(Owner, 1, CombatState, upgraded: IsUpgraded);
    }

    // Upgrading upgrades the Pebble instead of adding a Repeat.
    protected override void OnUpgrade() { }
}