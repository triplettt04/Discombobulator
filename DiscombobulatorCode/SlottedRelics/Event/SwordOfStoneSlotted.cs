using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Event;

public class SwordOfStoneSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 0,
    currentCooldown: 0,
    relicId: ModelDb.GetId<SwordOfStone>()
)
{
    private const string _siphons = "Siphons";
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new PowerVar<StrengthPower>(3),
        new DynamicVar(_siphons, 2)
    ];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        DynamicVars[MaxCooldownKey].BaseValue++;
        
        if(DynamicVars[MaxCooldownKey].BaseValue >= Amount(DynamicVars[_siphons]))
        {
            await PowerCmd.Apply<StrengthPower>(
                choiceContext,
                Owner.Creature,
                Amount(DynamicVars.Strength),
                Owner.Creature,
                null);
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Strength.UpgradeValueBy(2);
    }
}
