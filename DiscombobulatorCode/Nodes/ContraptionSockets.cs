using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Godot;
using MegaCrit.Sts2.Core.Entities.Creatures;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Combat;
using MegaCrit.Sts2.Core.Nodes.Rooms;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// Drives the relic sockets on the Discombobulator's contraption (combat model). Lives on the drum node; its
/// children Socket_1..Socket_10 each have Frame (open socket), Relic (icon) and Plate (locked cover) sprites.
/// Sockets 1-3 are the inner triangle (bottom right, top, bottom left: right to left like the orb slots), 4-10 the
/// outer ring clockwise from the top.
/// <list type="bullet">
/// <item>Socket i is open while the player has at least i orb slots, otherwise it shows the bolted plate.</item>
/// <item>An open socket shows the icon of the slotted relic in that slot, or stays empty.</item>
/// <item>Gaining a slot pops the socket in; slotting a relic pops its icon in; <see cref="Flash"/> highlights one.</item>
/// </list>
/// The AnimationTree never animates the socket nodes, so these tweens don't fight it.
/// </summary>
public partial class ContraptionSockets : Node2D
{
    public const int MaxSockets = 10;

    /// <summary> Icon size inside a socket, in drum-local units (the recess is ~21 units across). </summary>
    private const float IconSize = 15f;
    private const double RefreshInterval = 0.2;

    private readonly Node2D?[] _sockets = new Node2D?[MaxSockets];
    private readonly Sprite2D?[] _frames = new Sprite2D?[MaxSockets];
    private readonly Sprite2D?[] _plates = new Sprite2D?[MaxSockets];
    private readonly Sprite2D?[] _relics = new Sprite2D?[MaxSockets];
    private readonly bool[] _open = new bool[MaxSockets];
    private readonly ModelId?[] _shown = new ModelId?[MaxSockets];

    private Player? _player;
    private bool _initialized;
    private double _sinceRefresh = RefreshInterval;

    public override void _Ready()
    {
        for (var i = 0; i < MaxSockets; i++)
        {
            _sockets[i] = GetNodeOrNull<Node2D>($"Socket_{i + 1}");
            _frames[i] = _sockets[i]?.GetNodeOrNull<Sprite2D>("Frame");
            _plates[i] = _sockets[i]?.GetNodeOrNull<Sprite2D>("Plate");
            _relics[i] = _sockets[i]?.GetNodeOrNull<Sprite2D>("Relic");
        }
    }

    public override void _Process(double delta)
    {
        _sinceRefresh += delta;
        if (_sinceRefresh < RefreshInterval)
            return;
        _sinceRefresh = 0;
        Refresh();
    }

    private void Refresh()
    {
        _player ??= FindPlayer();
        if (_player == null)
            return;

        int capacity;
        Func<int, ModelId?> relicAt;
        if (_player.PlayerCombatState?.OrbQueue is { } queue)
        {
            // In combat: the live orb queue.
            capacity = queue.Capacity;
            var orbs = queue.Orbs;
            relicAt = i => i < orbs.Count && orbs[i] is DiscombobulatorSlottedRelic relic ? relic.RelicId : null;
        }
        else
        {
            // Out of combat (Slot Relic screen, slotted relics view): the saved slots.
            capacity = SlottedRelicCatalog.SlotCount(_player);
            var ids = SlottedRelicCatalog.SlottedIds(_player);
            relicAt = i => i < ids.Count ? ids[i] : null;
        }
        capacity = Math.Clamp(capacity, 0, MaxSockets);

        for (var i = 0; i < MaxSockets; i++)
        {
            var open = i < capacity;
            if (!_initialized || open != _open[i])
                SetOpen(i, open, animate: _initialized);

            var relicId = open ? relicAt(i) : null;
            if (!_initialized || relicId != _shown[i])
                SetRelic(i, relicId, animate: _initialized);
        }
        _initialized = true;
    }

    public static void Bind(Node visuals, Player player)
    {
        if (visuals is ContraptionSockets self)
            self._player = player;
        else if (FindIn(visuals) is { } sockets)
            sockets._player = player;
    }

    private void SetOpen(int i, bool open, bool animate)
    {
        _open[i] = open;
        if (_frames[i] != null) _frames[i]!.Visible = open;
        if (_plates[i] != null) _plates[i]!.Visible = !open;

        if (animate && open && _sockets[i] is { } socket)
        {
            socket.Scale = Vector2.One * 0.2f;
            CreateTween().TweenProperty(socket, "scale", Vector2.One, 0.35)
                .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
        }
    }

    private void SetRelic(int i, ModelId? relicId, bool animate)
    {
        _shown[i] = relicId;
        var sprite = _relics[i];
        if (sprite == null)
            return;

        var texture = relicId != null && _player != null
            ? SlottedRelicCatalog.RelicForDisplay(_player, relicId).Icon
            : null;
        sprite.Texture = texture;
        sprite.Visible = texture != null;
        if (texture == null)
            return;

        var size = texture.GetSize();
        var target = Vector2.One * (IconSize / Mathf.Max(1f, Mathf.Max(size.X, size.Y)));
        if (!animate)
        {
            sprite.Scale = target;
            return;
        }
        sprite.Scale = target * 0.1f;
        CreateTween().TweenProperty(sprite, "scale", target, 0.3)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }

    /// <summary> Brief glow + pulse on the socket holding <paramref name="relic"/> (e.g. when it is siphoned). </summary>
    public void Flash(DiscombobulatorSlottedRelic relic)
    {
        var orbs = _player?.PlayerCombatState?.OrbQueue.Orbs;
        var index = orbs?.ToList().IndexOf(relic) ?? -1;
        if (index < 0 || index >= MaxSockets || _sockets[index] is not { } socket)
            return;

        var tween = CreateTween().SetParallel();
        socket.Modulate = new Color(1.8f, 1.7f, 1.2f);
        tween.TweenProperty(socket, "modulate", Colors.White, 0.5).SetDelay(0.1);
        socket.Scale = Vector2.One * 1.3f;
        tween.TweenProperty(socket, "scale", Vector2.One, 0.4)
            .SetTrans(Tween.TransitionType.Back).SetEase(Tween.EaseType.Out);
    }

    /// <summary> The contraption on <paramref name="creature"/>'s combat model, if it has one. </summary>
    public static ContraptionSockets? For(Creature creature)
    {
        var node = NCombatRoom.Instance?.GetCreatureNode(creature);
        return node == null ? null : FindIn(node);
    }

    private static ContraptionSockets? FindIn(Node node)
    {
        foreach (var child in node.GetChildren())
        {
            if (child is ContraptionSockets sockets)
                return sockets;
            if (FindIn(child) is { } found)
                return found;
        }
        return null;
    }

    private Player? FindPlayer()
    {
        for (Node? n = this; n != null; n = n.GetParent())
            if (n is NCreature creature)
                return creature.Entity?.Player;
        return null;
    }
}
