using Godot;
using MegaCrit.Sts2.Core.Audio.Debug;
using MegaCrit.Sts2.Core.Entities.Multiplayer;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Nodes.CommonUi;
using MegaCrit.Sts2.Core.Nodes.GodotExtensions;
using MegaCrit.Sts2.Core.Nodes.Orbs;
using MegaCrit.Sts2.Core.Nodes.Screens.Capstones;
using MegaCrit.Sts2.Core.TestSupport;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// View-only screen of the player's character and slotted relics, opened from the top bar
/// (<see cref="SlottedRelicsTopBarButton"/>). Like the deck view, it's a capstone screen closed with the back button.
/// Slots show the same tips as the rest site's Slot Relic screen.
/// </summary>
public partial class SlottedRelicViewScreen : Control, ICapstoneScreen
{
    private const string BackButtonScenePath = "res://scenes/ui/back_button.tscn";

    private Player _player = null!;
    private readonly List<SlottedRelicLineup.Slot> _slots = [];
    private NBackButton? _backButton;
    private Control? _lastFocusedOrb;
    private Tween? _fadeTween;

    public NetScreenType ScreenType => NetScreenType.DeckView;

    public bool UseSharedBackstop => true;

    /// <summary> The last focused slot, else the first filled one, else the first slot. </summary>
    public Control? DefaultFocusedControl
    {
        get
        {
            if (_lastFocusedOrb != null && IsInstanceValid(_lastFocusedOrb))
                return _lastFocusedOrb;
            foreach (var slot in _slots)
                if (slot.Current != null)
                    return slot.Orb;
            return _slots.Count > 0 ? _slots[0].Orb : _backButton;
        }
    }

    public static SlottedRelicViewScreen? ShowScreen(Player player)
    {
        if (TestMode.IsOn || NCapstoneContainer.Instance is not { } container)
            return null;

        var screen = new SlottedRelicViewScreen { _player = player, Name = "SlottedRelicViewScreen" };
        NDebugAudioManager.Instance?.Play("map_open.mp3");
        container.Open(screen);
        return screen;
    }

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        MouseFilter = MouseFilterEnum.Stop;

        _slots.AddRange(SlottedRelicLineup.Build(this, _player, new Vector2(0.5f, 0.74f), dimNormal: true));
        foreach (var (orb, _) in _slots)
        {
            orb.FocusMode = FocusModeEnum.All;
            orb.Connect(Control.SignalName.FocusEntered, Callable.From(() => _lastFocusedOrb = orb));
        }
        SlottedRelicSelect.LinkFocus(_slots.Select(s => s.Orb).ToList());

        BuildBackButton();
    }

    private void BuildBackButton()
    {
        try
        {
            _backButton = GD.Load<PackedScene>(BackButtonScenePath).Instantiate<NBackButton>();
            AddChild(_backButton);
            _backButton.Connect(NClickableControl.SignalName.Released,
                Callable.From<NClickableControl>(_ => NCapstoneContainer.Instance?.Close()));
            _backButton.Enable();
        }
        catch (Exception e)
        {
            Log.Warn("Slotted relics view: couldn't create back button: " + e.Message);
            _backButton = null;
        }
    }

    // --- ICapstoneScreen ---

    public void AfterCapstoneOpened()
    {
        Modulate = Colors.Transparent;
        _fadeTween?.Kill();
        _fadeTween = CreateTween();
        _fadeTween.TweenProperty(this, "modulate:a", 1f, 0.2f);
    }

    public void AfterCapstoneClosed()
    {
        _fadeTween?.Kill();
        Visible = false;
        this.QueueFreeSafely();
    }
}
