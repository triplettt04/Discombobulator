using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.History;
using Discombobulator.DiscombobulatorCode.Hooks;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;

namespace Discombobulator.DiscombobulatorCode.Relics.Rare;

public class Counterweight() : DiscombobulatorRelic, IModifyTransferBonus, IAfterTransferred
{
    public override RelicRarity Rarity => RelicRarity.Rare;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new TransferVar(2)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Transfer)];

    private int? _firstBatch;

    private IEnumerable<TransferredEntry> TransfersThisTurn() =>
        ModCombatHistory.Transfers(Owner)
            .Where(e => e.Kind != TransferKind.Energy && e.HappenedThisTurn(Owner.Creature.CombatState));

    private bool CanBoost =>
        !TransfersThisTurn().Any() || (_firstBatch != null && _firstBatch == TransferCmd.FromAllBatch.Current);

    public decimal ModifyTransferBonus(Player player, TransferKind kind, decimal bonus) =>
        player != Owner || kind == TransferKind.Energy || !CanBoost
            ? bonus
            : bonus + DynamicVars[TransferVar.Key].BaseValue;

    public Task AfterTransferred(PlayerChoiceContext choiceContext, TransferredEntry transfer)
    {
        if (transfer.Player == Owner && TransfersThisTurn().FirstOrDefault() == transfer)
        {
            _firstBatch = TransferCmd.FromAllBatch.Current;
            Flash();
        }
        return Task.CompletedTask;
    }
}