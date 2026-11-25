using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Entities.Relics;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace Discombobulator.DiscombobulatorCode.Relics;

public class ToolBelt() : DiscombobulatorRelic
{
    public override RelicRarity Rarity => RelicRarity.Common;

    protected override IEnumerable<IHoverTip> ExtraHoverTips =>
    [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Siphon),
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Slotted),
        SlottedRelicCatalog.UnslottableHoverTip
    ];

    public override async Task AfterPlayerTurnStart(PlayerChoiceContext choiceContext, Player player)
    {
        if (player != Owner || Owner.PlayerCombatState is not { TurnNumber: 1 } combatState)
            return;

        var leftmost = combatState.OrbQueue.Orbs.OfType<DiscombobulatorSlottedRelic>().LastOrDefault();
        if (leftmost == null || !SiphonCmd.IsReady(leftmost))
            return;

        Flash();
        using (SiphonCmd.BeginChain(Owner))
            await leftmost.Siphon(choiceContext, this);
    }
}