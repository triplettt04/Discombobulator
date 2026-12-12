using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// One relic offered on a <see cref="RelicPickScreen"/>: the relic shown in the grid (with <paramref name="GridTips"/>
/// before its own tip), and the before/after relics and tips shown in the upgrade preview.
/// </summary>
public sealed record RelicPickOption(
    RelicModel Relic,
    List<IHoverTip> GridTips,
    RelicModel Before,
    List<IHoverTip> BeforeTips,
    RelicModel After,
    List<IHoverTip> AfterTips);

/// <summary>
/// Overlay that shows a grid of relics. Picking one opens a before/after preview like the card upgrade screen
/// (Smith, Armaments); confirming returns the relic's index, backing out of the grid returns null.
/// The prompt, preview background, arrows and buttons are taken from the game's card upgrade screen.
/// </summary>
public partial class RelicPickScreen : Control, IOverlayScreen
{
    private const string UpgradeScreenScene = "screens/card_selection/deck_upgrade_select_screen";
    private const string BackButtonScenePath = "res://scenes/ui/back_button.tscn";

    private const int GridColumns = 6;
    private const float CellSize = 130f;
    private const float RelicScale = 1.6f;
    private const float PreviewRelicScale = 3f;
    private const float PreviewOffset = 280f;
    private const float GlowPadding = 32f;

    private IReadOnlyList<RelicPickOption> _options = [];
    private LocString _prompt = null!;

    private readonly TaskCompletionSource<int?> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<NRelicBasicHolder> _holders = [];

    private NBackButton? _backButton;
    private Tween? _fadeTween;

    private Control? _preview;
    private Control? _previewBefore;
    private Control? _previewAfter;
    private NBackButton? _previewCancel;
    private NConfirmButton? _previewConfirm;
    private int? _previewIndex;

    public NetScreenType ScreenType => NetScreenType.CardSelection;

    public bool UseSharedBackstop => true;

    public Control? DefaultFocusedControl =>
        _previewIndex != null ? _previewConfirm : _holders.FirstOrDefault() ?? (Control?)_backButton;

    public void AfterOverlayShown() => Visible = true;

    public void AfterOverlayHidden() => Visible = false;

    public static async Task<int?> Show(IReadOnlyList<RelicPickOption> options, LocString prompt)
    {
        var stack = NOverlayStack.Instance;
        if (stack == null || options.Count == 0)
            return null;

        var screen = new RelicPickScreen { _options = options, _prompt = prompt, Name = "RelicPickScreen" };
        stack.Push(screen);
        try
        {
            return await screen._completion.Task;
        }
        finally
        {
            if (IsInstanceValid(screen) && IsInstanceValid(stack))
                stack.Remove(screen);
        }
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;

        BuildRelicGrid();
        BuildBackButton();
        BuildFromUpgradeScreen();
    }

    public override void _ExitTree()
    {
        _completion.TrySetResult(null);
    }

    // --- Grid ---

    private void BuildRelicGrid()
    {
        var scroll = new ScrollContainer
        {
            Name = "RelicScroll",
            HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled,
            VerticalScrollMode = ScrollContainer.ScrollMode.Auto,
            FollowFocus = true,
            MouseFilter = MouseFilterEnum.Pass
        };
        AddChild(scroll);
        scroll.AnchorLeft = 0.2f;
        scroll.AnchorRight = 0.8f;
        scroll.AnchorTop = 0.2f;
        scroll.AnchorBottom = 0.8f;
        scroll.OffsetLeft = scroll.OffsetTop = -GlowPadding;
        scroll.OffsetRight = scroll.OffsetBottom = GlowPadding;

        // Centre the grid when it's smaller than the scroll area.
        var center = new CenterContainer
        {
            Name = "RelicGridCenter",
            MouseFilter = MouseFilterEnum.Pass,
            SizeFlagsHorizontal = SizeFlags.ExpandFill,
            SizeFlagsVertical = SizeFlags.ExpandFill
        };
        scroll.AddChild(center);

        var padding = new MarginContainer { Name = "RelicGridPadding", MouseFilter = MouseFilterEnum.Pass };
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            padding.AddThemeConstantOverride(side, (int)GlowPadding);
        center.AddChild(padding);

        var grid = new GridContainer
        {
            Name = "RelicGrid",
            Columns = Math.Min(GridColumns, Math.Max(_options.Count, 1)),
            MouseFilter = MouseFilterEnum.Pass
        };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        padding.AddChild(grid);

        for (int i = 0; i < _options.Count; i++)
        {
            var option = _options[i];
            var holder = NRelicBasicHolder.Create(option.Relic);
            if (holder == null)
                continue;

            var cell = new Control
            {
                CustomMinimumSize = new Vector2(CellSize, CellSize),
                MouseFilter = MouseFilterEnum.Pass
            };
            grid.AddChild(cell);
            cell.AddChild(holder);
            holder.Scale = Vector2.One * RelicScale;
            Callable.From(() => CenterAt(holder, new Vector2(CellSize, CellSize) / 2)).CallDeferred();

            _holders.Add(holder);
            NodeHoverTips.Set(holder, [.. option.GridTips, option.Relic.HoverTip]);
            int index = i;
            holder.Connect(NClickableControl.SignalName.Released,
                Callable.From<NClickableControl>(_ => ShowPreview(index)));
        }
    }

    private static void CenterAt(Control control, Vector2 center)
    {
        if (IsInstanceValid(control))
            control.Position = center - control.Size * control.Scale / 2;
    }

    private void BuildBackButton()
    {
        try
        {
            _backButton = GD.Load<PackedScene>(BackButtonScenePath).Instantiate<NBackButton>();
            AddChild(_backButton);
            _backButton.Connect(NClickableControl.SignalName.Released,
                Callable.From<NClickableControl>(_ => Complete(null)));
            _backButton.Enable();
        }
        catch (Exception e)
        {
            Log.Warn("Relic pick: couldn't create back button: " + e.Message);
            _backButton = null;
        }
    }

    // --- Pieces of the card upgrade screen: bottom prompt and single upgrade preview ---

    private void BuildFromUpgradeScreen()
    {
        Node? upgradeScreen = null;
        try
        {
            upgradeScreen = GD.Load<PackedScene>(SceneHelper.GetScenePath(UpgradeScreenScene)).Instantiate();

            var bottomText = upgradeScreen.GetNode<Control>("%BottomText");
            var promptLabel = upgradeScreen.GetNode<MegaRichTextLabel>("%BottomLabel");
            var preview = upgradeScreen.GetNode<Control>("%UpgradeSinglePreviewContainer");

            // The card preview node is card-only: keep its arrows and put relic anchors either side of them.
            var cardPreview = preview.GetNode<Control>("UpgradePreview");
            var arrows = cardPreview.GetNode<Control>("Arrows");
            cardPreview.RemoveChild(arrows);
            preview.RemoveChild(cardPreview);
            cardPreview.Free();

            var relicPreview = new Control { Name = "RelicUpgradePreview", MouseFilter = MouseFilterEnum.Ignore };
            relicPreview.AddChild(arrows);
            _previewBefore = new Control { Name = "Before", Position = new Vector2(-PreviewOffset, 0), MouseFilter = MouseFilterEnum.Ignore };
            _previewAfter = new Control { Name = "After", Position = new Vector2(PreviewOffset, 0), MouseFilter = MouseFilterEnum.Ignore };
            relicPreview.AddChild(_previewBefore);
            relicPreview.AddChild(_previewAfter);
            preview.AddChild(relicPreview);
            preview.MoveChild(relicPreview, 1);
            relicPreview.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);

            _previewCancel = preview.GetNode<NBackButton>("Cancel");
            _previewConfirm = preview.GetNode<NConfirmButton>("Confirm");

            foreach (var node in new Node[] { bottomText, preview })
            {
                node.GetParent().RemoveChild(node);
                ClearOwner(node, upgradeScreen);
                AddChild(node);
            }

            promptLabel.Text = _prompt.GetFormattedText();
            _preview = preview;
            _preview.Visible = false;
            _previewCancel.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(_ => HidePreview()));
            _previewConfirm.Connect(NClickableControl.SignalName.Released, Callable.From<NButton>(_ => ConfirmPreview()));
            _previewCancel.Disable();
            _previewConfirm.Disable();
        }
        catch (Exception e)
        {
            Log.Error("Relic pick: couldn't build the upgrade preview: " + e);
            _preview = null;
        }
        finally
        {
            upgradeScreen?.QueueFree();
        }
    }

    /// <summary>
    /// Drop ownership by the discarded upgrade screen from a moved subtree. Nodes inside instanced sub-scenes (e.g.
    /// a button's HotkeyIcon) keep their own owner: their scripts find %Unique children through it.
    /// </summary>
    private static void ClearOwner(Node node, Node oldOwner)
    {
        if (node.Owner == oldOwner)
            node.Owner = null;
        foreach (var child in node.GetChildren())
            ClearOwner(child, oldOwner);
    }

    // --- Preview ---

    private void ShowPreview(int index)
    {
        if (_completion.Task.IsCompleted || _previewIndex != null)
            return;

        // Without the preview (scene changed), picking confirms straight away.
        if (_preview == null || _previewBefore == null || _previewAfter == null)
        {
            Complete(index);
            return;
        }

        _previewIndex = index;
        var option = _options[index];
        var before = AddPreviewRelic(_previewBefore, option.Before);
        var after = AddPreviewRelic(_previewAfter, option.After);

        _preview.Visible = true;
        _backButton?.Disable();
        _previewCancel?.Enable();
        _previewConfirm?.Enable();

        // Tips face outwards: before's on the left, after's on the right. Wait a frame so the relics are laid out.
        Callable.From(() =>
        {
            if (_previewIndex != index)
                return;
            ShowTips(_previewBefore, before, option.BeforeTips, HoverTipAlignment.Left);
            ShowTips(_previewAfter, after, option.AfterTips, HoverTipAlignment.Right);
        }).CallDeferred();
    }

    private static NRelicBasicHolder? AddPreviewRelic(Control anchor, RelicModel relic)
    {
        var holder = NRelicBasicHolder.Create(relic);
        if (holder == null)
            return null;

        anchor.AddChild(holder);
        holder.Scale = Vector2.One * PreviewRelicScale;
        IgnoreMouse(holder);
        Callable.From(() => CenterAt(holder, Vector2.Zero)).CallDeferred();
        return holder;
    }

    /// <summary> The preview relics are just pictures: no hover or click. </summary>
    private static void IgnoreMouse(Node node)
    {
        if (node is Control control)
        {
            control.MouseFilter = MouseFilterEnum.Ignore;
            control.FocusMode = FocusModeEnum.None;
        }
        foreach (var child in node.GetChildren())
            IgnoreMouse(child);
    }

    private static void ShowTips(Control owner, NRelicBasicHolder? holder, List<IHoverTip> tips, HoverTipAlignment alignment)
    {
        if (holder == null || !IsInstanceValid(holder) || tips.Count == 0)
            return;

        var size = holder.Size * holder.GetGlobalTransform().Scale;
        NHoverTipSet.CreateAndShow(owner, tips)?.SetAlignment(new Rect2(holder.GlobalPosition, size), alignment);
    }

    private void HidePreview()
    {
        if (_previewIndex == null)
            return;

        _previewIndex = null;
        ClearPreview();
        _backButton?.Enable();
    }

    private void ClearPreview()
    {
        foreach (var anchor in new[] { _previewBefore, _previewAfter })
        {
            if (anchor == null)
                continue;
            NHoverTipSet.Remove(anchor);
            foreach (var child in anchor.GetChildren())
                child.QueueFree();
        }

        if (_preview != null)
            _preview.Visible = false;
        _previewCancel?.Disable();
        _previewConfirm?.Disable();
    }

    private void ConfirmPreview()
    {
        if (_previewIndex is { } index)
            Complete(index);
    }

    private void Complete(int? index)
    {
        if (_completion.Task.IsCompleted)
            return;

        ClearPreview();
        _backButton?.Disable();
        _completion.TrySetResult(index);
    }

    // --- IOverlayScreen ---

    public void AfterOverlayOpened()
    {
        Modulate = Colors.Transparent;
        _fadeTween?.Kill();
        _fadeTween = CreateTween();
        _fadeTween.TweenProperty(this, "modulate:a", 1f, 0.2f);
    }

    public void AfterOverlayClosed()
    {
        _fadeTween?.Kill();
        QueueFree();
    }
}
