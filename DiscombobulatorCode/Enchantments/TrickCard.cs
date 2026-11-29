using BaseLib.Abstracts;
using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.Hooks;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;

namespace Discombobulator.DiscombobulatorCode.Enchantments;

public sealed class TrickCard : CustomEnchantmentModel, IModifyRerollOptions
{
    public const int Options = 3;

    protected override IEnumerable<IHoverTip> ExtraHoverTips => [HoverTipFactory.FromKeyword(DiscombobulatorKeywords.Reroll)];

    public int ModifyRerollOptions(Player player, CardModel card, int options) =>
        card == Card ? Math.Max(options, Options) : options;
}