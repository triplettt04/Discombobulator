using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class PaelsGrowthSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 1,
    currentCooldown: 0,
    relicId: ModelDb.GetId<PaelsGrowth>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DynamicVar("Copies", 1)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var clones = new[] { PileType.Draw, PileType.Hand, PileType.Discard, PileType.Exhaust }
            .SelectMany(p => p.GetPile(Owner).Cards)
            .Where(c => c.Enchantment is Clone)
            .ToList();
        if (clones.Count == 0)
            return;
        for (int i = 0; i < Amount(DynamicVars["Copies"]); i++)
            await CardPileCmd.AddGeneratedCardsToCombat(clones.Select(c => c.CreateClone()).ToList(), PileType.Discard, Owner);
    }
}
