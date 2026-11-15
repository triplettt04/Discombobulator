using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Orbs;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary> Finds the combat UI nodes of orb models (slotted relics). </summary>
public static class SlottedRelicNodes
{
    public static NOrb? FindOrb(OrbModel orb)
    {
        var creature = orb.Owner?.Creature;
        if (creature == null)
            return null;

        var orbManager = NCombatRoom.Instance?.GetCreatureNode(creature)?.OrbManager;
        return orbManager?._orbs.FirstOrDefault(o => o.Model == orb && Godot.GodotObject.IsInstanceValid(o));
    }
}