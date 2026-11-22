using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Common;

public class HappyFlowerSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 2,
    currentCooldown: 0,
    relicId: ModelDb.GetId<HappyFlower>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnergyVar(1)];

    // Slotted: default upgrade (-1 cooldown). Relic: triggers every 2 turns instead of 3.
    public override void UpgradeRelic(RelicModel relic, int newLevel)
    {
        relic.DynamicVars["Turns"].UpgradeValueBy(-1);
        if (relic is HappyFlower flower)
            flower.TurnsSeen = Math.Min(flower.TurnsSeen, relic.DynamicVars["Turns"].IntValue - 1);
    }

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await PlayerCmd.GainEnergy(Amount(DynamicVars.Energy), Owner);
    }
}