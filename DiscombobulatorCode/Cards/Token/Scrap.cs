using Discombobulator.DiscombobulatorCode.Relics.Event;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Cards.Token;

public class Scrap() : DiscombobulatorTokenCard(1,
    CardType.Attack,
    TargetType.AnyEnemy)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(0, ValueProp.Move), new BlockVar(0, ValueProp.Move)];

    public override bool GainsBlock => true;
    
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
        
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }

    protected override void OnUpgrade()
    {
        EnergyCost.UpgradeBy(-1);
    }
    
    public static async Task<IEnumerable<CardModel>> CreateInHand(
        Player owner,
        int count,
        ICombatState combatState,
        Player? creator = null)
    {
        if (count == 0)
            return Array.Empty<CardModel>();
        
        if (CombatManager.Instance.IsOverOrEnding)
            return Array.Empty<CardModel>();

        IEnumerable<CardModel> scraps = Create(owner, count, combatState);
            
        await CardPileCmd.AddGeneratedCardsToCombat(scraps, PileType.Hand, creator ?? owner);
        
        return scraps;
    }
    
    public static IEnumerable<Scrap> Create(Player owner, int amount, ICombatState combatState)
    {
        List<Scrap> scrapList = [];
        var total = GetAmount(owner, amount);
        
        for (var index = 0; index < total; ++index)
            scrapList.Add(combatState.CreateCard<Scrap>(owner));
        
        return scrapList;
    }

    private static int GetAmount(Player owner, int amount)
    {
        var relic = owner.GetRelic<TrashDisposal>();
        if(relic == null)
            return amount;
        
        relic.Flash();
        return Math.Max(amount - 1, 0);
    }
        
}