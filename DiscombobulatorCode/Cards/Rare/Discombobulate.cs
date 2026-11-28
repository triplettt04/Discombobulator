using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.History;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Cards.Rare;

public class Discombobulate() : DiscombobulatorCard(3,
    CardType.Attack, CardRarity.Rare,
    TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new CalculationBaseVar(0),
        new ExtraDamageVar(1),
        new CalculatedDamageVar(ValueProp.Move).WithMultiplier((card, _) =>
        {
            decimal baseDamage = card.DynamicVars.CalculationBase.BaseValue;
            return (baseDamage + PendingTransfer(card)) * RerollCount(card) - baseDamage;
        })
    ];

    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Transfer),
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Reroll)
    ];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        if (play.Target == null)
            return;

        await TransferCmd.TransferAllFromAll(
            this,
            PileType.Hand,
            TransferKind.Damage,
            choiceContext,
            play.Player,
            this);

        await DamageCmd
            .Attack(DynamicVars.CalculatedDamage)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }

    private static bool InCombat(CardModel card) =>
        CombatManager.Instance.IsInProgress && card.CombatState != null;
    
    private static int RerollCount(CardModel card) =>
        InCombat(card) ? ModCombatHistory.Rerolls(card.Owner).Count() : 0;
    
    private static decimal PendingTransfer(CardModel card)
    {
        if (!InCombat(card) || card.Pile?.Type != PileType.Hand)
            return 0;

        return PileType.Hand.GetPile(card.Owner).Cards
            .Where(c => c != card && c.Type == CardType.Attack)
            .Sum(c => TransferCmd.ComputeTransfer(
                c, TransferCmd.CardDamage(c), TransferKind.Damage, card.Owner, card)?.Added ?? 0);
    }
}
