using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.Relics.Uncommon;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Custom.Uncommon;

public class ExpansionModuleSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<ExpansionModule>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CooldownVar(2)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await SiphonCmd.Cooldown(1, CooldownType.Current, true, choiceContext, Owner, this);
    }
}