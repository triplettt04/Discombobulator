using Discombobulator.DiscombobulatorCode.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Cards.Rare;

public class Resonance() : DiscombobulatorCard(1,
    CardType.Skill, CardRarity.Rare,
    TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new CooldownVar(1, CooldownType.Max)];
    
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        if (!IsUpgraded)
            await SiphonCmd.Cooldown(
                DynamicVars[CooldownVar.Key].BaseValue,
                ((CooldownVar)DynamicVars[CooldownVar.Key]).Type,
                false,
                choiceContext,
                play.Player,
                this);
        else
            await SiphonCmd.CooldownAll(
                DynamicVars[CooldownVar.Key].BaseValue,
                ((CooldownVar)DynamicVars[CooldownVar.Key]).Type,
                play.Player);
    }
}