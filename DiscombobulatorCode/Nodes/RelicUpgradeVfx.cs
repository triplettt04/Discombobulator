using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Godot;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.TestSupport;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// The relic version of the card upgrade preview (<see cref="MegaCrit.Sts2.Core.Nodes.Vfx.NCardUpgradeVfx"/>):
/// the relic's large image pops up in the middle of the screen, rocks back and forth inside a golden glow while the
/// card upgrade's star burst plays, then flies into the relic bar (inventory relics) or the slotted relics button.
/// Only shown to the relic's owner.
/// </summary>
public partial class RelicUpgradeVfx : Node2D
{
    private const string CardUpgradeScene = "vfx/vfx_card_upgrade";

    private const float RelicScale = 3.5f;
    private const float PopSeconds = 0.25f;
    private const float HoldSeconds = 1.75f;
    private const float WobbleDegrees = 8f;
    private const float FlySeconds = 0.35f;

    /// <summary> Size of the relic scene (relic.tscn), used to centre it on the pivot. </summary>
    private static readonly Vector2 RelicSize = new(68, 68);

    private RelicModel _display = null!;
    private RelicModel? _inventoryRelic;

    private Node2D _pivot = null!;
    private NRelic? _relicNode;
    private OutlineGlow? _glow;
    private CancellationTokenSource? _cts;

    /// <summary> Shows the upgrade of a relic in the player's relic bar (call after upgrading it). </summary>
    public static void PlayInventory(RelicModel relic)
    {
        if (relic.Owner is { } owner && LocalContext.IsMe(owner))
            Add(new RelicUpgradeVfx { _display = relic, _inventoryRelic = relic });
    }

    /// <summary> Shows the upgrade of a slotted relic (call after upgrading it). </summary>
    public static void PlaySlotted(Player player, ModelId relicId)
    {
        if (!LocalContext.IsMe(player))
            return;

        var display = ModelDb.GetById<RelicModel>(relicId).ToMutable();
        RelicUpgrades.SetLevel(display, SlottedRelicUpgrades.Level(player, relicId));
        Add(new RelicUpgradeVfx { _display = display });
    }

    private static void Add(RelicUpgradeVfx vfx)
    {
        if (TestMode.IsOn || NRun.Instance?.GlobalUi.CardPreviewContainer is not { } container)
        {
            vfx.Free();
            return;
        }

        vfx.Name = "RelicUpgradeVfx";
        container.AddChildSafely(vfx);
    }

    public override void _Ready()
    {
        TaskHelper.RunSafely(PlayAnimation());
    }

    public override void _ExitTree()
    {
        _cts?.Cancel();
        _glow?.Stop();
    }

    private async Task PlayAnimation()
    {
        _cts = new CancellationTokenSource();
        var token = _cts.Token;

        // The container positions this node; the pivot is what scales, rocks and flies.
        _pivot = new Node2D { Name = "Pivot", Scale = Vector2.Zero };
        AddChild(_pivot);

        _relicNode = NRelic.Create(_display, NRelic.IconSize.Large);
        if (_relicNode != null)
        {
            _pivot.AddChild(_relicNode);
            _relicNode.Position = -RelicSize / 2;
            IgnoreMouse(_relicNode);
            _glow = new OutlineGlow(this, _relicNode.Icon, tintSource: false);
            _glow.Start(OutlineGlow.HoverColor);
        }

        AddStarBurst();

        var pop = CreateTween();
        pop.TweenProperty(_pivot, "scale", Vector2.One * RelicScale, PopSeconds)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);

        // Rock back and forth, settling upright before it flies away.
        float w = Mathf.DegToRad(WobbleDegrees);
        float step = HoldSeconds / 5f;
        var wobble = CreateTween().SetTrans(Tween.TransitionType.Sine).SetEase(Tween.EaseType.InOut);
        wobble.TweenProperty(_pivot, "rotation", w, step * 0.75f);
        wobble.TweenProperty(_pivot, "rotation", -w, step * 1.5f);
        wobble.TweenProperty(_pivot, "rotation", w * 0.6f, step * 1.25f);
        wobble.TweenProperty(_pivot, "rotation", -w * 0.3f, step);
        wobble.TweenProperty(_pivot, "rotation", 0f, step * 0.5f);

        await Cmd.Wait(HoldSeconds, token);
        if (token.IsCancellationRequested)
            return;

        _glow?.Stop();
        _pivot.Rotation = 0f;

        if (_inventoryRelic != null)
            FlyToInventory(_inventoryRelic);
        else
            await FlyToSlottedButton(token);

        if (!token.IsCancellationRequested)
            this.QueueFreeSafely();
    }

    /// <summary> The star burst from the card upgrade scene, taken out before that scene enters the tree. </summary>
    private void AddStarBurst()
    {
        try
        {
            var scene = PreloadManager.Cache.GetScene(SceneHelper.GetScenePath(CardUpgradeScene)).Instantiate();
            var particle = scene.GetNode<CpuParticles2D>("%Particle");
            scene.RemoveChild(particle);
            particle.Owner = null;
            scene.Free();

            AddChild(particle);
            particle.Emitting = true;
        }
        catch (Exception e)
        {
            Log.Warn("Relic upgrade vfx: couldn't create the star burst: " + e.Message);
        }
    }

    /// <summary> Hands off to the relic bar's own "newly obtained" fly-in, starting where the big relic is. </summary>
    private void FlyToInventory(RelicModel relic)
    {
        var inventory = NRun.Instance?.GlobalUi.RelicInventory;
        var holder = inventory?.RelicNodes.FirstOrDefault(n => n.Relic.Model == relic);
        if (inventory == null || holder == null || _relicNode == null)
            return;

        // The relic bar sets the icon's unscaled position and then scales it around its pivot, so offset the start
        // by the pivot to make it line up with the big icon.
        var target = holder.Relic.Icon;
        float scale = _pivot.GlobalScale.X;
        var start = _relicNode.Icon.GlobalPosition + target.PivotOffset * (scale - 1f);
        inventory.AnimateRelic(relic, start, Vector2.One * scale);
    }

    private async Task FlyToSlottedButton(CancellationToken token)
    {
        var button = NRun.Instance?.GlobalUi.TopBar.Deck.GetParent()?.GetNodeOrNull<Control>(SlottedRelicsTopBarButton.NodeName);

        var fly = CreateTween().SetParallel().SetEase(Tween.EaseType.In).SetTrans(Tween.TransitionType.Cubic);
        if (button != null && button.IsVisibleInTree())
        {
            var target = button.GlobalPosition + button.Size * button.GetGlobalTransform().Scale / 2;
            fly.TweenProperty(_pivot, "global_position", target, FlySeconds);
            fly.TweenProperty(_pivot, "scale", Vector2.One * 0.4f, FlySeconds);
        }
        else
        {
            fly.TweenProperty(_pivot, "scale", Vector2.Zero, FlySeconds);
        }
        fly.TweenProperty(_pivot, "modulate:a", 0f, FlySeconds * 0.4f).SetDelay(FlySeconds * 0.6f);

        await ToSignal(fly, Tween.SignalName.Finished);
        if (token.IsCancellationRequested || button == null || !IsInstanceValid(button))
            return;

        // Bump the button like the deck button does when a card lands in it.
        var bump = button.CreateTween();
        bump.TweenProperty(button, "scale", Vector2.One * 1.2f, 0.08f);
        bump.TweenProperty(button, "scale", Vector2.One, 0.25f)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
    }

    private static void IgnoreMouse(Node node)
    {
        if (node is Control control)
        {
            control.MouseFilter = Control.MouseFilterEnum.Ignore;
            control.FocusMode = Control.FocusModeEnum.None;
        }
        foreach (var child in node.GetChildren())
            IgnoreMouse(child);
    }
}
