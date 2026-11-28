using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.History;
using Discombobulator.DiscombobulatorCode.Hooks;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace Discombobulator.DiscombobulatorCode.Relics.Shop;

public class Flywheel() : DiscombobulatorRelic, IAfterTransferred
{
    public override RelicRarity Rarity => RelicRarity.Shop;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Transfer),
        HoverTipFactory.FromKeyword(CardKeyword.Retain)
    ];

    public Task AfterTransferred(PlayerChoiceContext choiceContext, TransferredEntry transfer)
    {
        if (transfer.Player != Owner)
            return Task.CompletedTask;

        var receivers = transfer.Receivers.Where(c => c.Pile?.Type == PileType.Hand && !c.ShouldRetainThisTurn).ToList();
        if (receivers.Count == 0)
            return Task.CompletedTask;

        Flash();
        foreach (var card in receivers)
            CardCmd.ApplySingleTurnRetain(card);
        return Task.CompletedTask;
    }
}