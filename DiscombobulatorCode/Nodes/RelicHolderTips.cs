using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Relics;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// Extra hover tips for relic holders on the mod's relic screens. They show before the relic's own tip
/// (see <see cref="Patches.SlotRelicHolderTipPatch"/>).
/// </summary>
public static class RelicHolderTips
{
    private static readonly Dictionary<NRelicBasicHolder, List<IHoverTip>> Tips = new();

    public static void Set(NRelicBasicHolder holder, List<IHoverTip> tips) => Tips[holder] = tips;

    public static void Remove(NRelicBasicHolder holder) => Tips.Remove(holder);

    public static bool TryGet(NRelicBasicHolder holder, out List<IHoverTip> tips) =>
        Tips.TryGetValue(holder, out tips!);
}
