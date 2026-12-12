using Discombobulator.DiscombobulatorCode.Extensions;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Godot;
using MegaCrit.Sts2.addons.mega_text;
using MegaCrit.Sts2.Core.Assets;
using MegaCrit.Sts2.Core.Combat;
using MegaCrit.Sts2.Core.ControllerInput;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.HoverTips;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using MegaCrit.Sts2.Core.Nodes.TopBar;
using MegaCrit.Sts2.Core.TestSupport;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// Top bar button (left of the map button) that opens <see cref="SlottedRelicViewScreen"/>. Only shown outside
/// combat, and only for players who can slot relics. Built in code to match the deck button's scene.
/// <para>
/// Hotkey: <see cref="MegaInput.viewDrawPile"/> (A, also A in keyboard-only mode; LT on controller). Outside combat
/// nothing else in a run uses it except the Crystal Sphere event, which takes priority while it's open (anything
/// registered later wins). In combat it views the draw pile, and this button ignores it there. The button
/// re-registers when combat ends, since the old combat's draw pile button still holds the key until the next room.
/// </para>
/// </summary>
public partial class SlottedRelicsTopBarButton : NTopBarButton
{
    public const string NodeName = "DiscombobulatorSlottedRelicsButton";

    private const string HsvShaderPath = "res://shaders/hsv.gdshader";
    private const string HotkeyIconScenePath = "res://scenes/ui/hotkey_icon.tscn";
    private const string CountFontPath = "res://themes/kreon_regular_glyph_space_one.tres";
    public const string CountLabelName = "SlottedRelicCount";

    /// <summary> The deck count uses 28; "X/Y" is wider, so it is smaller to cover less of the icon. </summary>
    private const int CountFontSize = 23;

    private const string LocTable = "static_hover_tips";
    private const string LocKey = "DISCOMBOBULATOR-SLOTTED_RELICS_BUTTON";

    public static readonly StringName Hotkey = MegaInput.viewDrawPile;

    private static string IconPath => "ui/top_bar/slotted_relics.png".ImagePath();

    /// <summary> The relic bar's flash (NRelicInventoryHolder.DoFlash): 3 additive copies of the icon that grow and fade. </summary>
    private static string FlashScenePath => SceneHelper.GetScenePath("vfx/relic_inventory_flash_vfx");

    private const float IconDisplaySize = 72f;

    private Player _player = null!;
    private NCapstoneContainer? _capstones;
    private Tween? _bumpTween;
    private Tween? _countBumpTween;
    private MegaLabel? _countLabel;

    /// <summary> Slotted / slot counts last shown on the label; -1 until first shown. </summary>
    private int _shownSlotted = -1;
    private int _shownSlots = -1;

    /// <summary> Slot count when last available; -1 until first seen, so a run load doesn't flash. </summary>
    private int _lastSlotCount = -1;

    /// <summary> The button in the current run's top bar, if it's there. </summary>
    public static SlottedRelicsTopBarButton? Instance =>
        NRun.Instance?.GlobalUi.TopBar.Deck.GetParent()?.GetNodeOrNull<SlottedRelicsTopBarButton>(NodeName);

    protected override string[] Hotkeys => [Hotkey];

    /// <summary> Builds the button and its children (same layout as top_bar_deck_button.tscn). </summary>
    public static SlottedRelicsTopBarButton Create(Player player)
    {
        var button = new SlottedRelicsTopBarButton
        {
            Name = NodeName,
            _player = player,
            CustomMinimumSize = new Vector2(80, 80),
            PivotOffset = new Vector2(40, 40),
            MouseFilter = MouseFilterEnum.Stop
        };

        var holder = new Control { Name = "Control", MouseFilter = MouseFilterEnum.Ignore };
        button.AddChild(holder);
        holder.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var icon = new TextureRect
        {
            Name = "Icon",
            Texture = ResourceLoader.Load<Texture2D>(IconPath),
            CustomMinimumSize = new Vector2(72, 72),
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            PivotOffset = new Vector2(36, 34),
            MouseFilter = MouseFilterEnum.Ignore
        };
        // NTopBarButton animates the icon's "v" (brightness) on hover/press.
        if (ResourceLoader.Load<Shader>(HsvShaderPath) is { } hsv)
        {
            var material = new ShaderMaterial { Shader = hsv };
            material.SetShaderParameter("h", 1f);
            material.SetShaderParameter("s", 1f);
            material.SetShaderParameter("v", 1f);
            icon.Material = material;
        }
        holder.AddChild(icon);
        SetCentered(icon, -36, -36, 36, 36);

        try
        {
            var hotkeyIcon = GD.Load<PackedScene>(HotkeyIconScenePath).Instantiate<NHotkeyIcon>();
            hotkeyIcon.Name = "HotkeyIcon";
            button.AddChild(hotkeyIcon);
            SetCentered(hotkeyIcon, -48, -1, 0, 47);
            hotkeyIcon.Scale = Vector2.One * 0.62f;
        }
        catch (Exception e)
        {
            Log.Warn("Slotted relics button: couldn't create the hotkey icon: " + e.Message);
        }

        button.AddChild(CreateCountLabel());

        return button;
    }

    /// <summary>
    /// "X/Y" in the bottom-right corner, styled like the deck button's DeckCardCount. It's wider than the deck's
    /// (which only fits "99") and shrinks its font to fit, for counts like "10/10".
    /// </summary>
    private static MegaLabel CreateCountLabel()
    {
        var label = new MegaLabel
        {
            Name = CountLabelName,
            MouseFilter = MouseFilterEnum.Ignore,
            HorizontalAlignment = HorizontalAlignment.Right,
            VerticalAlignment = VerticalAlignment.Bottom,
            AutoSizeEnabled = true,
            MinFontSize = 14,
            MaxFontSize = CountFontSize,
            Text = ""
        };
        // MegaLabel asserts it has a font override when it enters the tree, so set it first. This is the deck
        // count's font: Kreon regular with 1px glyph spacing.
        if (ResourceLoader.Load<Font>(CountFontPath) is { } font)
            label.AddThemeFontOverride(ThemeConstants.Label.Font, font);
        label.AddThemeFontSizeOverride(ThemeConstants.Label.FontSize, CountFontSize);
        label.AddThemeColorOverride(ThemeConstants.Label.FontColor, new Color(1f, 0.964706f, 0.886275f));
        label.AddThemeColorOverride(ThemeConstants.Label.FontShadowColor, new Color(0f, 0f, 0f, 0.12549f));
        label.AddThemeColorOverride(ThemeConstants.Label.FontOutlineColor, new Color(0.0980392f, 0.160784f, 0.188235f));
        label.AddThemeConstantOverride("shadow_offset_x", 4);
        label.AddThemeConstantOverride("shadow_offset_y", 3);
        label.AddThemeConstantOverride(ThemeConstants.Label.OutlineSize, 10);   // the deck count has 12 at size 28
        label.AddThemeConstantOverride("shadow_outline_size", 0);

        // Bottom-right anchored like DeckCardCount (offsets -37,-36 .. -4,0): wider to the left, and shorter for the smaller font.
        label.AnchorLeft = label.AnchorRight = label.AnchorTop = label.AnchorBottom = 1f;
        label.OffsetLeft = -72;
        label.OffsetTop = -31;
        label.OffsetRight = -4;
        label.OffsetBottom = 0;
        label.GrowHorizontal = label.GrowVertical = GrowDirection.Begin;
        return label;
    }

    private static void SetCentered(Control control, float left, float top, float right, float bottom)
    {
        control.AnchorLeft = control.AnchorRight = control.AnchorTop = control.AnchorBottom = 0.5f;
        control.OffsetLeft = left;
        control.OffsetTop = top;
        control.OffsetRight = right;
        control.OffsetBottom = bottom;
        control.GrowHorizontal = control.GrowVertical = GrowDirection.Both;
    }

    public override void _Ready()
    {
        InitTopBarButton();
        _countLabel = GetNodeOrNull<MegaLabel>(CountLabelName);
        Visible = IsAvailable;
        if (Visible)
            UpdateCount();
    }

    /// <summary> Keeps the open/closed animation in sync however the screen closes (back button, another capstone). </summary>
    public void Initialize(NCapstoneContainer? capstones)
    {
        _capstones = capstones;
        _capstones?.Connect(NCapstoneContainer.SignalName.Changed, Callable.From(UpdateScreenOpen));
    }

    public override void _ExitTree()
    {
        base._ExitTree();
        if (_capstones != null && IsInstanceValid(_capstones))
            _capstones.Disconnect(NCapstoneContainer.SignalName.Changed, Callable.From(UpdateScreenOpen));
    }

    protected override void GetControllerIconNode() => _hotkeyIcon = GetNodeOrNull<NHotkeyIcon>("HotkeyIcon");

    private static bool InCombat => CombatManager.Instance is { } combat && (combat.IsInProgress || combat.IsStarting);

    /// <summary> Outside combat, for a player who can slot relics. </summary>
    private bool IsAvailable => !InCombat && SlottedRelicCatalog.CanSlot(_player);

    private bool _wasAvailable;

    public override void _Process(double delta)
    {
        bool available = IsAvailable;
        if (Visible != available)
            Visible = available;

        // The combat room's draw pile button keeps its A binding after combat ends (until the next room), and it
        // registered after this button, so it would win. Re-register on top whenever the button becomes available.
        // Anything registered later (the next combat's draw pile, Crystal Sphere) still takes priority.
        if (available && !_wasAvailable)
        {
            UnregisterHotkeys();
            RegisterHotkeys();
        }
        _wasAvailable = available;
        if (!available && IsOpen())
            NCapstoneContainer.Instance?.Close();

        // Flash when a slot is gained (merchant, Expansion Module, Relic Fence, ...). Only checked while shown, so
        // a slot gained while hidden flashes when the button comes back. Losing slots doesn't flash.
        if (available)
        {
            int slots = SlottedRelicCatalog.SlotCount(_player);
            if (_lastSlotCount >= 0 && slots > _lastSlotCount)
                Flash();
            _lastSlotCount = slots;
            UpdateCount();
        }
    }

    /// <summary>
    /// Shows "slotted/slots". Nothing raises an event when a relic is slotted or a slot is gained/lost, so this is
    /// checked every frame and only touches the label when a number changes. Pops the label (like the deck count)
    /// when the slotted count goes up.
    /// </summary>
    private void UpdateCount()
    {
        if (_countLabel == null)
            return;

        int slots = SlottedRelicCatalog.SlotCount(_player);
        int slotted = SlottedRelicCatalog.SlottedIds(_player).Count;
        if (slotted == _shownSlotted && slots == _shownSlots)
            return;

        if (_shownSlotted >= 0 && slotted > _shownSlotted)
        {
            _countBumpTween?.Kill();
            _countLabel.PivotOffset = _countLabel.Size * 0.5f;
            _countBumpTween = CreateTween();
            _countBumpTween.TweenProperty(_countLabel, "scale", Vector2.One, 0.5).From(Vector2.One * 1.5f)
                .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Expo);
        }

        _shownSlotted = slotted;
        _shownSlots = slots;
        _countLabel.SetTextAutoSize($"{slotted}/{slots}");
    }

    /// <summary> The relic bar's flash on the icon, plus a bump. </summary>
    public void Flash()
    {
        Bump();
        if (TestMode.IsOn || NRun.Instance?.GlobalUi.AboveTopBarVfxContainer is not { } container ||
            (_icon as TextureRect)?.Texture is not { } texture)
            return;

        try
        {
            var vfx = PreloadManager.Cache.GetScene(FlashScenePath).Instantiate<Node2D>();
            vfx.GetNode<GpuParticles2D>("Particles").Texture = texture;
            container.AddChild(vfx);

            // The particles draw the texture at its own size; scale it to the size the icon is shown at.
            var globalScale = GetGlobalTransform().Scale;
            float fit = IconDisplaySize / Mathf.Max(texture.GetWidth(), texture.GetHeight());
            vfx.GlobalPosition = GlobalPosition + Size * globalScale / 2;
            vfx.GlobalScale = globalScale * fit;
        }
        catch (Exception e)
        {
            Log.Warn("Slotted relics button: couldn't create the flash: " + e.Message);
        }
    }

    /// <summary> Bumps the button like the deck button does when a card lands in it. </summary>
    public void Bump()
    {
        _bumpTween?.Kill();
        Scale = Vector2.One;
        _bumpTween = CreateTween();
        _bumpTween.TweenProperty(this, "scale", Vector2.One * 1.2f, 0.08f);
        _bumpTween.TweenProperty(this, "scale", Vector2.One, 0.25f)
            .SetEase(Tween.EaseType.Out).SetTrans(Tween.TransitionType.Back);
    }

    protected override void OnPress()
    {
        // The hotkey can still reach this button in combat if the draw pile button isn't holding it.
        if (!IsAvailable)
            return;
        base.OnPress();
    }

    protected override void OnRelease()
    {
        if (!IsAvailable)
            return;

        base.OnRelease();
        if (IsOpen())
            NCapstoneContainer.Instance?.Close();
        else
            SlottedRelicViewScreen.ShowScreen(_player);
        UpdateScreenOpen();
    }

    protected override bool IsOpen() => NCapstoneContainer.Instance?.CurrentCapstoneScreen is SlottedRelicViewScreen;

    protected override void OnFocus()
    {
        base.OnFocus();
        var title = new LocString(LocTable, LocKey + ".title");
        title.Add("Hotkey", NInputManager.Instance?.GetCurrentHotkey(Hotkey).ToString() ?? "");
        var tip = new HoverTip(title, new LocString(LocTable, LocKey + ".description"));
        var set = NHoverTipSet.CreateAndShow(this, tip);
        set?.SetGlobalPosition(GlobalPosition + new Vector2(Size.X - set.Size.X, Size.Y + 20f));
    }

    protected override void OnUnfocus()
    {
        base.OnUnfocus();
        NHoverTipSet.Remove(this);
    }
}
