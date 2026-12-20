using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using Godot;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Nodes.Orbs;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// Keeps a slotted relic's orb glowing while one of its effects resolves: gold for a whole Siphon (including any
/// selection screen its effect opens), or a brief <see cref="OutlineGlow.CooldownColor"/> flash after its Cooldown
/// changes, so the player can tell which effect they're choosing for. On a card-choice screen, which dims the combat,
/// peeking shows it (see PeekButtonPlacementPatch).
/// </summary>
public static class SlottedRelicHighlight
{
    private sealed class Entry(DiscombobulatorSlottedRelic relic)
    {
        public readonly DiscombobulatorSlottedRelic Relic = relic;
        public NOrb? Orb;
        public OutlineGlow? Glow;
        public Color Color;
        public int Count;

        /// <summary> Held by a Siphon (not a Cooldown flash), and when it was last shown, for <see cref="LocalSiphoningOrb"/>. </summary>
        public bool Siphon;
        public long ShownAt;
    }

    private static long _shownCount;

    /// <summary> Open <see cref="Suspend"/> scopes: while any is open, held relics keep their place but show no glow. </summary>
    private static int _suspended;

    private static readonly Dictionary<DiscombobulatorSlottedRelic, Entry> Entries = new();

    /// <summary> Glows <paramref name="relic"/> as being Siphoned until the returned scope is disposed. </summary>
    public static IDisposable HoldSiphon(DiscombobulatorSlottedRelic relic) => Hold(relic, OutlineGlow.HoverColor, siphon: true);

    /// <summary> Briefly glows <paramref name="relic"/> after its Cooldown changed. </summary>
    public static void FlashCooldown(DiscombobulatorSlottedRelic relic)
    {
        var scope = Hold(relic, OutlineGlow.CooldownColor, siphon: false);
        if (Entries[relic].Orb is { } orb && GodotObject.IsInstanceValid(orb) && orb.IsInsideTree())
            orb.GetTree().CreateTimer(SiphonTiming.FlashGlowSeconds).Timeout += scope.Dispose;
        else
            scope.Dispose();
    }

    /// <summary> Holds on the same relic nest; the newest one's colour is shown and the glow ends with the last. </summary>
    private static IDisposable Hold(DiscombobulatorSlottedRelic relic, Color color, bool siphon)
    {
        if (!Entries.TryGetValue(relic, out var entry))
            Entries[relic] = entry = new Entry(relic);
        entry.Count++;
        entry.Siphon = siphon;
        entry.ShownAt = ++_shownCount;
        Show(entry, color);
        return new Scope(entry);
    }

    private sealed class Scope(Entry entry) : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;

            // Cleared (combat ended) since this began.
            if (!Entries.TryGetValue(entry.Relic, out var current) || current != entry)
                return;
            if (--entry.Count > 0)
                return;

            Entries.Remove(entry.Relic);
            Hide(entry);
        }
    }

    /// <summary>
    /// Hides every highlight until the returned scope is disposed, then shows the ones still held again. Used while a
    /// slotted-relic pick is open on the orbs, so the relic being Siphoned doesn't look like one of the targets.
    /// </summary>
    public static IDisposable Suspend()
    {
        if (_suspended++ == 0)
        {
            foreach (var entry in Entries.Values)
                Hide(entry);
        }
        return new SuspendScope();
    }

    private sealed class SuspendScope : IDisposable
    {
        private bool _disposed;

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;

            if (--_suspended > 0)
                return;
            foreach (var entry in Entries.Values.ToList())
                Show(entry, entry.Color);
        }
    }

    private static void Show(Entry entry, Color color)
    {
        NOrb? orb = SlottedRelicNodes.FindOrb(entry.Relic);
        if (entry.Glow is { IsRunning: true } && entry.Orb == orb && entry.Color == color)
            return;

        entry.Glow?.Stop();
        entry.Glow = null;
        entry.Orb = orb;
        entry.Color = color;
        if (_suspended > 0)
            return;
        if (orb?._outline is not { } outline || !GodotObject.IsInstanceValid(outline) || !orb.IsInsideTree())
            return;

        outline.Visible = true;
        // Not tinting the ring: a pick's own glow may tint it at the same time and restore it afterwards.
        entry.Glow = new OutlineGlow(orb, outline, tintSource: false);
        entry.Glow.Start(color);
    }

    private static void Hide(Entry entry)
    {
        entry.Glow?.Stop();
        entry.Glow = null;
        // Let the orb decide its outline again (picks and previews still showing force theirs back on).
        if (entry.Orb is { } orb && GodotObject.IsInstanceValid(orb))
            orb.UpdateVisuals(isEvoking: false);
    }

    /// <summary> NOrb.UpdateVisuals hides the outline; keep it on while the orb is highlighted. </summary>
    public static void OnOrbVisualsUpdated(NOrb orb)
    {
        foreach (var entry in Entries.Values)
        {
            if (entry.Orb == orb && entry.Glow is { IsRunning: true } && orb._outline is { } outline
                && GodotObject.IsInstanceValid(outline))
                outline.Visible = true;
        }
    }

    /// <summary> The orb of the local player's relic being Siphoned most recently, if it can take focus. </summary>
    public static NOrb? LocalSiphoningOrb() =>
        Entries.Values
            .Where(e => e.Siphon && e.Relic.Owner is { } owner && LocalContext.IsMe(owner))
            .OrderByDescending(e => e.ShownAt)
            .Select(e => e.Orb)
            .FirstOrDefault(o => o != null && GodotObject.IsInstanceValid(o) && o.IsVisibleInTree()
                && o.FocusMode == Control.FocusModeEnum.All);

    /// <summary> Drops every highlight (combat end / setup). </summary>
    public static void Clear()
    {
        foreach (var entry in Entries.Values)
        {
            entry.Glow?.Stop();
            entry.Glow = null;
        }
        Entries.Clear();
    }
}
