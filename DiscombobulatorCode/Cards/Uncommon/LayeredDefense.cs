using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Combat.History.Entries;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Cards.Uncommon;

public class LayeredDefense() : DiscombobulatorCard(1,
    CardType.Skill, CardRarity.Uncommon,
    TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(6),
        new CalculationExtraVar(1),
        new CalculatedBlockVar(ValueProp.Move).WithMultiplier(static (card, _) =>
            card.DynamicVars.CalculationBase.BaseValue *
            CombatManager.Instance.History.Entries.OfType<BlockGainedEntry>().Count(e =>
                e.HappenedThisTurn(card.CombatState) &&
                e.CardPlay != null &&
                e.CardPlay.Player == card.Owner &&
                e.Props.IsCardOrMonsterMove()))
    ];
    
    public override bool GainsBlock => true;

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        var block = DynamicVars.CalculatedBlock;
        await CreatureCmd.GainBlock(play.Player.Creature, block.Calculate(play.Player.Creature), block.Props, play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(2);
    }
}