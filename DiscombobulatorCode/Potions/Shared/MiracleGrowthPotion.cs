using BaseLib.Abstracts;
using BaseLib.Utils;
using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.PotionPools;

namespace Discombobulator.DiscombobulatorCode.Potions.Shared;

[Pool(typeof(SharedPotionPool))]
public class MiracleGrowthPotion : DiscombobulatorPotionBase
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;

    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => TargetType.AnyPlayer;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<HerbPower>(4)];

    public override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<HerbPower>()];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        AssertValidForTargetedPotion(target);
        await HerbPower.Give(
            choiceContext, 
            target, 
            DynamicVars[HerbPower.Name].BaseValue, 
            Owner.Creature, 
            null, this);
        
        var mushroom = target.GetPower<HerbPower>();
        if (mushroom == null)
            return;

        await mushroom.Trigger(choiceContext, source: this);
    }
}