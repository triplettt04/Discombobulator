using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class VitruvianMinionPower() : RelicIconPower<VitruvianMinion>
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;

    private CardModel? _triggeringCard;
    public static string Name => "VitruvianMinionPower";

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.Static(StaticHoverTip.Block)];

    private bool Applies(CardModel? cardSource) =>
        cardSource != null && cardSource.Owner == Owner.Player &&
        (_triggeringCard == null ? CanTrigger(cardSource) : cardSource == _triggeringCard);

    private static bool CanTrigger(CardModel card) => true;

    public override Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (_triggeringCard == null && cardPlay.Card.Owner == Owner.Player && CanTrigger(cardPlay.Card))
            _triggeringCard = cardPlay.Card;
        return Task.CompletedTask;
    }

    public override decimal ModifyDamageMultiplicative(
        Creature? target,
        decimal amount,
        ValueProp props,
        Creature? dealer,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (!props.IsPoweredAttack() || !Applies(cardSource))
            return 1;

        return 2;
    }

    public override decimal ModifyBlockMultiplicative(
        Creature target,
        decimal block,
        ValueProp props,
        CardModel? cardSource,
        CardPlay? cardPlay)
    {
        if (!props.IsCardOrMonsterMove() || !Applies(cardSource))
            return 1;

        return 2;
    }

    public override async Task AfterCardPlayed(PlayerChoiceContext choiceContext, CardPlay cardPlay)
    {
        if (cardPlay.Card != _triggeringCard)
            return;

        _triggeringCard = null;
        await PowerCmd.Decrement(this);
    }
}
