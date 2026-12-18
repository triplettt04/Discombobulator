using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class MusicBoxPower() : RelicIconPower<MusicBox>
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;
    
    public static string Name => "MusicBoxPower";

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Ethereal)];

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card.Owner != Owner.Player || cardPlay.Card.Type != CardType.Attack)
            return;
        
        var cardClone = cardPlay.Card.CreateClone();
        cardClone.AddKeyword(CardKeyword.Ethereal);
        cardClone.SetToFreeThisTurn();
        await CardPileCmd.AddGeneratedCardToCombat(cardClone, PileType.Hand, cardPlay.Player);
        await PowerCmd.Decrement(this);
    }
}