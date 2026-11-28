using BaseLib.Extensions;
using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class LockedAndLoadedPower() : DiscombobulatorPower
{
    public static string Name => "LockedAndLoadedPower";
    
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Reroll)];

    private HashSet<CardModel> _reduced = [];

    protected override void DeepCloneFields()
    {
        base.DeepCloneFields();
        _reduced = [];
    }

    public override bool TryModifyEnergyCostInCombat(
        CardModel card,
        Decimal originalCost,
        out Decimal modifiedCost)
    {
        modifiedCost = originalCost;
        if (card.Owner.Creature != Owner ||
            card.GetModifier<RerollModifier>() == null ||
            originalCost <= 0 ||
            card.Pile?.Type is not (PileType.Hand or PileType.Play))
        {
            _reduced.Remove(card);
            return false;
        }

        modifiedCost = originalCost - 1;
        _reduced.Add(card);
        return true;
    }

    public override async Task BeforeCardPlayed(CardPlay cardPlay)
    {
        if (!cardPlay.IsFirstInSeries || !_reduced.Remove(cardPlay.Card))
            return;

        await PowerCmd.Decrement(this);
    }
}