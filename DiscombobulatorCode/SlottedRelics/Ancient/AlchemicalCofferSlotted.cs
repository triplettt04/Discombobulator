using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Factories;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class AlchemicalCofferSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 4,
    currentCooldown: 0,
    relicId: ModelDb.GetId<AlchemicalCoffer>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PotionsVar(2)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        for (int i = 0; i < Amount(DynamicVars.Potions()); i++)
        {
            var potion = PotionFactory.CreateRandomPotionInCombat(Owner, Owner.RunState.Rng.CombatPotionGeneration).ToMutable();
            await PotionCmd.TryToProcure(potion, Owner);
        }
    }
}
