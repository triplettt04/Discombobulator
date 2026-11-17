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
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Runs;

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
            giver = cards.FirstOrDefault();
            targets = cards.Skip(1);
        }
        else
        {
            targets = cards;
        }
        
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
        bool showPreview = transferPreview != null && LocalContext.IsMe(player) &&
                           RunManager.Instance.NetService.Type != NetGameType.Replay;

        using (showPreview ? transferPreview!.Begin() : null)
            return await CardSelectCmd.FromHand(context, player, prefs, filter, source);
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