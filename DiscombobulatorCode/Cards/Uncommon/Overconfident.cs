using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Powers;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Cards;

namespace Discombobulator.DiscombobulatorCode.Cards.Uncommon;

public class Overconfident() : DiscombobulatorCard(1,
    CardType.Skill, CardRarity.Uncommon,
    TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new SiphonVar(0), 
        new PowerVar<HerbPower>(2)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DiscombobulatorKeywords.Siphon];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Slotted),
        HoverTipFactory.FromPower<HerbPower>()
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        await SiphonCmd.SiphonAll(choiceContext, Owner, this);

        await PowerCmd.Apply<HerbPower>(
            choiceContext,
            CombatState?.HittableEnemies,
            DynamicVars[HerbPower.Name].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[HerbPower.Name].UpgradeValueBy(-1);
    }
}