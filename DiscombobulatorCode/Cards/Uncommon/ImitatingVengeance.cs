using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Cards.Uncommon;

public class ImitatingVengeance() : DiscombobulatorCard(0,
    CardType.Attack, CardRarity.Uncommon,
    TargetType.AnyEnemy)
{
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    
    protected override IEnumerable<DynamicVar> CanonicalVars => [new DamageVar(6, ValueProp.Move)];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        if(play.Target == null || CombatState == null)
            return;

        var debuffAmounts = play.Target.Powers
            .Where(p => p.TypeForCurrentAmount == PowerType.Debuff)
            .Select((Func<PowerModel, (PowerModel, int)>) (p => ((PowerModel) p.ClonePreservingMutability(), p.Amount)))
            .ToDictionary();
    
        foreach (KeyValuePair<PowerModel, int> keyValuePair1 in debuffAmounts)
        {
            if (keyValuePair1.Key is ITemporaryPower temporaryPower)
            {
                var keyValuePair2 = debuffAmounts.FirstOrDefault((Func<KeyValuePair<PowerModel, int>, bool>) (p => p.Key.Id == temporaryPower.InternallyAppliedPower.Id));
                if (keyValuePair2.Key != null)
                    debuffAmounts[keyValuePair2.Key] += keyValuePair1.Value;
            }
        }
        
        await DamageCmd.Attack(DynamicVars.Damage.BaseValue)
            .FromCard(this, play).Targeting(play.Target)
            .WithHitFx("vfx/vfx_attack_slash")
            .Execute(choiceContext);
        
        foreach (Creature hittableEnemy in CombatState.HittableEnemies)
        {
          Creature enemy = hittableEnemy;
          if (enemy != play.Target)
          {
            foreach (KeyValuePair<PowerModel, int> keyValuePair in debuffAmounts)
            {
              if (keyValuePair.Value != 0)
              {
                var instanceForStacking = PowerCmd.FindExistingInstanceForStacking(keyValuePair.Key, enemy, keyValuePair.Key.Applier);
                if (instanceForStacking != null)
                {
                  await PowerCmd.ModifyAmount(choiceContext, instanceForStacking, keyValuePair.Value, keyValuePair.Key.Applier, this);
                }
                else
                  await PowerCmd.Apply(choiceContext, (PowerModel) keyValuePair.Key.ClonePreservingMutability(), enemy, keyValuePair.Value, keyValuePair.Key.Applier, this);
              }
            }
          }
        }
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Damage.UpgradeValueBy(2);
        AddKeyword(CardKeyword.Retain);
    }
}