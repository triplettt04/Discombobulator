using BaseLib.Extensions;
using Discombobulator.DiscombobulatorCode.Commands;
using Godot;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// Marks cards that have Reroll: a single die resting on the top edge of the frame, over a soft teal glow. Every few
/// seconds it hops, spins once and lands on a different face, then sits still again. Nothing else on the card moves.
/// Lives in <see cref="NCard.CardVfxContainer"/> (above the title banner, below the energy icon) and stays attached
/// to pooled NCards, showing or hiding itself based on whether the current model has a <see cref="RerollModifier"/>.
/// A Node2D rather than a Control: Godot culls a Control by its own rect, and a zero-size Control at the card centre
/// gets culled whenever that centre is off-screen (e.g. the low outer cards of a fanned hand).
/// </summary>
public partial class RerollOverlay : Node2D
{
    private const string NodeName = "DiscombobulatorRerollOverlay";

    // Card is 300x422, centred on CardContainer's origin (see scenes/cards/card.tscn). The die sits centred on the
    // frame's top edge, 5px inside the card's outer edge.
    private static readonly Vector2 RestOffset = new(0f, -211f + 5f);

    private const float DieSize = 22f;
    private const float DieCornerRadius = 5f;
    private const float PipRadius = 2f;

    // One roll every PeriodSeconds. Within a period (as fractions of it): still until RollStart, hop up to HopPeak,
    // land at Land, a small bounce peaking at BouncePeak, settled at 1. The spin runs from RollStart to Land and the
    // face changes at HopPeak, mid-spin.
    private const float PeriodSeconds = 5f;
    private const float RollStart = 0.82f, HopPeak = 0.88f, Land = 0.94f, BouncePeak = 0.97f;
    private const float HopHeight = 9f, BounceHeight = 2f;

    private static readonly Color DieFill = new("eafff8");
    private static readonly Color DieBorder = new("2bbfa0");
    private static readonly Color PipColor = new("13584a");
    private static readonly Color GlowColor = new("8cffe1");

    // Pip layouts in die-local units where the die spans -1..1, in the order the faces come up.
    private const float P = 0.45f;
    private static readonly Vector2[][] Faces =
    [
        [new(-P, -P), new(P, -P), Vector2.Zero, new(-P, P), new(P, P)],                 // 5
        [new(-P, -P), Vector2.Zero, new(P, P)],                                          // 3
        [new(-P, -P), new(P, -P), new(-P, 0), new(P, 0), new(-P, P), new(P, P)],         // 6
        [new(-P, -P), new(P, P)],                                                        // 2
        [new(-P, -P), new(P, -P), new(-P, P), new(P, P)],                                // 4
        [Vector2.Zero],                                                                  // 1
    ];

    private NCard? _card;
    private double _time;
    private bool _wasRolling;
    private StyleBoxFlat? _dieBox;

    /// <summary> Adds the overlay to <paramref name="card"/> if it isn't there yet, then refreshes it. </summary>
    public static void Attach(NCard card)
    {
        if (card.CardVfxContainer is not Control container || !IsInstanceValid(container))
            return;

        if (container.GetNodeOrNull<RerollOverlay>(NodeName) is not { } overlay)
        {
            overlay = new RerollOverlay { Name = NodeName, _card = card };
            container.AddChild(overlay);
        }

        overlay.Refresh();
    }

    /// <summary> Called right after NCard.UpdateVisuals, which runs whenever the card's text (and so its Reroll keyword) changes. </summary>
    public static void OnVisualsUpdated(NCard card) => Find(card)?.Refresh();

    /// <summary> For when Reroll is added to or removed from a card: refreshes its node on the table, if any. </summary>
    public static void RefreshOnTable(CardModel card)
    {
        if (NCard.FindOnTable(card) is { } node)
            Find(node)?.Refresh();
    }

    private static RerollOverlay? Find(NCard card) =>
        card.CardVfxContainer is Control container && IsInstanceValid(container)
            ? container.GetNodeOrNull<RerollOverlay>(NodeName)
            : null;
    
    private static CanvasItemMaterial? _isolatedMaterial;

    public override void _Ready()
    {
        if (_isolatedMaterial == null || !IsInstanceValid(_isolatedMaterial))
            _isolatedMaterial = new CanvasItemMaterial();
        Material = _isolatedMaterial;

        _dieBox = new StyleBoxFlat
        {
            BgColor = DieFill,
            BorderColor = DieBorder,
            AntiAliasing = true,
        };
        _dieBox.SetBorderWidthAll(2);
        _dieBox.SetCornerRadiusAll((int)DieCornerRadius);

        // Start each card at a random point in the cycle so a hand of Reroll cards doesn't hop in unison.
        _time = GD.Randf() * PeriodSeconds * Faces.Length;

        Refresh();
    }

    private void Refresh()
    {
        bool show = DiscombobulatorConfig.ShowRerollDie && _card is { } card && IsInstanceValid(card) && card.Model is { } model &&
                    model.GetModifier<RerollModifier>() != null;
        if (show && !Visible)
            QueueRedraw();
        Visible = show;
        // Hidden overlays (most card nodes, including pooled ones) cost nothing per frame.
        SetProcess(show);
    }

    public override void _Process(double delta)
    {
        _time += delta;

        // The die only moves during the roll; redraw then, plus once more as it settles.
        float phase = (float)(_time / PeriodSeconds % 1.0);
        bool rolling = phase >= RollStart;
        if (rolling || _wasRolling)
            QueueRedraw();
        _wasRolling = rolling;
    }

    public override void _Draw()
    {
        if (_dieBox == null || _card == null || !IsInstanceValid(_card))
            return;

        // Measured from the card's own body node, so it doesn't depend on how this overlay is laid out.
        Vector2 rest = CardOverlayGeometry.CardCentre(this, _card) + RestOffset;

        int roll = (int)(_time / PeriodSeconds);
        float phase = (float)(_time / PeriodSeconds - roll);
        Vector2[] pips = Faces[(phase >= HopPeak ? roll + 1 : roll) % Faces.Length];

        DrawRestGlow(rest);

        Vector2 diePos = rest + new Vector2(0, -Lift(phase));
        DrawSetTransform(diePos, Spin(phase));
        DrawStyleBox(_dieBox, new Rect2(-DieSize / 2, -DieSize / 2, DieSize, DieSize));
        float pipSpread = DieSize / 2 - 1.5f;
        foreach (Vector2 pip in pips)
            DrawCircle(pip * pipSpread, PipRadius, PipColor, antialiased: true);
        DrawSetTransform(Vector2.Zero);
    }

    /// <summary> How far above its resting spot the die is, at <paramref name="phase"/> (0..1) of a period. </summary>
    private static float Lift(float phase)
    {
        if (phase < RollStart)
            return 0;
        if (phase < HopPeak)
            return HopHeight * EaseOut(Mathf.InverseLerp(RollStart, HopPeak, phase));
        if (phase < Land)
            return HopHeight * (1 - EaseIn(Mathf.InverseLerp(HopPeak, Land, phase)));
        if (phase < BouncePeak)
            return BounceHeight * EaseOut(Mathf.InverseLerp(Land, BouncePeak, phase));
        return BounceHeight * (1 - EaseIn(Mathf.InverseLerp(BouncePeak, 1f, phase)));
    }

    /// <summary> One full turn between RollStart and Land, easing out; upright the rest of the time. </summary>
    private static float Spin(float phase) =>
        phase < RollStart || phase >= Land ? 0 : Mathf.Tau * EaseOut(Mathf.InverseLerp(RollStart, Land, phase));

    private static float EaseOut(float t) => 1 - (1 - t) * (1 - t);
    private static float EaseIn(float t) => t * t;

    /// <summary> A soft, flattened teal glow under the die's resting spot. </summary>
    private void DrawRestGlow(Vector2 pos)
    {
        const int steps = 5;
        DrawSetTransform(pos, 0, new Vector2(1f, 0.3f));
        for (int i = steps; i >= 1; i--)
        {
            float t = i / (float)steps;
            DrawCircle(Vector2.Zero, 30f * t, GlowColor with { A = 0.35f * (1 - t) * 0.6f }, antialiased: true);
        }
        DrawSetTransform(Vector2.Zero);
    }
}
