using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class LargeCapsuleSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<LargeCapsule>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CooldownVar(1), new SiphonVar(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Cooldown),
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Siphon)
    ];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await SiphonCmd.Cooldown(Amount(DynamicVars.Cooldown()), DynamicVars.Cooldown().Type, true, choiceContext, Owner, this);
        await SiphonCmd.Siphon(Amount(DynamicVars.Siphon()), choiceContext, Owner, this);
    }
}
