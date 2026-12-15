using BaseLib.Abstracts;
using BaseLib.Utils;
using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Potions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models.PotionPools;

namespace Discombobulator.DiscombobulatorCode.Potions.Shared;

[Pool(typeof(SharedPotionPool))]
public class BottledDicePotion : DiscombobulatorPotionBase
{
    public override PotionRarity Rarity => PotionRarity.Uncommon;

    public override PotionUsage Usage => PotionUsage.CombatOnly;

    public override TargetType TargetType => TargetType.AnyPlayer;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new CardsVar(1)];

    public override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Reroll),
        HoverTipFactory.FromKeyword(CardKeyword.Eternal)
    ];

    protected override async Task OnUse(PlayerChoiceContext choiceContext, Creature? target)
    {
        AssertValidForTargetedPotion(target);
        await RerollCmd.SelectAddRerollAndReroll(
            choiceContext,
            new CardSelectorPrefs(
                CardSelectorPrefsExtension.RerollAsPrompt(CardType.Attack, CardRarity.Rare), 
                DynamicVars.Cards.IntValue),
            RerollCmd.NotEternal,
            Owner,
            this,
            false,
            CardType.Attack,
            CardRarity.Rare);
    }
}