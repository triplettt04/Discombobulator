using Discombobulator.DiscombobulatorCode.Cards;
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
        new CalculationExtraVar(6),
        new CalculatedBlockVar(ValueProp.Move).WithMultiplier((card, target) => 
            CombatManager.Instance.History.Entries.OfType<BlockGainedEntry>().Count(
                (Func<BlockGainedEntry, bool>) (e => 
                    e.HappenedThisTurn(CombatState) && 
                    e.CardPlay != null && 
                    e.CardPlay.Player == Owner && 
                    e.Props.IsCardOrMonsterMove())))
    ];
    
    public override bool GainsBlock => true;

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        await CreatureCmd.GainBlock(play.Player.Creature, DynamicVars.CalculatedBlock.BaseValue, ValueProp.Move, play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.CalculationBase.UpgradeValueBy(2);
        DynamicVars.CalculationExtra.UpgradeValueBy(2);
    }
}