using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Rare;

public class MoltenEggSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 0,
    currentCooldown: 0,
    relicId: ModelDb.GetId<MoltenEgg>()
)
{
    public override Task Passive(
        PlayerChoiceContext choiceContext,
        Creature? target)
    {
        if (IsUpgraded)
        {
            UpgradeRandomInHandPermanently(c => c.Type == CardType.Attack);
            return Task.CompletedTask;
        }

        foreach (var card in PileType.Hand.GetPile(Owner).Cards.Where(c => c.IsUpgradable))
            CardCmd.Upgrade(card);
        
        return Task.CompletedTask;
    }

    protected override void OnUpgrade() => DynamicVars[MaxCooldownKey].UpgradeValueBy(int.MaxValue);
}
