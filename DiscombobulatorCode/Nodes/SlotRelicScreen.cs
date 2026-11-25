using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Godot;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Orbs;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary> A Slot Relic choice: index into Player.Relics and the slot (orb slot) index. </summary>
public readonly record struct SlotRelicChoice(int RelicIndex, int SlotIndex);

public partial class SlotRelicScreen : Control, IOverlayScreen
{
    // Use the same prompt source as smithing
    private const string PromptSourceScene = "screens/card_selection/deck_upgrade_select_screen";
    private const string BackButtonScenePath = "res://scenes/ui/back_button.tscn";
    private const string LocTable = "rest_site_ui";

    private const int GridColumns = 5;
    private const float CellSize = 130f;
    private const float RelicScale = 1.6f;
    private const float FallbackIconSize = 94f * 0.35f;
    private const float GlowPadding = 32f;
    

    private sealed class RelicEntry(int index, RelicModel relic, NRelicBasicHolder holder, bool selectable)
    {
        public readonly int Index = index;
        public readonly RelicModel Relic = relic;
        public readonly NRelicBasicHolder Holder = holder;
        public readonly bool Selectable = selectable;
        public OutlineGlow? Glow;
    }

    private sealed class SlotEntry(NOrb orb, SlottedRelicSelect target, DiscombobulatorSlottedRelic? current)
    {
        public readonly NOrb Orb = orb;
        public readonly SlottedRelicSelect Target = target;
        public readonly DiscombobulatorSlottedRelic? Current = current;
    }

    private Player _player = null!;
    private readonly TaskCompletionSource<SlotRelicChoice?> _completion =
        new(TaskCreationOptions.RunContinuationsAsynchronously);

    private readonly List<RelicEntry> _relics = [];
    private readonly List<SlotEntry> _slots = [];
    private RelicEntry? _selected;
    private bool _confirming;

    private MegaRichTextLabel? _promptLabel;
    private NBackButton? _backButton;
    private Tween? _fadeTween;
    
    public NetScreenType ScreenType => NetScreenType.CardSelection;

    public bool UseSharedBackstop => true;

    private Control? _lastFocusedHolder;
    private Control? _lastFocusedOrb;
    private NHotkeyIcon? _toggleIcon;

    private const string HotkeyIconScenePath = "res://scenes/ui/hotkey_icon.tscn";
    private static readonly StringName ToggleHotkey = MegaInput.viewExhaustPileAndTabRight;

    /// <summary>
    /// Choosing a relic: the last focused relic, else the first one that can be slotted.
    /// Choosing a slot: the last focused slot, else the first empty one.
    /// </summary>
    public Control? DefaultFocusedControl =>
        _selected != null
            ? _lastFocusedOrb ?? DefaultSlot()
            : SlotsFocusable ? _lastFocusedOrb ?? DefaultSlot()
            : _lastFocusedHolder ?? _relics.FirstOrDefault(r => r.Selectable)?.Holder
              ?? _relics.FirstOrDefault()?.Holder ?? (Control?)_backButton;

    private Control? DefaultSlot() => (_slots.FirstOrDefault(s => s.Current == null) ?? _slots.FirstOrDefault())?.Orb;
    
    public void AfterOverlayShown()
    {
        Visible = true;
        // Claim tab right (F / X / RB) while showing, like the Settings tabs; this screen leaves tab left (Q) to the deck.
        NHotkeyManager.Instance?.PushHotkeyPressedBinding(ToggleHotkey, this, ToggleSection);
    }

    public void AfterOverlayHidden()
    {
        Visible = false;
        NHotkeyManager.Instance?.RemoveHotkeyPressedBinding(ToggleHotkey, this, ToggleSection);
    }
    
    public static async Task<SlotRelicChoice?> Show(Player player)
    {
        var stack = NOverlayStack.Instance;
        if (stack == null)
        {
            Log.Warn("Slot Relic: no overlay stack, cancelling");
            return null;
        }

        var screen = new SlotRelicScreen { _player = player, Name = "SlotRelicScreen" };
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

        BuildCharacterAndSlots();
        BuildRelicGrid();
        BuildPrompt();
        BuildBackButton();
        BuildToggleIcon();
        UpdatePrompt();
    }

    public override void _ExitTree()
    {
        foreach (var entry in _relics)
        {
            entry.Glow?.Stop();
            RelicHolderTips.Remove(entry.Holder);
        }
        // Closed from outside (e.g. the room changed): treat as cancelled.
        NHotkeyManager.Instance?.RemoveHotkeyPressedBinding(ToggleHotkey, this, ToggleSection);
        if (NControllerManager.Instance is { } controllers)
        {
            controllers.Disconnect(NControllerManager.SignalName.MouseDetected, Callable.From(UpdateToggleIcon));
            controllers.Disconnect(NControllerManager.SignalName.ControllerDetected, Callable.From(UpdateToggleIcon));
        }
        NInputManager.Instance?.Disconnect(NInputManager.SignalName.InputRebound, Callable.From(UpdateToggleIcon));
        _completion.TrySetResult(null);
    }

    // --- Left: character + orb slots ---

    private void BuildCharacterAndSlots()
    {
        // Anchor point for the character's feet
        var anchor = new Control { Name = "CharacterAnchor", MouseFilter = MouseFilterEnum.Ignore };
        AddChild(anchor);
        anchor.AnchorLeft = anchor.AnchorRight = 0.24f;
        anchor.AnchorTop = anchor.AnchorBottom = 0.74f;
        anchor.OffsetLeft = anchor.OffsetRight = anchor.OffsetTop = anchor.OffsetBottom = 0;

        NCreatureVisuals? visuals = null;
        try
        {
            visuals = _player.Character.CreateVisuals();
            anchor.AddChild(visuals);
            if (visuals.HasSpineAnimation)
                visuals.SpineBody.GetAnimationState().SetAnimation("idle_loop");
        }
        catch (Exception e)
        {
            Log.Warn("Slot Relic: couldn't create character visuals: " + e.Message);
        }

        // Orbs sit around the visuals' OrbPosition marker, like NCreature.SetOrbManagerPosition.
        var orbRoot = new Control { Name = "Orbs", MouseFilter = MouseFilterEnum.Ignore };
        anchor.AddChild(orbRoot);
        if (visuals != null && IsInstanceValid(visuals.OrbPosition))
            orbRoot.Position = visuals.Position + (visuals.OrbPosition.GlobalPosition - visuals.GlobalPosition);
        else
            orbRoot.Position = new Vector2(0, -250);

        var slottedIds = SlottedRelicCatalog.SlottedIds(_player);
        int count = SlottedRelicCatalog.SlotCount(_player);

        // Same arc as NOrbManager.TweenLayout (local player).
        float angle = 125f;
        float step = count > 1 ? 125f / (count - 1) : 0f;
        float radius = Mathf.Lerp(225f, 300f, (count - 3) / 7f);

        for (int i = 0; i < count; i++)
        {
            var current = i < slottedIds.Count
                ? SlottedRelicCatalog.Create(slottedIds[i], _player)
                : null;

            var orb = current != null ? NOrb.Create(true, current) : NOrb.Create(true);
            orbRoot.AddChild(orb);

            float rad = Mathf.DegToRad(-25f - angle);
            orb.Position = new Vector2(-Mathf.Cos(rad), Mathf.Sin(rad)) * radius;
            angle -= step;

            if (current != null)
                ShowSlottedRelic(orb, current);
            else
                HideOrbValues(orb);

            var target = SlottedRelicSelect.AttachTo(orb);
            int slotIndex = i;
            target.Selected += _ => OnSlotPressed(slotIndex);
            _slots.Add(new SlotEntry(orb, target, current));

            // Slots are only reachable by keyboard/controller once a relic is picked (see SetSlotsFocusable).
            orb.FocusMode = FocusModeEnum.None;
            orb.Connect(Control.SignalName.FocusEntered, Callable.From(() => _lastFocusedOrb = orb));
        }
        SlottedRelicSelect.LinkFocus(_slots.Select(s => s.Orb).ToList());
    }

    private void SetSlotsFocusable(bool focusable)
    {
        foreach (var slot in _slots)
            slot.Orb.FocusMode = focusable ? FocusModeEnum.All : FocusModeEnum.None;
    }

    /// <summary> Hide empty orb slots' passive/evoke labels </summary>
    private static void HideOrbValues(NOrb orb)
    {
        orb._labelContainer.Visible = false;
        orb._passiveLabel.Visible = false;
        orb._evokeLabel.Visible = false;
    }

    private static void ShowSlottedRelic(NOrb orb, DiscombobulatorSlottedRelic slotted)
    {
        Node2D? sprite = null;
        try
        {
            sprite = slotted.CreateCustomSprite();
        }
        catch (Exception e)
        {
            Log.Warn($"Slot Relic: {slotted.Id} sprite failed ({e.Message}); using the relic icon only");
        }

        if (sprite == null)
        {
            var texture = ResourceLoader.Load<Texture2D>(slotted.CustomIconPath);
            var size = texture?.GetSize() ?? Vector2.One;
            sprite = new Sprite2D
            {
                Texture = texture,
                Scale = Vector2.One * (FallbackIconSize / Mathf.Max(1f, Mathf.Max(size.X, size.Y)))
            };
        }
        orb._visualContainer.AddChild(sprite);
        sprite.Position = Vector2.Zero;

        orb._labelContainer.Visible = true;
        orb._passiveLabel.Visible = true;
        orb._evokeLabel.Visible = true;
        orb._passiveLabel.SetTextAutoSize(slotted.MaxCooldown.ToString());
        orb._evokeLabel.SetTextAutoSize(slotted.CurrentCooldown.ToString());
    }

    // --- Right: relic grid ---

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
        scroll.AnchorLeft = 0.52f;
        scroll.AnchorRight = 0.95f;
        scroll.AnchorTop = 0.2f;
        scroll.AnchorBottom = 0.82f;
        scroll.OffsetLeft = scroll.OffsetTop = -GlowPadding;
        scroll.OffsetRight = scroll.OffsetBottom = GlowPadding;

        var padding = new MarginContainer
        {
            Name = "RelicGridPadding",
            MouseFilter = MouseFilterEnum.Pass,
            SizeFlagsHorizontal = SizeFlags.ShrinkCenter
        };
        foreach (var side in new[] { "margin_left", "margin_top", "margin_right", "margin_bottom" })
            padding.AddThemeConstantOverride(side, (int)GlowPadding);
        scroll.AddChild(padding);

        var grid = new GridContainer
        {
            Name = "RelicGrid",
            Columns = GridColumns,
            MouseFilter = MouseFilterEnum.Pass
        };
        grid.AddThemeConstantOverride("h_separation", 8);
        grid.AddThemeConstantOverride("v_separation", 8);
        padding.AddChild(grid);

        var relics = _player.Relics.ToList();
        for (int i = 0; i < relics.Count; i++)
        {
            var relic = relics[i];
            bool selectable = SlottedRelicCatalog.IsSlottable(relic);

            var holder = NRelicBasicHolder.Create(relic);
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
            Callable.From(() => CenterInCell(holder)).CallDeferred();

            if (!selectable)
                holder.Modulate = new Color(0.45f, 0.45f, 0.45f);

            var entry = new RelicEntry(i, relic, holder, selectable);
            _relics.Add(entry);
            RelicHolderTips.Set(holder, BuildSlottedTips(relic));
            holder.Connect(NClickableControl.SignalName.Released,
                Callable.From<NClickableControl>(_ => OnRelicPressed(entry)));
            holder.Connect(Control.SignalName.FocusEntered, Callable.From(() => OnHolderFocused(holder)));
        }
    }

    private static void CenterInCell(Control holder)
    {
        if (!IsInstanceValid(holder))
            return;
        holder.Position = (new Vector2(CellSize, CellSize) - holder.Size * holder.Scale) / 2;
    }
    
    private List<IHoverTip> BuildSlottedTips(RelicModel relic)
    {
        if (!SlottedRelicCatalog.IsSlottable(relic))
            return [SlottedRelicCatalog.UnslottableHoverTip];

        return SlottedRelicCatalog.SlottedHoverTip(relic) is { } tip ? [tip] : [];
    }

    // --- Bottom prompt + back button ---
    
    private void BuildPrompt()
    {
        Node? smithScreen = null;
        try
        {
            smithScreen = GD.Load<PackedScene>(SceneHelper.GetScenePath(PromptSourceScene)).Instantiate();
            var container = smithScreen.GetNode<Control>("%BottomText");
            var label = smithScreen.GetNode<MegaRichTextLabel>("%BottomLabel");

            container.GetParent().RemoveChild(container);
            ClearOwner(container);
            AddChild(container);
            _promptLabel = label;
        }
        catch (Exception e)
        {
            Log.Warn("Slot Relic: couldn't create the bottom prompt: " + e.Message);
            _promptLabel = null;
        }
        finally
        {
            smithScreen?.QueueFree();
        }
    }

    /// <summary> Detach the nodes from the Smith scene root. </summary>
    private static void ClearOwner(Node node)
    {
        node.Owner = null;
        foreach (var child in node.GetChildren())
            ClearOwner(child);
    }

    private void UpdatePrompt()
    {
        if (_promptLabel == null || !IsInstanceValid(_promptLabel))
            return;

        string key = _selected == null ? "SLOT_RELIC_SCREEN.choose_relic" : "SLOT_RELIC_SCREEN.choose_slot";
        // Same as NDeckUpgradeSelectScreen._Ready: _infoLabel.Text = prefs.Prompt.GetFormattedText().
        _promptLabel.Text = new LocString(LocTable, key).GetFormattedText();
    }

    private void BuildBackButton()
    {
        try
        {
            _backButton = GD.Load<PackedScene>(BackButtonScenePath).Instantiate<NBackButton>();
            AddChild(_backButton);
            _backButton.Connect(NClickableControl.SignalName.Released,
                Callable.From<NClickableControl>(_ => OnBackPressed()));
            _backButton.Enable();
        }
        catch (Exception e)
        {
            Log.Warn("Slot Relic: couldn't create back button: " + e.Message);
            _backButton = null;
        }
    }

    // --- Interaction ---

    private void OnRelicPressed(RelicEntry entry)
    {
        if (_confirming || _completion.Task.IsCompleted || !entry.Selectable)
            return;

        if (_selected == entry)
        {
            Deselect();
            return;
        }

        Deselect();
        _selected = entry;

        var relicNode = entry.Holder.Relic;
        var source = relicNode.Outline?.Texture != null ? relicNode.Outline : relicNode.Icon;
        
        entry.Glow = new OutlineGlow(this, source, tintSource: false);
        entry.Glow.Start(OutlineGlow.HoverColor);

        foreach (var slot in _slots)
            slot.Target.Activate();
        UpdatePrompt();

        // Keyboard/controller: move to the slots (arrows move between them, Escape goes back to the relic).
        _lastFocusedOrb = null;
        SetSlotsFocusable(true);
        DefaultSlot()?.TryGrabFocus();
    }

    private void Deselect()
    {
        if (_selected == null)
            return;

        var holder = _selected.Holder;
        bool slotHadFocus = _slots.Any(s => s.Orb.HasFocus());

        _selected.Glow?.Stop();
        _selected.Glow = null;
        _selected = null;

        foreach (var slot in _slots)
            slot.Target.Deactivate();
        SetSlotsFocusable(false);
        UpdatePrompt();

        if (slotHadFocus)
            holder.TryGrabFocus();
    }

    private async void OnSlotPressed(int slotIndex)
    {
        if (_confirming || _selected == null || _completion.Task.IsCompleted)
            return;

        var chosen = _selected;
        _confirming = true;
        bool confirmed;
        try
        {
            confirmed = await Confirm(chosen.Relic, _slots[slotIndex].Current);
        }
        catch (Exception e)
        {
            Log.Error("Slot Relic: confirmation failed: " + e);
            confirmed = false;
        }
        finally
        {
            _confirming = false;
        }

        if (confirmed && _selected == chosen)
            Complete(new SlotRelicChoice(chosen.Index, slotIndex));
    }

    /// <summary> Yes/no popup (base-game NGenericPopup in the modal container). </summary>
    private static async Task<bool> Confirm(RelicModel relic, DiscombobulatorSlottedRelic? replacing)
    {
        var popup = NGenericPopup.Create();
        var modals = NModalContainer.Instance;
        if (popup == null || modals == null)
            return true;

        modals.Add(popup, true);

        string prefix = replacing == null ? "SLOT_RELIC_CONFIRM" : "SLOT_RELIC_SWAP_CONFIRM";
        var title = new LocString(LocTable, prefix + ".title");
        var body = new LocString(LocTable, prefix + ".description");
        body.Add("Relic", relic.Title.GetFormattedText());
        if (replacing != null)
            body.Add("Slotted", SlottedRelicCatalog.RelicTitle(replacing).GetFormattedText());

        return await popup.WaitForConfirmation(
            body,
            title,
            new LocString(LocTable, "SLOT_RELIC_CONFIRM.no"),
            new LocString(LocTable, "SLOT_RELIC_CONFIRM.yes"));
    }

    private void OnBackPressed()
    {
        if (_confirming || _completion.Task.IsCompleted)
            return;

        if (_selected != null)
            Deselect();
        else if (_slots.Any(s => s.Orb.HasFocus()))
            FocusRelics();
        else
            Complete(null);
    }

    // --- Section toggle (keyboard/controller) ---

    private bool SlotsFocusable => _slots.Any(s => s.Orb.FocusMode == FocusModeEnum.All);

    private void OnHolderFocused(Control holder)
    {
        _lastFocusedHolder = holder;
        // Back in the grid without a relic picked: the slots were only open for a look, so close them again.
        if (_selected == null)
            SetSlotsFocusable(false);
    }

    /// <summary>
    /// Tab right swaps focus between the relic grid and the slots. Without a relic picked the slots are only for
    /// reading their tips (Space does nothing there); Escape or tab right goes back to the grid.
    /// </summary>
    private void ToggleSection()
    {
        if (_confirming || _completion.Task.IsCompleted)
            return;

        if (_slots.Any(s => s.Orb.HasFocus()))
            FocusRelics();
        else
            FocusSlots();
    }

    private void FocusSlots()
    {
        SetSlotsFocusable(true);
        (_lastFocusedOrb ?? DefaultSlot())?.TryGrabFocus();
    }

    private void FocusRelics() =>
        (_selected?.Holder ?? _lastFocusedHolder ?? _relics.FirstOrDefault(r => r.Selectable)?.Holder
            ?? _relics.FirstOrDefault()?.Holder)?.TryGrabFocus();

    private void BuildToggleIcon()
    {
        try
        {
            _toggleIcon = GD.Load<PackedScene>(HotkeyIconScenePath).Instantiate<NHotkeyIcon>();
            _toggleIcon.Name = "SectionToggleIcon";
            _toggleIcon.MouseFilter = MouseFilterEnum.Ignore;
            AddChild(_toggleIcon);
            // Between the slots (left) and the relic grid (right).
            _toggleIcon.AnchorLeft = _toggleIcon.AnchorRight = 0.46f;
            _toggleIcon.AnchorTop = _toggleIcon.AnchorBottom = 0.5f;
        }
        catch (Exception e)
        {
            Log.Warn("Slot Relic: couldn't create the section toggle icon: " + e.Message);
            _toggleIcon = null;
            return;
        }

        if (NControllerManager.Instance is { } controllers)
        {
            controllers.Connect(NControllerManager.SignalName.MouseDetected, Callable.From(UpdateToggleIcon));
            controllers.Connect(NControllerManager.SignalName.ControllerDetected, Callable.From(UpdateToggleIcon));
        }
        NInputManager.Instance?.Connect(NInputManager.SignalName.InputRebound, Callable.From(UpdateToggleIcon));
        UpdateToggleIcon();
    }

    /// <summary> Same as the Settings tab icons: only shown with a controller or in keyboard-only mode. </summary>
    private void UpdateToggleIcon()
    {
        if (_toggleIcon == null || !IsInstanceValid(_toggleIcon))
            return;

        _toggleIcon.Visible = NControllerManager.Instance?.IsUsingDirectionalNavigation ?? false;
        _toggleIcon.UpdateInput(ToggleHotkey);
    }

    private void Complete(SlotRelicChoice? choice)
    {
        if (_completion.Task.IsCompleted)
            return;

        _selected?.Glow?.Stop();
        foreach (var slot in _slots)
            slot.Target.Deactivate();
        _backButton?.Disable();
        _completion.TrySetResult(choice);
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