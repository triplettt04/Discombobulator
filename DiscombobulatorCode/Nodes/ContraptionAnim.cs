using Discombobulator.DiscombobulatorCode.Audio;
using Godot;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// Plays the Discombobulator's mechanic animations (Transfer / Siphon / Reroll) on his combat model.
/// Each also plays its sound: <see cref="ContraptionSfx.Siphon"/> for Siphon, <see cref="ContraptionSfx.LeverPull"/>
/// for Transfer and Reroll.
/// Visual and audio only: each client plays it locally when the command runs, so it never affects game state.
/// Does nothing for other characters or outside combat.
/// </summary>
public static class ContraptionAnim
{
    public const string Transfer = "transfer";
    public const string Siphon = "siphon";
    public const string Reroll = "reroll";

    /// <summary>
    /// Starts <paramref name="state"/> (restarting it if it's already playing, so back-to-back siphons each pull
    /// the lever), then waits like <see cref="CreatureCmd.TriggerAnim"/> does so the effect lines up with the motion.
    /// </summary>
    public static async Task Play(Player? player, string state, float waitTime)
    {
        if (player?.Character is not Character.Discombobulator || player.Creature.IsDead)
            return;
        if (CombatManager.Instance is not { IsInProgress: true })
            return;

        if (state == Siphon)
            ContraptionSfx.PlaySiphon();
        else
            ContraptionSfx.PlayLever();

        if (NCombatRoom.Instance?.GetCreatureNode(player.Creature) is not { } creatureNode)
            return;
        if (FindTree(creatureNode) is not { } tree || !tree.HasAnimation(state))
            return;

        var playback = (AnimationNodeStateMachinePlayback)tree.Get("parameters/playback");
        if (playback.GetCurrentNode() == state)
            playback.Start(state);
        else
            playback.Travel(state);

        await Cmd.CustomScaledWait(Mathf.Min(waitTime * 0.5f, 0.25f), waitTime);
    }

    /// <summary>
    /// Shows or hides the "bang" next to the barrel for the next shot. The attack animation still toggles the
    /// muzzle_flash node itself; this hides the sprite inside it, so the animation's timing is untouched.
    /// </summary>
    public static void SetMuzzleFlash(Creature creature, bool shown)
    {
        if (NCombatRoom.Instance?.GetCreatureNode(creature) is not { } creatureNode)
            return;
        if (creatureNode.FindChild("muzzle_flash", true, false)?.GetNodeOrNull<CanvasItem>("Sprite") is { } sprite)
            sprite.Visible = shown;
    }

    private static AnimationTree? FindTree(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is AnimationTree tree)
                return tree;
            if (FindTree(child) is { } found)
                return found;
        }
        return null;
    }
}
