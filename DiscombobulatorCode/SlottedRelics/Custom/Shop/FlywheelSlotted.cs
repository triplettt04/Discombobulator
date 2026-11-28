using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.Relics.Shop;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics.Custom.Shop;

public class FlywheelSlotted() : DiscombobulatorSlottedRelic(
    maxCooldown: 3,
    currentCooldown: 0,
    relicId: ModelDb.GetId<Flywheel>()
)
{
    public override async Task Passive(PlayerChoiceContext choiceContext, Creature? target)
    {
        var receiver = (await TransferCmd.SelectFromHand(choiceContext, Owner,
            new CardSelectorPrefs(CardSelectorPrefsExtension.TransferDamageSelectionPrompt(transferAll: true), 1),
            TransferCmd.CanTransferFilter(TransferKind.Damage), this)).FirstOrDefault();
        if (receiver == null)
            return;

        await TransferCmd.TransferAllFromAll(receiver, PileType.Hand, TransferKind.Damage, choiceContext, Owner, this);
    }
}