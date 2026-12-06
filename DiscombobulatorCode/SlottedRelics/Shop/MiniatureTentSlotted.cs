using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Shop;

public class MiniatureTentSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<MiniatureTent>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new HealVar(2), new SiphonVar(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Siphon)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await CreatureCmd.Heal(Owner.Creature, Amount(DynamicVars.Heal), true);
        var card = await CardSelectCmd.FromHandForUpgrade(choiceContext, Owner, this);
        if (card != null)
            CardCmd.Upgrade(card);
        await SiphonCmd.Siphon(Amount(DynamicVars.Siphon()), choiceContext, Owner, this);
    }
}
