using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.History;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;
using Discombobulator.DiscombobulatorCode.Audio;

namespace Discombobulator.DiscombobulatorCode.Cards.Rare;

public class Discombobulate() : DiscombobulatorCard(3,
    CardType.Attack, CardRarity.Rare,
    TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(0),
        new ExtraDamageVar(1),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) => PendingTransfer(card)),
        new TransferVar(4),
        new CalculationExtraVar(1),
        new CalculatedHitCountVar("CalculatedHits").WithMultiplier((c, _) => 
            SlottedRelicCatalog.SlottedIds(c.Owner).Count - c.DynamicVars.CalculationBase.BaseValue)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Transfer),
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Slotted)
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        if (play.Target == null || play.Player != Owner)
            return;

        await TransferCmd.TransferFromAll(
            this,
            PileType.Hand,
            TransferKind.Damage,
            choiceContext,
            play.Player,
            this,
            DynamicVars[TransferVar.Key].BaseValue);

        await DamageCmd
            .Attack(DynamicVars.CalculatedDamage)
            .WithHitCount((int)((CalculatedHitCountVar)DynamicVars["CalculatedHits"]).Calculate(play.Target))
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .WithSfxTier(SfxTier.Biggest)
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        DynamicVars[TransferVar.Key].UpgradeValueBy(2);
    }
    
    private static decimal PendingTransfer(CardModel card)
    {
        if (!CombatManager.Instance.IsInProgress || card.Owner.PlayerCombatState == null || card.Pile?.Type != PileType.Hand)
            return 0;

        return TransferCmd.PreviewFromAll(card, PileType.Hand, TransferKind.Damage, card.Owner, card,
            card.DynamicVars[TransferVar.Key].BaseValue);
    }
}
