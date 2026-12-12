using Godot;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// Lives on the Visuals node of the Discombobulator's merchant scene. His contraption stands behind him and its barrel
/// reaches about a slot to the left, into the next player's space. NMerchantRoom draws each row's later players behind
/// the earlier ones (the local player is in front), so as an earlier player his barrel would cover the next player's
/// legs. Once the room has placed everyone, this moves him to the back of his own row, so the next player stands in
/// front of the barrel. Rows further back are drawn first and stay behind him.
/// </summary>
public partial class MerchantRig : Node2D
{
    public override void _Ready()
    {
        // the room adds each player, moves it to child 0 and only then sets its position: restack once all are placed
        Callable.From(Restack).CallDeferred();
    }

    private void Restack()
    {
        if (GetParent() is not Node2D me || me.GetParent() is not { } container) return;
        var first = me.GetIndex();
        foreach (var sibling in container.GetChildren())
        {
            if (sibling is Node2D other && other != me && Mathf.IsEqualApprox(other.Position.Y, me.Position.Y)
                && other.GetIndex() < first)
                first = other.GetIndex();
        }
        if (first < me.GetIndex()) container.MoveChild(me, first);
    }
}
