using Godot;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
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

    /// <summary> Raised with true when the target is hovered or focused, false when that ends. </summary>
    public event Action<bool>? Highlighted;

    /// <summary> Glow colour while hovered or focused: what this pick is for (Siphon or Cooldown). </summary>
    public Color HoverColor { get; set; } = OutlineGlow.HoverColor;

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

    public NOrb? Orb => _orb;

    /// <summary>
    /// Links <paramref name="orbs"/> for keyboard/controller like <c>NOrbManager.UpdateControllerNavigation</c>
    /// (orb 0 is the right-most, left/right wrap), but only between these orbs, and up/down stay put.
    /// </summary>
    public static void LinkFocus(IReadOnlyList<NOrb> orbs)
    {
        for (int i = 0; i < orbs.Count; i++)
        {
            orbs[i].FocusNeighborRight = orbs[Mathf.PosMod(i - 1, orbs.Count)].GetPath();
            orbs[i].FocusNeighborLeft = orbs[Mathf.PosMod(i + 1, orbs.Count)].GetPath();
            orbs[i].FocusNeighborTop = orbs[i].GetPath();
            orbs[i].FocusNeighborBottom = orbs[i].GetPath();
        }
    }

    public override void _Ready()
    {
        // Keyboard/controller: the orb itself takes focus (it shows its own tips); Space/A on it emits Released.
        if (_orb != null)
        {
            _orb.Connect(Control.SignalName.FocusEntered, Callable.From(OnOrbFocused));
            _orb.Connect(Control.SignalName.FocusExited, Callable.From(OnOrbUnfocused));
            _orb.Connect(NClickableControl.SignalName.Released, Callable.From<NClickableControl>(OnOrbReleased));
        }

        var hitTarget = GetNode<TextureButton>("HitTarget");
        hitTarget.Pressed += OnHitTargetPressed;
        hitTarget.MouseEntered += () =>
        {
            SetHighlighted(true);
            ShowOrbTips();
        };
        hitTarget.MouseExited += () =>
        {
            SetHighlighted(false);
            HideOrbTips();
        };
    }
    
    private void ShowOrbTips()
    {
        if (_orb?._bounds is not { } bounds || !IsInstanceValid(bounds))
            return;

        IEnumerable<IHoverTip> tips = NodeHoverTips.TryGet(_orb, out var overrideTips) ? overrideTips
            : _orb.Model != null ? _orb.Model.HoverTips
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
        if (_orb != null && IsInstanceValid(_orb))
        {
            _orb.Disconnect(Control.SignalName.FocusEntered, Callable.From(OnOrbFocused));
            _orb.Disconnect(Control.SignalName.FocusExited, Callable.From(OnOrbUnfocused));
            _orb.Disconnect(NClickableControl.SignalName.Released, Callable.From<NClickableControl>(OnOrbReleased));
        }
    }

    private void OnOrbFocused()
    {
        if (Visible)
            SetHighlighted(true);
    }

    private void OnOrbUnfocused()
    {
        if (Visible)
            SetHighlighted(false);
    }

    private void SetHighlighted(bool highlighted)
    {
        _glow?.FadeTo(highlighted ? HoverColor : OutlineGlow.IdleColor);
        Highlighted?.Invoke(highlighted);
    }

    private void OnOrbReleased(NClickableControl _) => OnHitTargetPressed();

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