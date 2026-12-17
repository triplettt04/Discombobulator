using Discombobulator.DiscombobulatorCode.Analytics;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Godot;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.GameActions;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Multiplayer.Game;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Multiplayer;
using MegaCrit.Sts2.Core.Nodes.Orbs;
using MegaCrit.Sts2.Core.Nodes.Relics;
using MegaCrit.Sts2.Core.Nodes.Screens.Map;
using MegaCrit.Sts2.Core.Nodes.Screens.Overlays;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs;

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
    private const float GlowPadding = 32f;
    

    private sealed class RelicEntry(int index, RelicModel relic, NRelicBasicHolder holder)
    {
        public readonly int Index = index;
        public readonly RelicModel Relic = relic;
        public readonly NRelicBasicHolder Holder = holder;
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
    /// Choosing a relic: the last focused relic, else the first one.
    /// Choosing a slot: the last focused slot, else the first empty one.
    /// </summary>
    public Control? DefaultFocusedControl =>
        _selected != null
            ? _lastFocusedOrb ?? DefaultSlot()
            : SlotsFocusable ? _lastFocusedOrb ?? DefaultSlot()
            : _lastFocusedHolder ?? _relics.FirstOrDefault()?.Holder ?? (Control?)_backButton;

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

    public static async Task<bool> Choose(Player player)
    {
        var synchronizer = RunManager.Instance.PlayerChoiceSynchronizer;
        uint choiceId = synchronizer.ReserveChoiceId(player);

        List<int> indexes;
        if (LocalContext.IsMe(player) && RunManager.Instance.NetService.Type != NetGameType.Replay)
        {
            SlotRelicChoice? choice = null;
            try
            {
                choice = await Show(player);
            }
            catch (Exception e)
            {
                Log.Error("Slot Relic screen failed: " + e);
            }
            indexes = choice is { } c ? [c.RelicIndex, c.SlotIndex] : [];
            synchronizer.SyncLocalChoice(player, choiceId, PlayerChoiceResult.FromIndexes(indexes));
        }
        else
        {
            indexes = (await synchronizer.WaitForRemoteChoice(player, choiceId)).AsIndexes();
        }
        
        var offered = player.Relics.Where(SlottedRelicCatalog.IsSlottable).ToList();
        var slottedBefore = SlottedRelicCatalog.SlottedIds(player).ToList();
        int emptySlots = Math.Max(0, SlottedRelicCatalog.SlotCount(player) - slottedBefore.Count);
        var room = player.RunState.CurrentRoom;

        bool slotted = indexes.Count == 2 && TrySlot(indexes[0], indexes[1], player);
        ModelId? replaced = slotted && indexes[1] < slottedBefore.Count ? slottedBefore[indexes[1]] : null;
        ModAnalytics.SlotScreenShown(player, offered, slottedBefore, emptySlots, slotted, replaced, room);

        if (!slotted)
            return false;
        
        if (player.RunState.CurrentRoom is RestSiteRoom)
            SlottedRelicRestSiteSingleton.MarkJustSlotted(player);
        // The relic swapped out may have been upgraded while slotted.
        await Relics.RelicUpgrades.RunUpgradeEffects(player);
        return true;
    }
    
    public static async Task<SlotRelicChoice?> Show(Player player)
    {
        var stack = NOverlayStack.Instance;
        if (stack == null)
        {
            Log.Warn("Slot Relic: no overlay stack, cancelling");
            return null;
        }
        
        var map = NMapScreen.Instance;
        bool reopenMap = map is { IsOpen: true };
        if (reopenMap)
            map!.Close();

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
            if (reopenMap && IsInstanceValid(map))
                map!.Open(isOpenedFromTopBar: true);
        }
    }
    
    /// <summary> Puts the chosen relic's slotted version in the slot, swapping out what was there. </summary>
    private static bool TrySlot(int relicIndex, int slotIndex, Player player)
    {
        var relics = player.Relics.ToList();
        if (relicIndex < 0 || relicIndex >= relics.Count ||
            slotIndex < 0 || slotIndex >= SlottedRelicCatalog.SlotCount(player))
        {
            Log.Warn($"Slot Relic: invalid choice relic={relicIndex} slot={slotIndex}");
            return false;
        }

        var relic = relics[relicIndex];
        if (!SlottedRelicCatalog.IsSlottable(relic))
        {
            Log.Warn($"Slot Relic: {relic.Id} can't be slotted");
            return false;
        }

        var ids = SlottedRelicCatalog.SlottedIds(player);
        ModelId? replacedId = null;
        if (slotIndex < ids.Count)
        {
            replacedId = ids[slotIndex];
            ids[slotIndex] = relic.Id;
            SlottedRelicCatalog.ReturnToRelics(player, replacedId);
        }
        else
        {
            ids.Add(relic.Id);
        }

        SlottedRelicCatalog.TakeFromRelics(player, relic);

        SlottedRelicsSpire.SlottedRelics[player] = ids;
        if (player.RunState.CurrentRoom is RestSiteRoom)
            SlottedRelicRestSiteTally.Record(player, relic.Id);
        ModAnalytics.Slotted(player, relic, replacedId, player.RunState.CurrentRoom);
        return true;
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
            entry.Glow?.Stop();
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
        var lineup = SlottedRelicLineup.Build(this, _player, new Vector2(0.24f, 0.74f));
        for (int i = 0; i < lineup.Count; i++)
        {
            var (orb, current) = lineup[i];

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
            if (!SlottedRelicCatalog.IsSlottable(relic))
                continue;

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

            var entry = new RelicEntry(i, relic, holder);
            _relics.Add(entry);
            NodeHoverTips.Set(holder, [SlottedRelicTips.ForRelic(relic), relic.HoverTip]);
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
            ClearOwner(container, smithScreen);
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

    /// <summary>
    /// Detach the nodes from the Smith scene root. Nodes inside instanced sub-scenes keep their own owner: their
    /// scripts find %Unique children through it.
    /// </summary>
    private static void ClearOwner(Node node, Node oldOwner)
    {
        if (node.Owner == oldOwner)
            node.Owner = null;
        foreach (var child in node.GetChildren())
            ClearOwner(child, oldOwner);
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
        if (_confirming || _completion.Task.IsCompleted)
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
        (_selected?.Holder ?? _lastFocusedHolder ?? _relics.FirstOrDefault()?.Holder)?.TryGrabFocus();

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