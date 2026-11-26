using System.Runtime.CompilerServices;
using Godot;
using MegaCrit.Sts2.Core.HoverTips;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// Custom hover tips for specific nodes, shown instead of the node's normal tips: the full list, in order. A node
/// with no entry shows its normal tips. Entries go away with their node, so calling <see cref="Remove"/> is optional.
/// <para>
/// Each node type needs a patch on its focus handler that reads this (see CustomNodeTipPatch); supported now:
/// NRelicBasicHolder and NOrb.
/// </para>
/// </summary>
public static class NodeHoverTips
{
    private static readonly ConditionalWeakTable<Control, List<IHoverTip>> Tips = new();

    public static void Set(Control node, List<IHoverTip> tips) => Tips.AddOrUpdate(node, tips);

    public static void Remove(Control node) => Tips.Remove(node);

    public static bool TryGet(Control node, out List<IHoverTip> tips) => Tips.TryGetValue(node, out tips!);
}
