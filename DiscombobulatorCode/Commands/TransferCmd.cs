using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Nodes;
using Discombobulator.DiscombobulatorCode.History;
using Discombobulator.DiscombobulatorCode.Hooks;
using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.Cards;
using MegaCrit.Sts2.Core.Nodes.Cards.Holders;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;

namespace Discombobulator.DiscombobulatorCode.Commands;

public class TransferCmd
{
    /// <param name="Bonuses">What added to <paramref name="Added"/> beyond what was removed (Overcharge, Counterweight), and how much each.</param>
    public readonly record struct TransferAmounts(string VarName, decimal Removed, decimal Added,
        IReadOnlyList<(AbstractModel Model, decimal Change)> Bonuses);
    
    public static bool CanTransferDamage(CardModel cardModel) => cardModel.Type == CardType.Attack;
    public static bool CanTransferBlock(CardModel cardModel) => cardModel.GainsBlock;
    public static bool CanTransferEnergy(CardModel cardModel) =>
        !cardModel.Keywords.Contains(CardKeyword.Unplayable) && !cardModel.EnergyCost.CostsX;

    public static bool CanTransfer(CardModel cardModel, TransferKind kind) => kind switch
    {
        TransferKind.Damage => CanTransferDamage(cardModel),
        TransferKind.Block => CanTransferBlock(cardModel),
        TransferKind.Energy => CanTransferEnergy(cardModel),
        _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, null)
    };

    public static Func<CardModel, bool> CanTransferFilter(TransferKind kind) => card => CanTransfer(card, kind);

    /// <summary> The most a Transfer also gives to ALL eligible cards in Hand (Distribution); 0 without it. </summary>
    public static decimal DistributionAmount(Player player) => player.Creature.GetPower<DistributionPower>()?.Amount ?? 0;

    /// <summary>
    /// The cards Distribution also gives to: every eligible card in the player's Hand other than the giver and the
    /// Transfer's own targets (those already get the full amount).
    /// </summary>
    public static List<CardModel> DistributionTargets(CardModel giver, IEnumerable<CardModel> targets, TransferKind kind, Player player)
    {
        var excluded = targets.ToHashSet();
        List<CardModel> cards = [];
        if (player.PlayerCombatState == null)
            return cards;
        foreach (var card in PileType.Hand.GetPile(player).Cards)
        {
            if (card != giver && !excluded.Contains(card) && CanTransfer(card, kind) && ReceivingVarName(card, kind) != null)
                cards.Add(card);
        }
        return cards;
    }

    public static decimal DistributionAdded(TransferAmounts transfer, decimal distribution) =>
        Math.Min(transfer.Removed, distribution) + (transfer.Added - transfer.Removed);

    public static bool HasZeroAttackOrBlock(CardModel card) => HasZeroAttack(card) || HasZeroBlock(card);
    public static bool HasZeroAttack(CardModel card) => card.Type == CardType.Attack && HasZeroValue(card, TransferKind.Damage);
    public static bool HasZeroBlock(CardModel card) => card.GainsBlock && HasZeroValue(card, TransferKind.Block);
    
    private static bool HasZeroValue(CardModel card, TransferKind kind) =>
        ReceivingVarName(card, kind) != null && StoredValue(card, kind) == 0;

    public static decimal TransferBonus(Player player, TransferKind kind) => TransferBonus(player, kind, out _);

    /// <param name="sources">Overcharge, then each hook listener that changed the bonus, with how much each added.</param>
    public static decimal TransferBonus(Player player, TransferKind kind, out List<(AbstractModel Model, decimal Change)> sources)
    {
        var overcharge = player.Creature.GetPower<OverchargePower>();
        decimal bonus = DiscombobulatorHooks.ModifyTransferBonus(player, kind, overcharge?.Amount ?? 0, out sources);
        if (overcharge is { Amount: not 0 })
            sources.Insert(0, (overcharge, overcharge.Amount));
        return bonus;
    }
    
    public static string? ReceivingVarName(CardModel card, TransferKind kind) => VarNames(card, kind).FirstOrDefault();
    
    public static IEnumerable<CardModel> GetZeroAttackOrBlockCards(Player owner) => owner.PlayerCombatState == null ? 
        [] : owner.PlayerCombatState.AllCards.Where(c => c.Pile?.Type != PileType.Exhaust && HasZeroAttackOrBlock(c));

    public static Decimal CardDamage(CardModel card) => StoredValue(card, TransferKind.Damage);

    public static Decimal CardBlock(CardModel card) => StoredValue(card, TransferKind.Block);

    private static decimal StoredValue(CardModel card, TransferKind kind) =>
        ReceivingVarName(card, kind) is { } name ? card.DynamicVars[name].BaseValue : 0;

    public static List<string> VarNames(CardModel card, TransferKind? kind = null)
    {
        List<string> varNames = [];

        if (kind is null or TransferKind.Block)
        {
            if (card.DynamicVars.ContainsKey(BlockVar.defaultName))
                varNames.Add(BlockVar.defaultName);
            else if (UsesCalculationBase(card, TransferKind.Block))
                varNames.Add(CalculationBaseVar.defaultName);
        }

        if (kind is null or TransferKind.Damage)
        {
            if (card.DynamicVars.ContainsKey(DamageVar.defaultName))
                varNames.Add(DamageVar.defaultName);
            else if (UsesCalculationBase(card, TransferKind.Damage) && !varNames.Contains(CalculationBaseVar.defaultName))
                varNames.Add(CalculationBaseVar.defaultName);
        }

        return varNames;
    }

    private static bool UsesCalculationBase(CardModel card, TransferKind kind) =>
        CalculatedVarFor(card, kind) != null && card.DynamicVars.ContainsKey(CalculationBaseVar.defaultName);

    public static CalculatedVar? CalculatedVarFor(CardModel card, TransferKind kind)
    {
        var name = kind == TransferKind.Block ? CalculatedBlockVar.defaultName : CalculatedDamageVar.defaultName;
        return card.DynamicVars.TryGetValue(name, out var value) ? value as CalculatedVar : null;
    }

    public static DynamicVar? DisplayVar(CardModel card, TransferKind kind)
    {
        if (ReceivingVarName(card, kind) is not { } name)
            return null;
        return name == CalculationBaseVar.defaultName
            ? CalculatedVarFor(card, kind)
            : card.DynamicVars[name];
    }
    
    public static void SyncCalculated(CardModel card, TransferKind kind, bool highlight = false)
    {
        if (ReceivingVarName(card, kind) != CalculationBaseVar.defaultName || CalculatedVarFor(card, kind) is not { } calculated)
            return;

        if (highlight)
            calculated.RecalculateForUpgradeOrEnchant();
        else
            calculated.BaseValue = card.DynamicVars.CalculationBase.BaseValue;
    }

    public static TransferAmounts? ComputeTransfer(
        CardModel giver,
        decimal transferAmount,
        TransferKind kind,
        Player player,
        AbstractModel source,
        bool transferAll = false)
    {
        var varName = VarNames(giver, kind).FirstOrDefault();
        if (varName == null)
            return null;

        var baseValue = giver.DynamicVars[varName].BaseValue;
        var removed = transferAll ? baseValue
            : player.Creature.HasPower<LoneSharkPower>() ? transferAmount
            : Math.Min(baseValue, transferAmount);

        // The bonus' sources are read now: once the Transfer is in the combat history, "first Transfer" effects no longer apply
        decimal bonus = TransferBonus(player, kind, out var bonuses);
        return new TransferAmounts(varName, removed, removed + bonus, bonuses);
    }
    
    public static async Task Transfer(
        CardModel? giver,
        decimal transferAmount,
        TransferKind kind,
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source,
        bool allTargets = false,
        CardModel? targetCard = null,
        bool transferAll = false
    )
    {
        var cards = await GetTargets(giver, transferAmount, kind, choiceContext, player, source, allTargets, targetCard, transferAll);
        IEnumerable<CardModel> targets;
        
        if (cards.Count() == 0)
            return;
        
        if (giver == null)
        {
            giver = cards.First();
            targets = cards.Skip(1).ToList();
        }
        else
        {
            targets = cards;
        }

        if (!targets.Any())
            return;

        await TransferToTargets(giver, targets, transferAmount, kind, choiceContext, player, source, transferAll);
    }

    public static readonly EffectBatch FromAllBatch = new();

    private static int? _animatedBatch;

    public static async Task TransferFromAll(
        CardModel receiver,
        PileType pileType,
        TransferKind kind,
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source,
        decimal? amount = null)
    {
        using var batch = FromAllBatch.Begin();
        foreach (var giver in FromAllGivers(receiver, pileType, kind, player))
        {
            await TransferToTargets(
                giver,
                [receiver],
                amount ?? StoredValue(giver, kind),
                kind,
                choiceContext,
                player,
                source);
        }
    }
    
    private static List<CardModel> FromAllGivers(CardModel receiver, PileType pileType, TransferKind kind, Player player) =>
        player.PlayerCombatState == null ? [] : player.PlayerCombatState.AllCards
            .Where(c => c != receiver && c.Pile?.Type == pileType &&
                        (kind == TransferKind.Block ? c.GainsBlock : c.Type == CardType.Attack))
            .ToList();

    /// <summary>
    /// What <see cref="TransferFromAll"/> would add to <paramref name="receiver"/> right now. The givers are run in order,
    /// since Distribution gives each giver a share of the others' Transfers and can raise what a later giver has to give.
    /// </summary>
    public static decimal PreviewFromAll(CardModel receiver, PileType pileType, TransferKind kind, Player player,
        AbstractModel source, decimal? amount = null)
    {
        var givers = FromAllGivers(receiver, pileType, kind, player);
        var values = givers.ToDictionary(g => g, g => StoredValue(g, kind));
        bool loneShark = player.Creature.HasPower<LoneSharkPower>();
        decimal distribution = DistributionAmount(player);
        decimal bonus = TransferBonus(player, kind);
        decimal total = 0;

        foreach (var giver in givers)
        {
            if (ReceivingVarName(giver, kind) == null)
                continue;

            var toGive = amount ?? values[giver];
            var removed = loneShark ? toGive : Math.Min(values[giver], toGive);
            values[giver] = Math.Max(0, values[giver] - removed);
            total += removed + bonus;

            if (distribution <= 0)
                continue;
            var spread = Math.Min(removed, distribution) + bonus;
            foreach (var other in givers)
            {
                if (other != giver && other.Pile?.Type == PileType.Hand && CanTransfer(other, kind)
                    && ReceivingVarName(other, kind) != null)
                    values[other] += spread;
            }
        }

        return total;
    }

    public static async Task TransferAllInto(
        CardModel receiver,
        IEnumerable<CardModel> givers,
        IReadOnlyList<TransferKind> kinds,
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source)
    {
        var giverList = givers.Where(g => g != receiver).ToList();
        if (giverList.Count == 0)
            return;

        using var batch = FromAllBatch.Begin();
        foreach (var giver in giverList)
        {
            foreach (var kind in kinds)
            {
                if (StoredValue(giver, kind) <= 0)
                    continue;

                await TransferToTargets(giver, [receiver], 0, kind, choiceContext, player, source, transferAll: true);
            }
        }
    }

    public static async Task TransferToTargets(
        CardModel giver,
        IEnumerable<CardModel> targets,
        decimal transferAmount,
        TransferKind kind,
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source,
        bool transferAll = false
    )
    {
        if (ComputeTransfer(giver, transferAmount, kind, player, source, transferAll) is not { } transfer)
            return;

        if (FromAllBatch.Current == null || FromAllBatch.Current != _animatedBatch)
        {
            _animatedBatch = FromAllBatch.Current;
            await ContraptionAnim.Play(player, ContraptionAnim.Transfer, 0.15f);
        }

        var giverValue = giver.DynamicVars[transfer.VarName];
        giverValue.BaseValue = Math.Max(0, giverValue.BaseValue - transfer.Removed);
        SyncCalculated(giver, kind);

        var targetList = targets.ToList();
        var receivers = GiveTo(targetList, transfer.Added, kind);

        // Distribution: every other eligible card in Hand (not the giver) also gets the amount, capped at Distribution's
        List<CardModel> spreadReceivers = [];
        decimal spreadAdded = 0;
        if (DistributionAmount(player) is > 0 and var distribution)
        {
            spreadAdded = DistributionAdded(transfer, distribution);
            spreadReceivers = GiveTo(DistributionTargets(giver, targetList, kind, player), spreadAdded, kind);
        }

        if (transfer.Bonuses.Count > 0)
        {
            int bonusReceivers = (transfer.Added != 0 ? receivers.Count : 0) + (spreadAdded != 0 ? spreadReceivers.Count : 0);
            if (bonusReceivers > 0)
                foreach (var (model, change) in transfer.Bonuses)
                    Analytics.ModAnalytics.TransferBonus(player, kind, model, change * bonusReceivers);
        }

        await RecordTransfer(kind, giver, receivers, transfer.Removed, transfer.Added, choiceContext, player, source,
            spreadReceivers, spreadAdded);
    }

    /// <summary> Adds <paramref name="added"/> to each card that can receive it, and returns those cards. </summary>
    private static List<CardModel> GiveTo(IEnumerable<CardModel> cards, decimal added, TransferKind kind)
    {
        List<CardModel> receivers = [];
        foreach (CardModel card in cards)
        {
            var name = ReceivingVarName(card, kind);
            if (name == null)
                continue;
            card.DynamicVars[name].BaseValue += added;
            SyncCalculated(card, kind);
            receivers.Add(card);
        }

        if (added != 0)
        {
            RefreshOnTable(receivers);
            FlashInHand(receivers);
        }

        return receivers;
    }
    
    /// <summary>
    /// Redraws the cards' on-screen nodes so new values show right away, including a card in the play area
    /// (e.g. the card being played receiving a transfer), which <see cref="FlashInHand"/> doesn't reach.
    /// </summary>
    public static void RefreshOnTable(IEnumerable<CardModel> cards)
    {
        foreach (var card in cards)
        {
            if (card.Pile is { } pile)
                NCard.FindOnTable(card)?.UpdateVisuals(pile.Type, CardPreviewMode.Normal);
        }
    }

    public static void FlashInHand(IEnumerable<CardModel> cards)
    {
        if (NPlayerHand.Instance is not { } hand)
            return;

        foreach (var card in cards)
            (hand.GetCardHolder(card) as NHandCardHolder)?.Flash();
    }

    private static async Task RecordTransfer(
        TransferKind kind,
        CardModel giver,
        IReadOnlyList<CardModel> receivers,
        decimal removed,
        decimal added,
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source,
        IReadOnlyList<CardModel>? spreadReceivers = null,
        decimal spreadAdded = 0)
    {
        bool gaveAny = (receivers.Count > 0 && added != 0) || (spreadReceivers is { Count: > 0 } && spreadAdded != 0);
        if (!gaveAny)
            return;

        if (ModCombatHistory.Transferred(kind, giver, receivers, removed, added, player, source,
                spreadAdded != 0 ? spreadReceivers : null, spreadAdded) is { } entry)
            await DiscombobulatorHooks.AfterTransferred(choiceContext, entry);
    }

    public static async Task<IEnumerable<CardModel>> GetTargets(
        CardModel? giver,
        decimal transferAmount,
        TransferKind kind,
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source,
        bool allTargets,
        CardModel? targetCard,
        bool transferAll = false)
    {
        if (targetCard != null && !allTargets)
            return [targetCard];

        int numSelect = allTargets ? 0 : 1;
        numSelect += giver == null ? 1 : 0;

        var selectionKind = numSelect == 2 ? TransferSelectionKind.FromTo
            : giver == null ? TransferSelectionKind.From
            : TransferSelectionKind.To;

        List<CardModel> cards = numSelect == 0
            ? []
            : (await SelectFromHand(
                choiceContext,
                player,
                new CardSelectorPrefs(
                    CardSelectorPrefsExtension.TransferSelectionPrompt(source, kind, selectionKind, transferAmount, transferAll),
                    numSelect),
                CanTransferFilter(kind),
                source,
                new TransferSelection(selectionKind, giver, transferAmount, kind, player, source, transferAll))).ToList();

        if (giver == null)
        {
            giver = cards.FirstOrDefault();
            if (giver == null)
                return [];
        }

        if (allTargets)
        {
            IEnumerable<CardModel> allCards = PileType.Hand.GetPile(player).Cards
                .Where(CanTransferFilter(kind));
            foreach (CardModel card in allCards)
            {
                if (card != giver && !cards.Contains(card))
                    cards.Add(card);
            }
        }

        return cards;
    }

    public static async Task<IEnumerable<CardModel>> SelectFromHand(
        PlayerChoiceContext context,
        Player player,
        CardSelectorPrefs prefs,
        Func<CardModel, bool>? filter,
        AbstractModel source,
        TransferSelection? transferPreview = null
    )
    {
        if (CombatManager.Instance.IsOverOrEnding || player.Creature.IsDead)
            return Array.Empty<CardModel>();

        bool isLocalChooser = LocalContext.IsMe(player) && RunManager.Instance.NetService.Type != NetGameType.Replay;

        // Same as CardSelectCmd.ShouldSelectLocalCard (private in the base game)
        if (isLocalChooser)
            NPlayerHand.Instance?.CancelAllCardPlay();

        // Same as CardSelectCmd.UndoEndTurnIfNecessary (private in the base game)
        if (CombatManager.Instance.IsPlayerReadyToEndTurn(player) &&
            player.Creature.CombatState != null &&
            player.Creature.CombatState.CurrentSide == CombatSide.Player)
            CombatManager.Instance.TryUndoReadyToEndTurn(player);

        uint? choiceId = null;
        ICardSelector? selector = RunManager.Instance.CardSelectorStack.GetSelector(player);
        if (selector == null)
        {
            choiceId = RunManager.Instance.PlayerChoiceSynchronizer.ReserveChoiceId(player);
            await context.SignalPlayerChoiceBegun(player, PlayerChoiceOptions.CancelPlayCardActions);
        }

        List<CardModel> list = PileType.Hand.GetPile(player).Cards.Where(filter ?? (_ => true)).ToList();
        IEnumerable<CardModel> result;
        if (list.Count == 0 || prefs.MinSelect == 0)
            result = list;
        else if (!prefs.RequireManualConfirmation && (list.Count < prefs.MinSelect || list.Count == 1))
            result = list;
        else if (selector != null)
            result = await selector.GetSelectedCards(list, prefs.MinSelect, prefs.MaxSelect);
        else if (isLocalChooser)
        {
            if (transferPreview == null)
            {
                result = await NCombatRoom.Instance!.Ui.Hand.SelectCards(prefs, filter, source);
            }
            else
            {
                using (transferPreview.Begin())
                    result = await NCombatRoom.Instance!.Ui.Hand.SelectCards(prefs, filter, source, transferPreview.HandMode);
            }
            RunManager.Instance.PlayerChoiceSynchronizer.SyncLocalChoice(player, choiceId!.Value, PlayerChoiceResult.FromMutableCombatCards(result));
        }
        else
        {
            result = (await RunManager.Instance.PlayerChoiceSynchronizer.WaitForRemoteChoice(player, choiceId!.Value))
                .AsCombatCards();
        }

        if (choiceId.HasValue)
            await context.SignalPlayerChoiceEnded();

        return result;
    }
    
    public static decimal TotalTransfers(CardModel cardModel, Creature? creature, TransferKind? kind = null) => 
        ModCombatHistory.Transfers(cardModel.Owner, kind).Sum(e => e.TotalAdded);

    public static async Task TransferEnergy(
        CardModel giver,
        PlayerChoiceContext context,
        Player player,
        AbstractModel source)
    {
        var amount = giver.EnergyCost.GetWithModifiers(CostModifiers.Local);
        if (amount <= 0)
            return;

        CardModel? target = (await CardSelectCmd.FromHand(
            context,
            player,
            new CardSelectorPrefs(CardSelectorPrefsExtension.TransferEnergyPrompt(amount, giver), 1),
            CanTransferEnergy,
            source)).FirstOrDefault();

        if (target == null)
            return;

        await ContraptionAnim.Play(player, ContraptionAnim.Transfer, 0.15f);
        giver.SetToFreeThisCombat();
        target.EnergyCost.AddThisCombat(amount);

        await RecordTransfer(TransferKind.Energy, giver, [target], amount, amount, context, player, source);
    }
}