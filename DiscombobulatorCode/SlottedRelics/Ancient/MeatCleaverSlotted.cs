using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Ancient;

public class MeatCleaverSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: int.MaxValue,
    currentCooldown: 0,
    relicId: ModelDb.GetId<MeatCleaver>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new MaxHpVar(3)];
    
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Eternal)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await RerollCmd.SelectAddRerollAndReroll(
            choiceContext,
            new CardSelectorPrefs(CardSelectorPrefsExtension.RerollAsPrompt(CardType.Attack, CardRarity.Rare), 1),
            RerollCmd.NotEternal,
            Owner,
            this,
            cardType: CardType.Attack,
            cardRarity: CardRarity.Rare);
        await CreatureCmd.GainMaxHp(Owner.Creature, Amount(DynamicVars.MaxHp));
    }
}
