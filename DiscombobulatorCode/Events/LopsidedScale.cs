using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Vars;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Events;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;

namespace Discombobulator.DiscombobulatorCode.Events;

public sealed class LopsidedScale() : DiscombobulatorEvent("tinker_time")
{
    private const string TransferKey = TransferVar.Key;
    private const string GoldKey = GoldVar.defaultName;
    private const int ReceiverNum = 2;

    protected override IEnumerable<DynamicVar> CanonicalVars =>
    [
        new DynamicVar(TransferKey, 3),
        new DynamicVar(GoldKey, 60)
    ];

    private decimal TransferAmount => DynamicVars[TransferKey].BaseValue;

    private List<CardModel> Receivers(TransferKind kind) =>
        Player.Deck.Cards
            .Where(c => TransferCmd.CanTransfer(c, kind) && TransferCmd.ReceivingVarName(c, kind) != null)
            .ToList();

    private static decimal BaseValue(CardModel card, TransferKind kind) =>
        kind == TransferKind.Damage ? TransferCmd.CardDamage(card) : TransferCmd.CardBlock(card);

    private bool CanTransfer(TransferKind kind) => Receivers(kind) is { Count: >= 2 } receivers && receivers.Any(c => BaseValue(c, kind) > 0);

    protected override IReadOnlyList<EventOption> GenerateInitialOptions() =>
    [
        CanTransfer(TransferKind.Damage)
            ? new EventOption(this, () => Transfer(TransferKind.Damage), Options + "TIP_THE_SCALE")
            : new EventOption(this, null, Options + "TIP_THE_SCALE_LOCKED"),
        CanTransfer(TransferKind.Block)
            ? new EventOption(this, () => Transfer(TransferKind.Block), Options + "BALANCE_IT")
            : new EventOption(this, null, Options + "BALANCE_IT_LOCKED"),
        new EventOption(this, SmashIt, Options + "SMASH_IT")
    ];

    private async Task Transfer(TransferKind kind)
    {
        string kindKey = kind == TransferKind.Damage ? "DAMAGE" : "BLOCK";
        var receivers = Receivers(kind).ToHashSet();
        var givers = receivers.Where(c => BaseValue(c, kind) > 0).ToHashSet();

        var giver = (await CardSelectCmd.FromDeckGeneric(Player,
            new CardSelectorPrefs(Prompt($"TO_SCALE_TAKE_{kindKey}"), 1),
            givers.Contains)).FirstOrDefault();
        var receiverCards = giver == null ? null : await CardSelectCmd.FromDeckGeneric(Player,
            new CardSelectorPrefs(Prompt($"TO_SCALE_GIVE_{kindKey}"), ReceiverNum),
            c => c != giver && receivers.Contains(c));

        if (giver == null || receiverCards == null)
        {
            SetEventState(InitialDescription, GenerateInitialOptions());
            return;
        }

        
        decimal moved = Math.Min(TransferAmount, BaseValue(giver, kind));
        PermanentTransferModifier.Add(giver, kind, -moved);
        
        string kindLabel = kind == TransferKind.Damage ? "damage" : "block";
        TallyPick($"give_{kindLabel}", giver.Id);

        List<CardModel> previewCards = [giver];

        foreach (var receiverCard in receiverCards)
        {
            PermanentTransferModifier.Add(receiverCard, kind, moved);
            TallyPick($"receive_{kindLabel}", receiverCard.Id);
            previewCards.Add(receiverCard);
        }
            
        CardCmd.Preview(previewCards, 2f, CardPreviewStyle.EventLayout);

        var description = Page(kind == TransferKind.Damage ? "TIP_THE_SCALE" : "BALANCE_IT");
        description.Add("Giver", giver.Title);
        description.Add("Moved", moved);
        SetEventFinished(description);
    }

    private async Task SmashIt()
    {
        await PlayerCmd.GainGold(DynamicVars[GoldKey].BaseValue, Player);
        var description = Page("SMASH_IT");
        description.Add(GoldKey, DynamicVars[GoldKey].BaseValue);
        SetEventFinished(description);
    }

    private LocString Prompt(string key)
    {
        var prompt = new LocString("card_selection", key);
        prompt.Add(TransferKey, TransferAmount);
        prompt.Add("ReceiverNum", ReceiverNum);
        return prompt;
    }
}