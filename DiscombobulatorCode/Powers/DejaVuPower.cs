using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Hooks;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Entities.Powers;
using MegaCrit.Sts2.Core.GameActions.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;

namespace Discombobulator.DiscombobulatorCode.Powers;

public class DejaVuPower() : DiscombobulatorPower, IModifySiphonTriggerCount
{
    public override PowerType Type =>
        PowerType.Buff;

    public override PowerStackType StackType =>
        PowerStackType.Counter;

    public static string Name => "DejaVuPower";

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [
        HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Siphon)
    ];

    public int ModifySiphonTriggerCount(DiscombobulatorSlottedRelic slottedRelic, int triggerCount) =>
        slottedRelic.Owner == Owner.Player ? triggerCount + Amount : triggerCount;

    public Task AfterModifyingSiphonTriggerCount(PlayerChoiceContext choiceContext, DiscombobulatorSlottedRelic slottedRelic)
    {
        Flash();
        return Task.CompletedTask;
    }
}