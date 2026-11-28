using BaseLib.Abstracts;
using BaseLib.Extensions;
using Discombobulator.DiscombobulatorCode.Extensions;

namespace Discombobulator.DiscombobulatorCode.Potions;

public abstract class DiscombobulatorPotionBase : CustomPotionModel
{
    private string ImageName => Id.Entry.RemovePrefix().ToLowerInvariant();

    public override string? CustomPackedImagePath => ImageName.PotionImagePath();

    public override string? CustomPackedOutlinePath => ImageName.PotionOutlineImagePath();

    public override string? CustomLargeImagePath => ImageName.LargePotionImagePath();
}
