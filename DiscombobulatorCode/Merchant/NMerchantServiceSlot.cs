using Discombobulator.DiscombobulatorCode.Extensions;
using Godot;
using HarmonyLib;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Commands;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Merchant;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Rooms;
using MegaCrit.Sts2.Core.Nodes.Screens.ScreenContext;
using MegaCrit.Sts2.Core.Nodes.Screens.Shops;
using MegaCrit.Sts2.Core.Random;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.Merchant;

/// <summary>
/// Coin for a <see cref="MerchantServiceEntry"/>, shown in the merchant room above the merchant (not on his rug).
/// Built from the game's Card Removal scene (coin, shadow, hitbox and cost label) with the coin textures and
/// animations swapped for the service's own; hover, click and purchase feedback mirror <c>NMerchantSlot</c>.
/// </summary>
public partial class NMerchantServiceSlot : Control
{
    private const string TemplateScenePath = "res://scenes/merchant/merchant_card_removal.tscn";
    private const string EdgeOnFramePath = "res://images/rooms/merchant_room/card_removal_02.png";

    private const string AvailableAnimation = "Available";
    private const string UsedAnimation = "Used";
    private const string UnavailableAnimation = "Unavailable";

    private static readonly Vector2 SmallScale = Vector2.One * 0.65f;
    private static readonly Vector2 HoverScale = Vector2.One * 0.8f;

    private MerchantServiceEntry _entry = null!;
    private NMerchantRoom _room = null!;
    private NMerchantServiceRow _row = null!;
    private Sprite2D _visual = null!;
    private AnimationPlayer _animator = null!;
    private NClickableControl _hitbox = null!;
    private Control _costContainer = null!;
    private MegaLabel _costLabel = null!;
    private Tween? _hoverTween;
    private Tween? _wiggleTween;
    private float _visualX;
    private bool _usedShown;
    private bool _isHovered;
    private bool _pressed;

    /// <summary> Builds the coin for <paramref name="entry"/>. Add it to the tree, then call <see cref="Fill"/>. </summary>
    public static NMerchantServiceSlot Create(MerchantServiceEntry entry)
    {
        var template = GD.Load<PackedScene>(TemplateScenePath).Instantiate<Control>();
        var slot = new NMerchantServiceSlot
        {
            Name = "MerchantService_" + entry.ImageName,
            _entry = entry,
            CustomMinimumSize = template.CustomMinimumSize,
            Size = template.Size,
            Scale = SmallScale,
            FocusMode = FocusModeEnum.All,
            MouseFilter = MouseFilterEnum.Ignore
        };

        foreach (var child in template.GetChildren())
        {
            template.RemoveChild(child);
            slot.AddChild(child);
            SetOwnerRecursive(child, slot);
        }
        template.QueueFree();

        slot.BuildAnimations();
        return slot;
    }

    private static void SetOwnerRecursive(Node node, Node owner)
    {
        node.Owner = owner;
        foreach (var child in node.GetChildren())
            SetOwnerRecursive(child, owner);
    }

    private Texture2D Frame(string frame) =>
        GD.Load<Texture2D>($"ui/merchant/{_entry.ImageName}_{frame}.png".ImagePath());

    private void BuildAnimations()
    {
        var available = Frame("00");
        var library = new AnimationLibrary();
        library.AddAnimation(AvailableAnimation, TextureAnimation(0.001f, (0f, available)));
        library.AddAnimation(UnavailableAnimation, TextureAnimation(0.001f, (0f, Frame("05"))));
        // Same timing as the game's Card Removal "Used" flip.
        library.AddAnimation(UsedAnimation, TextureAnimation(0.8f,
            (0f, available),
            (0.466667f, available),
            (0.533333f, Frame("01")),
            (0.6f, GD.Load<Texture2D>(EdgeOnFramePath)),
            (0.666667f, Frame("04")),
            (0.733333f, Frame("05"))));

        var animator = GetNode<AnimationPlayer>("Animation");
        foreach (var name in animator.GetAnimationLibraryList())
            animator.RemoveAnimationLibrary(name);
        animator.AddAnimationLibrary("", library);

        var visual = GetNode<Sprite2D>("Visual");
        visual.Texture = available;
        if (visual.GetNodeOrNull<Sprite2D>("Visual2") is { } shadow)
            shadow.Texture = available;
    }

    private static Animation TextureAnimation(float length, params (float Time, Texture2D Texture)[] keys)
    {
        var animation = new Animation { Length = length, Step = 0.0666667f };
        int track = animation.AddTrack(Animation.TrackType.Value);
        animation.TrackSetPath(track, "Visual:texture");
        animation.ValueTrackSetUpdateMode(track, Animation.UpdateMode.Discrete);
        foreach (var (time, texture) in keys)
            animation.TrackInsertKey(track, time, texture);
        return animation;
    }

    public override void _Ready()
    {
        _visual = GetNode<Sprite2D>("%Visual");
        _visualX = _visual.Position.X;
        _animator = GetNode<AnimationPlayer>("%Animation");
        _hitbox = GetNode<NClickableControl>("%Hitbox");
        _costContainer = GetNode<Control>("Cost");
        _costLabel = GetNode<MegaLabel>("%CostLabel");

        Connect(Control.SignalName.FocusEntered, Callable.From(OnFocus));
        Connect(Control.SignalName.FocusExited, Callable.From(OnUnfocus));
        _hitbox.Connect(Control.SignalName.MouseEntered, Callable.From(OnFocus));
        _hitbox.Connect(Control.SignalName.MouseExited, Callable.From(OnUnfocus));
        // The hitbox is a bare NClickableControl, which never wires up its Released signal (its subclasses do),
        // so listen to the raw press/release like NMerchantSlot.
        _hitbox.Connect(NClickableControl.SignalName.MousePressed, Callable.From<InputEvent>(_ => _pressed = true));
        _hitbox.Connect(NClickableControl.SignalName.MouseReleased, Callable.From<InputEvent>(OnMouseReleased));
    }

    private void OnMouseReleased(InputEvent inputEvent)
    {
        bool wasPressed = _pressed;
        _pressed = false;
        if (wasPressed && _isHovered && inputEvent is InputEventMouseButton { ButtonIndex: MouseButton.Left })
            Select();
    }

    /// <summary> Whether keyboard/controller focus can land here: used coins are skipped. </summary>
    public bool IsFocusable => !_entry.Used;

    public void Fill(NMerchantRoom room, NMerchantServiceRow row)
    {
        _room = room;
        _row = row;
        _entry.Player.GoldChanged += UpdateVisual;
        _entry.EntryUpdated += UpdateVisual;
        _entry.PurchaseFailed += OnPurchaseFailed;
        _entry.PurchaseCompleted += OnPurchaseCompleted;
        UpdateVisual();
    }

    public override void _ExitTree()
    {
        _hoverTween?.Kill();
        _wiggleTween?.Kill();
        if (_room == null)
            return;

        _entry.Player.GoldChanged -= UpdateVisual;
        _entry.EntryUpdated -= UpdateVisual;
        _entry.PurchaseFailed -= OnPurchaseFailed;
        _entry.PurchaseCompleted -= OnPurchaseCompleted;
    }

    public override void _GuiInput(InputEvent inputEvent)
    {
        if (inputEvent.IsActionPressed(MegaInput.select))
        {
            Select();
            GetViewport().SetInputAsHandled();
        }
    }

    /// <summary> Only usable while the room itself is the active screen (not while the rug or an overlay is open). </summary>
    private bool IsInteractable =>
        IsInstanceValid(_room) && ActiveScreenContext.Instance.IsCurrent(_room) && !_room.Inventory.IsOpen;

    private async void Select()
    {
        if (!IsInteractable)
            return;

        ClearHoverTip();
        await RunManager.Instance.MerchantSynchronizer.PurchaseLocalEntry(_entry);
        if (IsInstanceValid(this) && _isHovered && !_usedShown)
            CreateHoverTip();
    }

    private void OnFocus()
    {
        if (!IsInteractable)
            return;

        _isHovered = true;
        _hoverTween?.Kill();
        _hoverTween = CreateTween();
        _hoverTween.TweenProperty(this, "scale", HoverScale, 0.05);
        CreateHoverTip();
    }

    private void OnUnfocus()
    {
        _isHovered = false;
        _hoverTween?.Kill();
        _hoverTween = CreateTween();
        _hoverTween.TweenProperty(this, "scale", SmallScale, 0.5).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Expo);
        ClearHoverTip();
    }

    private void UpdateVisual()
    {
        if (_usedShown)
            return;

        if (_entry.Used)
        {
            _usedShown = true;
            _hitbox.MouseFilter = MouseFilterEnum.Ignore;
            _animator.Play(UsedAnimation);
            _costContainer.Visible = false;
            bool hadFocus = HasFocus();
            FocusMode = FocusModeEnum.None;
            ClearHoverTip();
            _row.UpdateNavigation();
            // Losing focus mode drops focus; move it to the nearest coin (or back to the room).
            if (hadFocus)
                ActiveScreenContext.Instance.FocusOnDefaultControl();
        }
        else if (!_entry.IsAvailable)
        {
            // Nothing to use it on yet (it can become available after buying a relic). Stays hoverable so the tip says why.
            _animator.Play(UnavailableAnimation);
            _costContainer.Visible = false;
        }
        else
        {
            _animator.Play(AvailableAnimation);
            _costContainer.Visible = true;
            _costLabel.SetTextAutoSize(_entry.Cost.ToString());
            _costLabel.Modulate = _entry.EnoughGold ? StsColors.cream : StsColors.red;
        }
    }

    private void OnPurchaseCompleted(PurchaseStatus status, MerchantEntry _)
    {
        UpdateVisual();
        SfxCmd.Play("event:/sfx/npcs/merchant/merchant_thank_yous");
        PlayMerchantLine(status);
    }

    private void OnPurchaseFailed(PurchaseStatus status)
    {
        if (status == PurchaseStatus.Success)
            return;

        _wiggleTween?.Kill();
        _wiggleTween = CreateTween();
        _wiggleTween.TweenMethod(Callable.From<float>(Wiggle), 0f, 2f, 0.4).SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Quad);
        SfxCmd.Play("event:/sfx/npcs/merchant/merchant_dissapointment");
        PlayMerchantLine(status);
    }

    private void PlayMerchantLine(PurchaseStatus status)
    {
        if (IsInstanceValid(_room) && _room._dialogue is { } dialogue)
            _room.MerchantButton.PlayDialogue(Rng.Chaotic.NextItem(dialogue.GetPurchaseSuccessLines(status)));
    }

    private void Wiggle(float progress)
    {
        var position = _visual.Position;
        position.X = _visualX + Mathf.Sin(progress * Mathf.Pi * 2f) * 10f;
        _visual.Position = position;
    }

    private void CreateHoverTip()
    {
        var tipSet = NHoverTipSet.CreateAndShow(this, new HoverTip(_entry.Title, _entry.Description));
        if (tipSet == null)
            return;

        // Tip below the coin row so it doesn't cover the other coins.
        var scale = GetGlobalTransform().Scale / Scale * HoverScale;
        var hitboxRect = new Rect2(GlobalPosition + _hitbox.Position * scale, _hitbox.Size * scale);
        tipSet.GlobalPosition = new Vector2(hitboxRect.Position.X, hitboxRect.End.Y);
    }

    private void ClearHoverTip() => NHoverTipSet.Remove(this);
}

/// <summary>
/// The row of service coins above the merchant, and its keyboard/controller navigation. The merchant room itself
/// holds focus (Space opens the rug, Enter proceeds); pressing up moves focus to the left-most coin, left/right
/// wrap along the row, and down goes back to the room. Used coins are skipped; unavailable ones stay focusable so
/// their tip can say why.
/// </summary>
public partial class NMerchantServiceRow : Control
{
    // Relative to the screen centre, like the merchant button (offsets 246..516 x, -72..258 y).
    private static readonly Vector2 RowCenter = new(381, -250);
    private const float Spacing = 200f;

    private readonly List<NMerchantServiceSlot> _coins = [];
    private NMerchantRoom _room = null!;
    private NMerchantServiceSlot? _lastFocused;

    public static void AddTo(NStandardMerchantRoom room, IReadOnlyList<MerchantServiceEntry> entries)
    {
        var row = new NMerchantServiceRow { Name = "MerchantServices", MouseFilter = MouseFilterEnum.Ignore, _room = room };
        room.AddChild(row);
        // Above the scene (merchant) but below the proceed button and the rug.
        if (room.GetNodeOrNull("SceneContainer") is { } scene)
            room.MoveChild(row, scene.GetIndex() + 1);
        row.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);

        for (int i = 0; i < entries.Count; i++)
        {
            var coin = NMerchantServiceSlot.Create(entries[i]);
            row.AddChild(coin);
            coin.Position = RowCenter + new Vector2((i - (entries.Count - 1) / 2f) * Spacing, 0);
            row._coins.Add(coin);
            coin.Connect(Control.SignalName.FocusEntered, Callable.From(() => row._lastFocused = coin));
            coin.Fill(room, row);
        }

        // Back on the room (down from a coin, or after the rug closes): start from the left again next time.
        room.Connect(Control.SignalName.FocusEntered, Callable.From(() => row._lastFocused = null));
        row.UpdateNavigation();
    }

    public static NMerchantServiceRow? Of(NMerchantRoom room) => room.GetNodeOrNull<NMerchantServiceRow>("MerchantServices");

    /// <summary> Re-links the focus neighbours, skipping used coins. Call when a coin is used. </summary>
    public void UpdateNavigation()
    {
        var focusable = _coins.Where(c => c.IsFocusable).ToList();
        _room.FocusNeighborTop = (focusable.FirstOrDefault() ?? (Control)_room).GetPath();

        for (int i = 0; i < focusable.Count; i++)
        {
            var coin = focusable[i];
            coin.FocusNeighborLeft = focusable[Mathf.PosMod(i - 1, focusable.Count)].GetPath();
            coin.FocusNeighborRight = focusable[Mathf.PosMod(i + 1, focusable.Count)].GetPath();
            coin.FocusNeighborTop = coin.GetPath();
            coin.FocusNeighborBottom = _room.GetPath();
        }
    }

    /// <summary>
    /// The coin to return focus to (e.g. after the relic pick screen closes): the last focused coin, or the nearest
    /// focusable one if it was just used. Null when focus wasn't on the coins, so the room keeps its default.
    /// </summary>
    public Control? DefaultFocusedControl
    {
        get
        {
            if (_lastFocused is not { } last || !IsInstanceValid(last))
                return null;
            if (last.IsFocusable)
                return last;
            return _coins.Where(c => c.IsFocusable).MinBy(c => Mathf.Abs(c.Position.X - last.Position.X));
        }
    }
}

[HarmonyPatch(typeof(NStandardMerchantRoom), nameof(NStandardMerchantRoom._Ready))]
public static class MerchantServiceRoomPatch
{
    [HarmonyPostfix]
    public static void Postfix(NStandardMerchantRoom __instance)
    {
        if (__instance.Inventory?.Inventory is not { } inventory)
            return;

        var entries = inventory.ServiceEntries().ToList();
        if (entries.Count > 0)
            NMerchantServiceRow.AddTo(__instance, entries);
    }
}

/// <summary>
/// The rug subscribes its purchase handling (thank-you sound and its dialogue box) to every entry; the box sits where
/// it fits the open rug, so for the coins it points at nothing. Detach it from service entries, whose coin plays the
/// merchant's own bubble instead.
/// </summary>
[HarmonyPatch(typeof(NMerchantInventory), nameof(NMerchantInventory.SubscribeToEntries))]
public static class MerchantServiceDialoguePatch
{
    [HarmonyPostfix]
    public static void Postfix(NMerchantInventory __instance)
    {
        if (__instance.Inventory is not { } inventory)
            return;

        foreach (var entry in inventory.ServiceEntries())
        {
            entry.PurchaseCompleted -= __instance.OnPurchaseCompleted;
            entry.PurchaseFailed -= __instance._merchantDialogue.ShowForPurchaseAttempt;
        }
    }
}

/// <summary> When the room gets focus back (e.g. an overlay closed) while the player was on the coins, keep them there. </summary>
[HarmonyPatch(typeof(NMerchantRoom), nameof(NMerchantRoom.DefaultFocusedControl), MethodType.Getter)]
public static class MerchantServiceDefaultFocusPatch
{
    [HarmonyPostfix]
    public static void Postfix(NMerchantRoom __instance, ref Control __result)
    {
        if (NMerchantServiceRow.Of(__instance)?.DefaultFocusedControl is { } coin)
            __result = coin;
    }
}
