using MegaCrit.Sts2.Core.Models.Relics;

namespace Discombobulator.DiscombobulatorCode.Relics.Upgrades.One_off;

/// <summary> Adds an Upgraded random card at the start of combat. </summary>
public class VexingPuzzleboxUpgrade : UpgradedCardUpgrade<VexingPuzzlebox>
{
    public override string HookName => nameof(VexingPuzzlebox.AfterPlayerTurnStart);
}
