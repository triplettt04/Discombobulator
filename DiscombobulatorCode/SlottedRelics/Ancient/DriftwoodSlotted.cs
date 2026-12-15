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

public class DriftwoodSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<Driftwood>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new RepeatVar(1)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(CardKeyword.Eternal)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        await RerollCmd.SelectAddRerollAndReroll(
            choiceContext,
            new CardSelectorPrefs(CardSelectorPrefsExtension.RerollAsPrompt(CardType.Skill, CardRarity.Uncommon), 1),
            RerollCmd.NotEternal,
            Owner,
            this,
            cardType: CardType.Skill,
            cardRarity: CardRarity.Uncommon);
    }

    protected override void OnUpgrade() => DynamicVars[MaxCooldownKey].UpgradeValueBy(-1);
}
