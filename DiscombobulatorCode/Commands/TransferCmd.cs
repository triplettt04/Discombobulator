using Discombobulator.DiscombobulatorCode.Cards.Ancient;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.CardSelection;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Combat.History.Entries;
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
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Runs;
using MegaCrit.Sts2.Core.TestSupport;

namespace Discombobulator.DiscombobulatorCode.Commands;

public class TransferCmd
{
    public readonly record struct TransferAmounts(string VarName, decimal Removed, decimal Added);
    
    public static bool CanTransferDamage(CardModel cardModel) => cardModel.Type == CardType.Attack;
    public static bool CanTransferBlock(CardModel cardModel) => cardModel.GainsBlock;

    public static bool HasZeroAttackOrBlock(CardModel card) => HasZeroAttack(card) || HasZeroBlock(card);
    public static bool HasZeroAttack(CardModel card) => card.Type == CardType.Attack && CardDamage(card) == 0;
    public static bool HasZeroBlock(CardModel card) => card.GainsBlock && card.DynamicVars.Block.BaseValue == 0;

    public static decimal OverchargeBonus(Player player) =>
        player.Creature.GetPower<OverchargePower>()?.Amount ?? 0;
    
    public static string? ReceivingVarName(CardModel card, bool isDamage) => VarNames(card, isDamage).FirstOrDefault();
    
    public static IEnumerable<CardModel> GetZeroAttackOrBlockCards(Player owner)
    {
        return owner.PlayerCombatState.AllCards.Where((c => c.Pile.Type != PileType.Exhaust && HasZeroAttackOrBlock(c)));
    }

    public static Decimal CardDamage(CardModel card)
    {
        if (!card.DynamicVars.TryGetValue(DamageVar.defaultName, out DynamicVar? value))
        {
            return card.DynamicVars.CalculatedDamage.BaseValue;
        }
        return value.BaseValue;
    }

    public static Decimal CardBlock(CardModel card)
    {
        if (!card.DynamicVars.TryGetValue(BlockVar.defaultName, out DynamicVar? value))
        {
            return card.DynamicVars.CalculatedBlock.BaseValue;
        } 
        return value.BaseValue;
    }

    public static List<string> VarNames(CardModel card,  bool? isDamage = null)
    {
        List<string> varNames = [];

        if (isDamage != true)
        {
            if (card.DynamicVars.ContainsKey(BlockVar.defaultName))
                varNames.Add(BlockVar.defaultName);
            if (card.DynamicVars.ContainsKey(CalculatedBlockVar.defaultName))
                varNames.Add(CalculatedBlockVar.defaultName);
        }

        if (isDamage != false)
        {
            if (card.DynamicVars.ContainsKey(DamageVar.defaultName))
                varNames.Add(DamageVar.defaultName);
            if (card.DynamicVars.ContainsKey(CalculatedDamageVar.defaultName))
                varNames.Add(CalculatedDamageVar.defaultName);
        }
        
        return varNames;
    }
    
    public static TransferAmounts? ComputeTransfer(
        CardModel giver,
        decimal transferAmount,
        bool isDamage,
        Player player,
        AbstractModel source)
    {
        var varName = VarNames(giver, isDamage).FirstOrDefault();
        if (varName == null)
            return null;

        var baseValue = giver.DynamicVars[varName].BaseValue;
        var removed = player.Creature.HasPower<LoneSharkPower>()
            ? source is Amalgamate ? baseValue : transferAmount
            : Math.Min(baseValue, transferAmount);

        return new TransferAmounts(varName, removed, removed + OverchargeBonus(player));
    }
    
    public static async Task Transfer(
        CardModel? giver,
        decimal transferAmount,
        bool isDamage,
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source,
        bool allTargets = false,
        CardModel? targetCard = null
    )
    {
        allTargets = allTargets || (isDamage
            ? player.Creature.HasPower<DistributionPower>()
            : player.Creature.HasPower<DispersionPower>());
        var cards = await GetTargets(giver, transferAmount, isDamage, choiceContext, player, source, allTargets, targetCard);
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

        TransferToTargets(giver, targets, transferAmount, isDamage, choiceContext, player, source);
    }

    public static void TransferToTargets(
        CardModel giver,
        IEnumerable<CardModel> targets,
        decimal transferAmount,
        bool isDamage,
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source
    )
    {
        if (ComputeTransfer(giver, transferAmount, isDamage, player, source) is not { } transfer)
            return;

        giver.DynamicVars[transfer.VarName].BaseValue -= transfer.Removed;

        LogTransfer(source, transfer.Added, isDamage);

        foreach (CardModel target in targets)
        {
            var targetName = ReceivingVarName(target, isDamage);
            if (targetName == null)
                continue;
            target.DynamicVars[targetName].BaseValue += transfer.Added;
        }
    }

    public static async Task<IEnumerable<CardModel>> GetTargets(
        CardModel? giver,
        decimal transferAmount,
        bool isDamage,
        PlayerChoiceContext choiceContext,
        Player player,
        AbstractModel source,
        bool allTargets,
        CardModel? targetCard)
    {
        if (targetCard != null && !allTargets)
            return [targetCard];
        
        int numSelect = allTargets ? 0 : 1;
        numSelect += giver == null ? 1 : 0;

        var kind = numSelect == 2 ? TransferSelectionKind.FromTo
            : giver == null ? TransferSelectionKind.From
            : TransferSelectionKind.To;

        List<CardModel> cards = numSelect == 0
            ? []
            : (await SelectFromHand(
                choiceContext,
                player,
                new CardSelectorPrefs(
                    CardSelectorPrefsExtension.TransferSelectionPrompt(source, isDamage, kind),
                    numSelect),
                isDamage ? CanTransferDamage : CanTransferBlock,
                source,
                new TransferSelection(kind, giver, transferAmount, isDamage, player, source))).ToList();

        if (giver == null)
        {
            giver = cards.FirstOrDefault();
            if (giver == null)
                return [];
        }

        if (allTargets)
        {
            IEnumerable<CardModel> allCards = PileType.Hand.GetPile(player).Cards
                .Where(isDamage ? CanTransferDamage : CanTransferBlock);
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
        else if (!prefs.RequireManualConfirmation && list.Count < prefs.MinSelect)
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
                    result = await NCombatRoom.Instance!.Ui.Hand.SelectCards(prefs, filter, source, NPlayerHand.Mode.UpgradeSelect);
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

    public static IEnumerable<(decimal transfer, bool isDamage)> LogTransfer(
        AbstractModel model,
        decimal transfer,
        bool isDamage
    )
    {
        if (model is CardModel)
        {
            if(!((CardModel)model).DynamicVars.TryGetValue(TransferVar.Key, out DynamicVar? value))
                return [];
            
            TransferVar transferVar = (TransferVar)value;
            transferVar.ActualTransfers.Add(new (transfer, isDamage));

            return transferVar.ActualTransfers;
        }
        
        if (model is DiscombobulatorPower)
        {
            DiscombobulatorPower transferPower = (DiscombobulatorPower)model;
            transferPower.ActualTransfers.Add(new (transfer, isDamage));

            return transferPower.ActualTransfers;
        }
            
        throw new NotSupportedException("Tried transferring from a non-card and non-power");
    }
    
    public static decimal TotalTransfers(
        CardModel cardModel,
        Creature? creature,
        bool? isDamage)
    {
        IEnumerable<CardPlayFinishedEntry> transferEntries = CombatManager.Instance.History.CardPlaysFinished.Where(entry =>
            entry.CardPlay.Player == cardModel.Owner &&
            entry.CardPlay.Card.DynamicVars.ContainsKey(TransferVar.Key));

        decimal transfersFromCards = transferEntries
            .Sum(entry => ((TransferVar)entry.CardPlay.Card.DynamicVars[TransferVar.Key]).ActualTransfers
                .Where(x => isDamage == null ? true : x.isDamage == isDamage)
                .Sum(x => x.transfer));

        IEnumerable<PowerModel> transferPowers = cardModel.Owner.Creature.Powers
            .Where(p => p is DiscombobulatorPower);
        
        decimal transfersFromPowers = transferPowers
            .Sum(p => ((DiscombobulatorPower)p).ActualTransfers
                .Where(x => isDamage == null ? true : x.isDamage==isDamage)
                .Sum(x => x.transfer));
        
        return transfersFromCards + transfersFromPowers;
    }

    public static async Task TransferEnergy(
        CardModel giver,
        PlayerChoiceContext context,
        Player player,
        AbstractModel source)
    {
        var amount = giver.EnergyCost._base;
        CardModel? target = (await CardSelectCmd.FromHand(
            context,
            player,
            new CardSelectorPrefs(CardSelectorPrefsExtension.TransferEnergyPrompt(amount), 1),
            c => !c.Keywords.Contains(CardKeyword.Unplayable) && !c.EnergyCost.CostsX,
            source)).FirstOrDefault();

        if (target == null)
            return;
        
        giver.EnergyCost.SetThisCombat(0);
        target.EnergyCost.SetThisCombat(target.EnergyCost._base+amount);
    }
}