using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Cards.Token;

public class Pebble() : DiscombobulatorTokenCard(0,
    CardType.Attack,
    TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];
    
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];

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
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(3);
    }
    
    public static async Task<IEnumerable<CardModel>> CreateInHand(
        Player owner,
        int count,
        ICombatState combatState,
        Player? creator = null,
        bool upgraded = false)
    {
        if (count == 0)
            return Array.Empty<CardModel>();

        if (CombatManager.Instance.IsOverOrEnding)
            return Array.Empty<CardModel>();

        IEnumerable<CardModel> pebbles = Create(owner, count, combatState);
        if (upgraded)
            foreach (var pebble in pebbles)
                CardCmd.Upgrade(pebble);

        await CardPileCmd.AddGeneratedCardsToCombat(pebbles, PileType.Hand, creator ?? owner);
        
        return pebbles;
    }
    
    public static IEnumerable<Pebble> Create(Player owner, int amount, ICombatState combatState)
    {
        List<Pebble> pebbleList = new List<Pebble>();
        for (int index = 0; index < amount; ++index)
            pebbleList.Add(combatState.CreateCard<Pebble>(owner));
        return pebbleList;
    }
}