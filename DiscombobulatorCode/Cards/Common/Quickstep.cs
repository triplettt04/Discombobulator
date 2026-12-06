using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Cards.Common;

public class Quickstep() : DiscombobulatorCard(1,
    CardType.Skill, CardRarity.Common,
    TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CooldownVar(2),
        new SiphonVar(1)
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DiscombobulatorKeywords.Siphon, DiscombobulatorKeywords.Cooldown];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Slotted)];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        using var chain = SiphonCmd.BeginChain(play.Player);

        await SiphonCmd.Cooldown(
            DynamicVars[CooldownVar.Key].BaseValue,
            ((CooldownVar)DynamicVars[CooldownVar.Key]).Type,
            false,
            choiceContext,
            play.Player,
            this);

        await SiphonCmd.Siphon(
            DynamicVars[SiphonVar.Key].BaseValue,
            choiceContext,
            play.Player,
            this);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[CooldownVar.Key].UpgradeValueBy(1);
    }
}