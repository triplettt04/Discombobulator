using BaseLib.Abstracts;
using BaseLib.Extensions;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Rooms;

namespace Discombobulator.DiscombobulatorCode.Commands;

public class RerollQueueSingleton() : CustomSingletonModel(HookType.Combat)
{
    public static List<CardModel> AddToDeck = new();
    public static List<CardModel> RemoveFromDeck = new();

    public override async Task AfterCombatEnd(CombatRoom room)
    {
        var toAdd = AddToDeck;
        var toRemove = RemoveFromDeck;
        AddToDeck = [];
        RemoveFromDeck = [];

        foreach (CardModel c in toAdd)
        {
            if (DeckVersion(c) is { } deckCard)
                await CardPileCmd.Add(deckCard, PileType.Deck);
        }
        foreach (CardModel c in toRemove)
            await CardPileCmd.RemoveFromDeck(c, false);
    }

    private static CardModel? DeckVersion(CardModel combatCard)
    {
        if (combatCard.Owner is not { RunState: { } runState } owner)
            return null;

        CardModel deckCard = runState.CreateCard(combatCard.CanonicalInstance, owner);
        int upgrades = combatCard.CurrentUpgradeLevel;
        if (upgrades > 0)
        {
            for (int i = 0; i < upgrades && deckCard.IsUpgradable; i++)
                deckCard.UpgradeInternal();
            deckCard.FinalizeUpgradeInternal();
        }

        if (combatCard.GetModifier<RerollModifier>() is { } source)
        {
            CardModifier.AddModifier<RerollModifier>(deckCard);
            deckCard.GetModifier<RerollModifier>()?.CopySettingsFrom(source, deckCard);
        }
        return deckCard;
    }
}