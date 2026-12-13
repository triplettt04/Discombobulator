using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Event;

public class WongosMysteryTicketSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 8,
    currentCooldown: 0,
    relicId: ModelDb.GetId<WongosMysteryTicket>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CooldownVar(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Cooldown),
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Siphon)
    ];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await SiphonCmd.CooldownAll(Amount(DynamicVars.Cooldown()), DynamicVars.Cooldown().Type, Owner, this);
        await SiphonCmd.SiphonAll(choiceContext, Owner, this);
    }
}
