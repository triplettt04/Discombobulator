using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Enchantments;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Shop;

public class PunchDaggerSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 5,
    currentCooldown: 0,
    relicId: ModelDb.GetId<PunchDagger>()
)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new EnchantmentVar<Momentum>(5)];

    public override async Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        var momentum = ModelDb.Enchantment<Momentum>();
        var card = (await CardSelectCmd.FromHand(
            choiceContext,
            Owner,
            new CardSelectorPrefs(CardSelectorPrefs.EnchantSelectionPrompt, 1),
            c => c.Type == CardType.Attack && momentum.CanEnchant(c),
            this))
            .FirstOrDefault();
        if (card != null)
            CardCmd.Enchant(momentum.ToMutable(), card, Amount(DynamicVars.Enchantment<Momentum>()));
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Enchantment<Momentum>().UpgradeValueBy(3);
    }
}
