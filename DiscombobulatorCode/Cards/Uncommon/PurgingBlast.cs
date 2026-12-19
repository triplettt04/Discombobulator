using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Cards.Uncommon;

public class PurgingBlast() : DiscombobulatorCard(1,
    CardType.Attack, CardRarity.Uncommon,
    TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [
        new DamageVar(0, ValueProp.Move),
        new BlockVar(0, ValueProp.Move),
        new CardsVar(1)
    ];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Transfer)];

    public override bool GainsBlock => true;

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        if (play.Target == null)
            return;

        var pool = PileType.Draw.GetPile(Owner).Cards
            .Where(c => TransferCmd.CardDamage(c) > 0 || TransferCmd.CardBlock(c) > 0)
            .ToList();

        List<CardModel> picked = [];
        for (int i = 0; i < DynamicVars.Cards.IntValue && pool.Count > 0; i++)
        {
            var pick = Owner.RunState.Rng.CombatCardSelection.NextItem(pool);
            if (pick == null)
                break;
            pool.Remove(pick);
            picked.Add(pick);
        }

        await TransferCmd.TransferAllInto(
            this,
            picked,
            [TransferKind.Damage, TransferKind.Block],
            choiceContext,
            Owner,
            this);

        foreach (var card in picked)
            await CardCmd.Exhaust(choiceContext, card);

        await DamageCmd
            .Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play)
            .Targeting(play.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);

        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Cards.UpgradeValueBy(1);
    }
}
