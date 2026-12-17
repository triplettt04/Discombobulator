using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Its extra copy of each card added to the Deck is Upgraded. </summary>
public class BingBongUpgrade : UpgradedCardUpgrade<BingBong>
{
    public override string HookName => nameof(BingBong.AfterCardChangedPiles);
}
