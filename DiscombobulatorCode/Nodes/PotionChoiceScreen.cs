using Godot;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Potions;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;

namespace Discombobulator.DiscombobulatorCode.Nodes;

public partial class PotionChoiceScreen : Control, IOverlayScreen
{
    private const string BannerScenePath = "res://scenes/ui/common_banner.tscn";

    private const float Spacing = 300f;
    private const float CellSize = 220f;
    private const float PotionScale = 2.6f;
    private const float RowOffsetY = 60f;

    /// <summary> Ignore clicks right after opening, like NChooseACardSelectionScreen. </summary>
    private const ulong NoSelectionMsec = 350;

    private IReadOnlyList<PotionModel> _potions = [];
    private LocString _header = null!;

    private readonly TaskCompletionSource<int?> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly List<Button> _cells = [];
    private readonly Dictionary<Control, OutlineGlow> _glows = [];

    private NCommonBanner? _banner;
    private Tween? _fadeTween;
    private ulong _openedTicks;

    public NetScreenType ScreenType => NetScreenType.CardSelection;

    public bool UseSharedBackstop => true;

    public Control? DefaultFocusedControl => _cells.Count > 0 ? _cells[0] : null;

    public static async Task<int?> Show(IReadOnlyList<PotionModel> potions, LocString header)
    {
        var stack = NOverlayStack.Instance;
        if (stack == null || potions.Count == 0)
            return null;

        var screen = new PotionChoiceScreen { _potions = potions, _header = header, Name = "PotionChoiceScreen" };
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

        BuildBanner();
        BuildRow();
    }

    public override void _ExitTree()
    {
        foreach (var cell in _cells)
            NHoverTipSet.Remove(cell);
        foreach (var glow in _glows.Values)
            glow.Stop();
        _glows.Clear();
        _completion.TrySetResult(null);
    }

    private void BuildBanner()
    {
        try
        {
            _banner = GD.Load<PackedScene>(BannerScenePath).Instantiate<NCommonBanner>();
            AddChild(_banner);
            _banner.label.SetTextAutoSize(_header.GetFormattedText());
            _banner.AnimateIn();
        }
        catch (Exception e)
        {
            Log.Warn("Potion choice: couldn't create banner: " + e.Message);
            _banner = null;
        }
    }

    private void BuildRow()
    {
        var row = new Control { Name = "PotionRow", MouseFilter = MouseFilterEnum.Pass };
        AddChild(row);
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        row.Position += new Vector2(0, RowOffsetY);

        float startX = -(_potions.Count - 1) * Spacing * 0.5f;
        var tween = CreateTween().SetParallel();

        for (int i = 0; i < _potions.Count; i++)
        {
            var potion = _potions[i];
            int index = i;

            // A flat button is the click/focus target; the potion art sits inside it.
            var cell = new Button
            {
                Name = $"Option{i}",
                Flat = true,
                CustomMinimumSize = new Vector2(CellSize, CellSize),
                Size = new Vector2(CellSize, CellSize),
                FocusMode = FocusModeEnum.All,
                MouseDefaultCursorShape = CursorShape.PointingHand
            };
            cell.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
            row.AddChild(cell);
            cell.Position = new Vector2(startX + Spacing * i - CellSize / 2, -CellSize / 2);
            _cells.Add(cell);

            var nPotion = NPotion.Create(potion);
            if (nPotion != null)
            {
                cell.AddChild(nPotion);
                IgnoreMouse(nPotion);
                nPotion.Scale = Vector2.One * PotionScale;
                Callable.From(() => CenterIn(cell, nPotion)).CallDeferred();
            }

            cell.Pressed += () => Select(index);
            // Godot buttons only confirm on ui_accept, which the game leaves unbound; Space/A send its own select action.
            cell.GuiInput += input =>
            {
                if (!input.IsActionPressed(MegaInput.select))
                    return;
                cell.AcceptEvent();
                Select(index);
            };
            cell.MouseEntered += () => OnHover(cell, nPotion, potion, true);
            cell.MouseExited += () => OnHover(cell, nPotion, potion, false);
            cell.FocusEntered += () => OnHover(cell, nPotion, potion, true);
            cell.FocusExited += () => OnHover(cell, nPotion, potion, false);

            tween.TweenProperty(cell, "modulate", Colors.White, 0.6).From(Colors.Black)
                .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Cubic);
        }

        // Keyboard/controller: left/right wrap through the options, up/down stay put.
        for (int i = 0; i < _cells.Count; i++)
        {
            var cell = _cells[i];
            cell.FocusNeighborLeft = _cells[Mathf.PosMod(i - 1, _cells.Count)].GetPath();
            cell.FocusNeighborRight = _cells[Mathf.PosMod(i + 1, _cells.Count)].GetPath();
            cell.FocusNeighborTop = cell.GetPath();
            cell.FocusNeighborBottom = cell.GetPath();
        }
    }

    private static void CenterIn(Control cell, NPotion potion)
    {
        if (!IsInstanceValid(cell) || !IsInstanceValid(potion))
            return;
        potion.PivotOffset = Vector2.Zero;
        potion.Position = (cell.Size - potion.Size * potion.Scale) / 2;
    }

    private void OnHover(Control cell, NPotion? nPotion, PotionModel potion, bool hovered)
    {
        if (_glows.TryGetValue(cell, out var glow))
        {
            glow.Stop();
            _glows.Remove(cell);
        }
        if (hovered && nPotion != null && IsInstanceValid(nPotion))
        {
            glow = new OutlineGlow(cell, nPotion.Outline, tintSource: true);
            glow.Start(OutlineGlow.HoverColor, pulse: false);
            _glows[cell] = glow;
        }

        NHoverTipSet.Remove(cell);
        if (hovered)
            NHoverTipSet.CreateAndShow(cell, potion.HoverTips, HoverTip.GetHoverTipAlignment(cell, 0.75f));
    }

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

    private void Select(int index)
    {
        if (_completion.Task.IsCompleted || Time.GetTicksMsec() - _openedTicks <= NoSelectionMsec)
            return;

        foreach (var cell in _cells)
            cell.Disabled = true;
        _completion.TrySetResult(index);
    }

    public void AfterOverlayOpened()
    {
        _openedTicks = Time.GetTicksMsec();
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

    public void AfterOverlayShown() => Visible = true;

    public void AfterOverlayHidden() => Visible = false;
}