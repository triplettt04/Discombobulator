using BaseLib.Extensions;
using Discombobulator.DiscombobulatorCode.Cards;
using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Powers;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization.DynamicVars;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Cards.Uncommon;

public class RiggedSystem() : DiscombobulatorCard(2,
    CardType.Power, CardRarity.Rare,
    TargetType.Self)
{
    protected override IEnumerable<DynamicVar> CanonicalVars => [new PowerVar<RiggedSystemPower>(1)];
    
    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Reroll)];

    protected override async Task OnPlay(
        PlayerChoiceContext choiceContext,
        CardPlay play)
    {
        //Check all cards with reroll and adjust their allowed rarity to remove common
        //  And ensure we bump their rarity from common -> uncommon if needed
        foreach (CardModel? card in play.Player.PlayerCombatState.AllCards)
        {
            await RerollCmd.RemoveCommon(card);
        }
        
        //Add a RiggedSystemPower to the user
        //  It ensures any newly generated cards that have reroll will also meet this requirement
        await PowerCmd.Apply<RiggedSystemPower>(
            choiceContext,
            Owner.Creature,
            DynamicVars[RiggedSystemPower.Name].BaseValue,
            Owner.Creature,
            this);
    }

    protected override void OnUpgrade()
    {

    }
}