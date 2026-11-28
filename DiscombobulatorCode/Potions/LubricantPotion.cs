using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Nodes;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.Powers;
using MegaCrit.Sts2.Core.Rooms;

namespace Discombobulator.DiscombobulatorCode.Potions;

public class LubricantPotion : DiscombobulatorPotion
{
    public override PotionRarity Rarity => PotionRarity.Common;

    public override PotionUsage Usage => PotionUsage.AnyTime;

    public override TargetType TargetType => !CombatManager.Instance.IsInProgress ? TargetType.Self : TargetType.AllEnemies;

    public override bool PassesCustomUsabilityCheck =>
        CombatManager.Instance.IsInProgress || Owner.RunState.CurrentRoom is not RestSiteRoom;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<WeakPower>(2)];

    public override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromPower<WeakPower>(),
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Slotted)
    ];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        if (CombatManager.Instance.IsInProgress)
        {
            if (Owner.Creature.CombatState == null)
                return;
            
            await PowerCmd.Apply<WeakPower>(
                choiceContext, 
                Owner.Creature.CombatState.Creatures.Where(c => !c.IsPet),
                DynamicVars.Weak.BaseValue, 
                Owner.Creature, 
                null);
        }
        else
        {
            await SlotRelicScreen.Choose(Owner);
        }
    }
}