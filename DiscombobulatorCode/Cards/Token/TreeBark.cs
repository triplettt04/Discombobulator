using Discombobulator.DiscombobulatorCode.Cards;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.ValueProps;

namespace Discombobulator.DiscombobulatorCode.Cards.Token;

public class TreeBark() : DiscombobulatorTokenCard(0,
    CardType.Skill,
    TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new BlockVar(7, ValueProp.Move)];
    
    public override IEnumerable<CardKeyword> CanonicalKeywords => [CardKeyword.Exhaust];
    
    public override bool GainsBlock => true;

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        await CreatureCmd.GainBlock(Owner.Creature, DynamicVars.Block, play);
    }

    protected override void OnUpgrade()
    {
        DynamicVars.Block.UpgradeValueBy(3);
    }
    
    public static async Task<IEnumerable<CardModel>> CreateInHand(
        Player owner,
        int count,
        ICombatState combatState,
        Player? creator = null,
        bool upgraded = false)
    {
        if (count == 0 || CombatManager.Instance.IsOverOrEnding)
            return [];

        IEnumerable<CardModel> barks = Create(owner, count, combatState);
        if (upgraded)
            foreach (var bark in barks)
                CardCmd.Upgrade(bark);

        await CardPileCmd.AddGeneratedCardsToCombat(barks, PileType.Hand, creator ?? owner);
        
        return barks;
    }
    
    public static IEnumerable<TreeBark> Create(Player owner, int amount, ICombatState combatState)
    {
        var barkList = new List<TreeBark>();
        for (int index = 0; index < amount; ++index)
            barkList.Add(combatState.CreateCard<TreeBark>(owner));
        return barkList;
    }
}