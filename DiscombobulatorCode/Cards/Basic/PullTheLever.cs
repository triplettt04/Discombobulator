using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Cards.Basic;

public class PullTheLever() : DiscombobulatorCard(1,
    CardType.Attack, CardRarity.Basic,
    TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DamageVar(4, ValueProp.Move),
        new SiphonVar(1)];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [DiscombobulatorKeywords.Siphon];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        if (play.Target == null)
            return;

        await DamageCmd
            .Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
        
        await SiphonCmd.Siphon(
            DynamicVars[SiphonVar.Key].BaseValue,
            choiceContext,
            play.Player,
            this
        );
    }

    protected override void OnUpgrade()
    {
        DynamicVars[SiphonVar.Key].UpgradeValueBy(1);
    }
}