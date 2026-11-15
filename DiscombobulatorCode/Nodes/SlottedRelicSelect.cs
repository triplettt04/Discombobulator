using Godot;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Orbs;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary> Click target placed over an orb slot while choosing a slotted relic / slot. </summary>
public partial class SlottedRelicSelect : Control
{
    private const string ScenePath = "res://Discombobulator/scenes/slotted_relic_select.tscn";

    private NOrb? _orb;

    public bool IsActive => Visible;
    private bool _naturalOutlineVisible;
    private OutlineGlow? _glow;

    public event Action<Node>? Selected;

    /// <summary> Instantiates the target scene, attaches it to <paramref name="orb"/> and returns it (inactive). </summary>
    public static SlottedRelicSelect AttachTo(NOrb orb)
    {
        var target = GD.Load<PackedScene>(ScenePath).Instantiate<SlottedRelicSelect>();
        target.Initialize(orb);
        orb.AddChild(target);
        return target;
    }

    public void Initialize(NOrb orb)
    {
        _orb = orb;
        _naturalOutlineVisible = orb._outline?.Visible ?? false;
    }

    public override void _Ready()
    {
        var hitTarget = GetNode<TextureButton>("HitTarget");
        hitTarget.Pressed += OnHitTargetPressed;
        hitTarget.MouseEntered += () =>
        {
            _glow?.FadeTo(OutlineGlow.HoverColor);
            ShowOrbTips();
        };
        hitTarget.MouseExited += () =>
        {
            _glow?.FadeTo(OutlineGlow.IdleColor);
            HideOrbTips();
        };
    }
    
    private void ShowOrbTips()
    {
        if (_orb?._bounds is not { } bounds || !IsInstanceValid(bounds))
            return;

        IEnumerable<IHoverTip> tips = _orb.Model != null
            ? _orb.Model.HoverTips
            : [OrbModel.EmptySlotHoverTipHoverTip];
        NHoverTipSet.Remove(bounds);
        NHoverTipSet.CreateAndShow(bounds, tips, HoverTip.GetHoverTipAlignment(bounds, 0.75f))?.SetFollowOwner();
    }

    private void HideOrbTips()
    {
        if (_orb?._bounds is { } bounds && IsInstanceValid(bounds))
            NHoverTipSet.Remove(bounds);
    }

    public override void _ExitTree()
    {
        _glow?.Stop();
    }

    public void Activate()
    {
        Show();
        SetOutlineVisible(true);
        if (Outline is { } outline)
        {
            _glow ??= new OutlineGlow(this, outline, tintSource: true);
            _glow.Start(OutlineGlow.IdleColor);
        }
    }

    public void Deactivate()
    {
        HideOrbTips();
        _glow?.Stop();
        Hide();
        SetOutlineVisible(_naturalOutlineVisible);
    }

    /// <summary> Forces the outline back on while a selection is active. </summary>
    public static void OnOrbVisualsUpdated(NOrb orb)
    {
        foreach (var child in orb.GetChildren())
        {
            if (child is not SlottedRelicSelect { IsActive: true } select)
                continue;

            select._naturalOutlineVisible = orb._outline?.Visible ?? false;
            select.SetOutlineVisible(true);
        }
    }

    private TextureRect? Outline =>
        _orb?._outline is { } outline && IsInstanceValid(outline) ? outline : null;

    private void SetOutlineVisible(bool visible)
    {
        if (Outline is { } outline)
            outline.Visible = visible;
    }

    private void OnHitTargetPressed()
    {
        if (Visible && _orb is not null)
            Selected?.Invoke(_orb);
    }
}