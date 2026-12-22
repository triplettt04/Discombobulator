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
/// One relic offered on a <see cref="RelicPickScreen"/>: the relic, all of its tips in the grid, and the before/after
/// tips shown in the upgrade preview.
/// </summary>
public sealed record RelicPickOption(
    RelicModel Relic,
    List<IHoverTip> GridTips,
    List<IHoverTip> BeforeTips,
    List<IHoverTip> AfterTips);

/// <summary>
/// Overlay that shows a grid of relics. With <c>preview</c> on, picking one opens a before/after preview like the
/// card upgrade screen (Smith, Armaments). With it off, picking one highlights it in gold (like the Slot Relic screen)
/// and a Confirm button finishes the choice. Confirming returns the relic's index, backing out returns null.
/// The prompt, preview background, arrows and buttons are taken from the game's card upgrade screen.
/// </summary>
public partial class RelicPickScreen : Control, IOverlayScreen
{
    private const string UpgradeScreenScene = "screens/card_selection/deck_upgrade_select_screen";
    private const string BackButtonScenePath = "res://scenes/ui/back_button.tscn";
    private const string ConfirmButtonScenePath = "res://scenes/ui/confirm_button.tscn";

    private const int GridColumns = 6;
    private const float CellSize = 130f;
    private const float RelicScale = 1.6f;
    private const float PreviewRelicScale = 3f;
    // Preview layout, from the middle of the screen: the relic, with the arrows below it and tips either side of those.
    private const float PreviewRelicY = -170f;
    private const float PreviewTipsX = 140f;
    private const float PreviewTipsMargin = 60f;
    private const float GlowPadding = 32f;

    private IReadOnlyList<RelicPickOption> _options = [];
    private LocString _prompt = null!;
    private bool _usePreview = true;
    private bool _cancelable = true;

    private readonly TaskCompletionSource<int?> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<NRelicBasicHolder> _holders = [];

    private NBackButton? _backButton;
    private Tween? _fadeTween;

    private Control? _preview;
    private Control? _previewRelic;
    private Control? _previewBefore;
    private Control? _previewAfter;
    private NBackButton? _previewCancel;
    private NConfirmButton? _previewConfirm;
    private int? _previewIndex;
    private NRelicBasicHolder? _previewedHolder;

    // Select mode (no preview).
    private NConfirmButton? _confirmButton;
    private int? _selectedIndex;
    private OutlineGlow? _selectedGlow;

    public NetScreenType ScreenType => NetScreenType.CardSelection;

    public bool UseSharedBackstop => true;

    /// <summary> Nothing has focus during the preview, like the card upgrade screen: its buttons have hotkeys. </summary>
    public Control? DefaultFocusedControl =>
        _previewIndex != null ? null : _holders.FirstOrDefault() ?? (Control?)_backButton;

    public void AfterOverlayShown() => Visible = true;

    public void AfterOverlayHidden() => Visible = false;

    /// <param name="preview">
    /// True to confirm through a before/after preview (upgrades). False to highlight the picked relic and confirm with
    /// a Confirm button, for when there's no "after" to show.
    /// </param>
    /// <param name="cancelable"> False to leave out the back button, so a relic has to be picked. </param>
    public static async Task<int?> Show(IReadOnlyList<RelicPickOption> options, LocString prompt, bool preview = true,
        bool cancelable = true)
    {
        var stack = NOverlayStack.Instance;
        if (stack == null || options.Count == 0)
            return null;

        var screen = new RelicPickScreen
        {
            _options = options, _prompt = prompt, _usePreview = preview, _cancelable = cancelable,
            Name = "RelicPickScreen"
        };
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
        if (_cancelable)
            BuildBackButton();
        if (!_usePreview)
            BuildConfirmButton();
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
            NodeHoverTips.Set(holder, option.GridTips);
            int index = i;
            holder.Connect(NClickableControl.SignalName.Released,
                Callable.From<NClickableControl>(_ => OnRelicPressed(index, holder)));
        }
    }

    /// <summary> Centres a scaled control on a point. Scaling is around its pivot, which is the middle for relics. </summary>
    private static void CenterAt(Control control, Vector2 center)
    {
        if (IsInstanceValid(control))
            control.Position = center - control.PivotOffset - (control.Size / 2 - control.PivotOffset) * control.Scale;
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

    private void BuildConfirmButton()
    {
        try
        {
            _confirmButton = GD.Load<PackedScene>(ConfirmButtonScenePath).Instantiate<NConfirmButton>();
            AddChild(_confirmButton);
            _confirmButton.Connect(NClickableControl.SignalName.Released,
                Callable.From<NButton>(_ => ConfirmSelection()));
            _confirmButton.Disable();
        }
        catch (Exception e)
        {
            Log.Warn("Relic pick: couldn't create confirm button: " + e.Message);
            _confirmButton = null;
        }
    }

    // --- Select mode ---

    private void OnRelicPressed(int index, NRelicBasicHolder holder)
    {
        if (_usePreview)
            ShowPreview(index, holder);
        else
            ToggleSelection(index, holder);
    }

    /// <summary> Highlights the relic in gold, or clears it if it was already highlighted. </summary>
    private void ToggleSelection(int index, NRelicBasicHolder holder)
    {
        if (_completion.Task.IsCompleted)
            return;

        // Without a confirm button (scene changed), picking confirms straight away.
        if (_confirmButton == null)
        {
            Complete(index);
            return;
        }

        bool wasSelected = _selectedIndex == index;
        ClearSelection();
        if (wasSelected)
            return;

        _selectedIndex = index;
        var relicNode = holder.Relic;
        var source = relicNode.Outline?.Texture != null ? relicNode.Outline : relicNode.Icon;
        _selectedGlow = new OutlineGlow(this, source, tintSource: false);
        _selectedGlow.Start(OutlineGlow.HoverColor);
        _confirmButton.Enable();
    }

    private void ClearSelection()
    {
        _selectedGlow?.Stop();
        _selectedGlow = null;
        _selectedIndex = null;
        _confirmButton?.Disable();
    }

    private void ConfirmSelection()
    {
        if (_selectedIndex is { } index)
            Complete(index);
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

            // The card preview node is card-only: keep its arrows and put the relic above them.
            var cardPreview = preview.GetNode<Control>("UpgradePreview");
            var arrows = cardPreview.GetNode<Control>("Arrows");
            cardPreview.RemoveChild(arrows);
            preview.RemoveChild(cardPreview);
            cardPreview.Free();

            var relicPreview = new Control { Name = "RelicUpgradePreview", MouseFilter = MouseFilterEnum.Ignore };
            relicPreview.AddChild(arrows);
            _previewRelic = new Control { Name = "Relic", Position = new Vector2(0, PreviewRelicY), MouseFilter = MouseFilterEnum.Ignore };
            // Only own the tips on each side (a control can have one set).
            _previewBefore = new Control { Name = "Before", MouseFilter = MouseFilterEnum.Ignore };
            _previewAfter = new Control { Name = "After", MouseFilter = MouseFilterEnum.Ignore };
            relicPreview.AddChild(_previewRelic);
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
            _preview.MouseFilter = MouseFilterEnum.Stop;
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

    private void ShowPreview(int index, NRelicBasicHolder holder)
    {
        if (_completion.Task.IsCompleted || _previewIndex != null)
            return;

        // Without the preview (scene changed), picking confirms straight away.
        if (_preview == null || _previewRelic == null || _previewBefore == null || _previewAfter == null)
        {
            Complete(index);
            return;
        }

        _previewIndex = index;
        _previewedHolder = holder;
        var option = _options[index];
        AddPreviewRelic(_previewRelic, option.Relic);

        // Disabled relics can't be focused or hovered, and drop the tips they're showing.
        GetViewport().GuiReleaseFocus();
        foreach (var gridHolder in _holders)
            gridHolder.Disable();

        _preview.Visible = true;
        _backButton?.Disable();
        _previewCancel?.Enable();
        _previewConfirm?.Enable();

        // Wait until the preview is laid out.
        Callable.From(() =>
        {
            if (_previewIndex == index)
                ShowPreviewTips(_previewBefore, _previewAfter, option);
        }).CallDeferred();
    }

    private static void AddPreviewRelic(Control anchor, RelicModel relic)
    {
        var holder = NRelicBasicHolder.Create(relic);
        if (holder == null)
            return;

        anchor.AddChild(holder);
        holder.Scale = Vector2.One * PreviewRelicScale;
        IgnoreMouse(holder);
        Callable.From(() => CenterAt(holder, Vector2.Zero)).CallDeferred();
    }

    /// <summary> The preview relic is just a picture: no hover or click. </summary>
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

    /// <summary> Current tips left of the arrows, upgraded tips right of them, top-aligned and centred on the arrows. </summary>
    private static void ShowPreviewTips(Control before, Control after, RelicPickOption option)
    {
        var beforeSet = NHoverTipSet.CreateAndShow(before, option.BeforeTips);
        var afterSet = NHoverTipSet.CreateAndShow(after, option.AfterTips);

        float height = Math.Max(beforeSet?._textHoverTipContainer.Size.Y ?? 0, afterSet?._textHoverTipContainer.Size.Y ?? 0);
        var center = before.GlobalPosition;
        float top = Math.Max(center.Y - height / 2, PreviewTipsMargin);
        var arrows = new Rect2(center.X - PreviewTipsX, top, PreviewTipsX * 2, 0);
        beforeSet?.SetAlignment(arrows, HoverTipAlignment.Left);
        afterSet?.SetAlignment(arrows, HoverTipAlignment.Right);
    }

    private void HidePreview()
    {
        if (_previewIndex == null)
            return;

        _previewIndex = null;
        ClearPreview();
        _backButton?.Enable();
        foreach (var holder in _holders)
            holder.Enable();
        _previewedHolder?.TryGrabFocus();
        _previewedHolder = null;
    }

    private void ClearPreview()
    {
        foreach (var anchor in new[] { _previewRelic, _previewBefore, _previewAfter })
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
        _selectedGlow?.Stop();
        _selectedGlow = null;
        _confirmButton?.Disable();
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
