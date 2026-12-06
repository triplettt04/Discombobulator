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
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Relics.Uncommon;

public class LoadedDice() : DiscombobulatorRelic, IModifyRerollOptions, IAfterRerolled
{
    public override RelicRarity Rarity => RelicRarity.Uncommon;

    protected override IEnumerable<DynamicVar> CanonicalVars => [new OptionsVar(3)];

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Reroll)];

    public int ModifyRerollOptions(Player player, CardModel card, int options) =>
        player != Owner || ModCombatHistory.Rerolls(Owner).Any()
            ? options
            : Math.Max(options, DynamicVars[OptionsVar.Key].IntValue);

    public Task AfterRerolled(PlayerChoiceContext choiceContext, RerolledEntry reroll)
    {
        if (reroll.Player == Owner && ModCombatHistory.Rerolls(Owner).FirstOrDefault() == reroll)
            Flash();
        return Task.CompletedTask;
    }
}