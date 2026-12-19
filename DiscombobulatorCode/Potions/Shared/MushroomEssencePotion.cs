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
public class MushroomEssencePotion : DiscombobulatorPotionBase
{
    public override PotionRarity Rarity => PotionRarity.Common;

    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => TargetType.AnyEnemy;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<MushroomPower>(4)];

    public override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromPower<MushroomPower>()];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        AssertValidForTargetedPotion(target);
        await MushroomPower.Give(
            choiceContext, 
            target, 
            DynamicVars[MushroomPower.Name].BaseValue, 
            Owner.Creature, 
            null, this);
        
        var mushroom = target.GetPower<MushroomPower>();
        if (mushroom == null)
            return;

        await mushroom.Trigger(choiceContext, source: this);
    }
}