using Discombobulator.DiscombobulatorCode.Cards;
using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Relics.Event;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Events;

public class CrazedTinkerer() : DiscombobulatorEvent("amalgamator")
{
    public override bool IsAllowed(IRunState runState) => runState.Players.Any(p => p.Deck.Cards.Any(c => TransferCmd.HasZeroAttackOrBlock(c) ||
        c is DiscombobulatorCard { GainsScrap: true }));
    
    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        new (this, DestroyThem, $"{Key}.pages.INITIAL.options.DESTROY_THEM",
            HoverTipFactory.FromRelic<TrashDisposal>()),
        new (this, ReinforceThem, $"{Key}.pages.INITIAL.options.REINFORCE_THEM",
            HoverTipFactory.FromRelic<ReinforcedBarrel>())
    ];

    private async Task DestroyThem()
    {
        if (Owner == null)
            return;

        await RelicCmd.Obtain(ModelDb.Relic<TrashDisposal>().ToMutable(), Owner);
        
        SetEventFinished(Page("DESTROY_THEM"));
    }

    private async Task ReinforceThem()
    {
        if (Owner == null)
            return;
        
        await RelicCmd.Obtain(ModelDb.Relic<ReinforcedBarrel>().ToMutable(), Owner);
        
        SetEventFinished(Page("REINFORCE_THEM"));
    }
}