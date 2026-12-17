using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Its Ethereal copy is Upgraded. </summary>
public class MusicBoxUpgrade : UpgradedCardUpgrade<MusicBox>
{
    public override string HookName => nameof(MusicBox.AfterCardPlayed);
}
