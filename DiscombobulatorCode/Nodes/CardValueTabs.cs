using Discombobulator.DiscombobulatorCode.Commands;
using Godot;
using MegaCrit.Sts2.Core.Entities.Cards;
using MegaCrit.Sts2.Core.Helpers;
using MegaCrit.Sts2.Core.Logging;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Nodes.Cards;

namespace Discombobulator.DiscombobulatorCode.Nodes;

/// <summary>
/// Tabs on the left edge of a card showing its Damage (Attacks) and Block (cards that gain Block): one per value,
/// showing its current total. They sit in the enchantment tab's slot, stacking below the enchantment tab when the card
/// has one, so they follow the game's own slot (which sits 45px lower on cards with a star cost).
/// <list type="bullet">
/// <item>Damage: bronze, shaped like the attack card-art outline turned on its side (square outside, angled inner end with a flat tip).</item>
/// <item>Block: steel-blue rectangle.</item>
/// </list>
/// The different shapes keep them distinguishable without colour. Each tab spans the energy icon horizontally, so the
/// edges and numbers line up under the cost. Numbers are green if the card's base value is higher than a fresh copy of
/// the card at the same upgrade level (e.g. from Transfer), red if lower, cream otherwise.
/// A Node2D so Godot culls it by what it draws (see <see cref="RerollOverlay"/>). Nothing is polled: values update
/// after NCard.UpdateVisuals and the layout after NCard.UpdateEnchantmentVisuals (see CardOverlayPatch).
/// </summary>
public partial class CardValueTabs : Node2D
{
    private const string NodeName = "DiscombobulatorCardValueTabs";

    // The enchantment tab is 54px tall on the card (scenes/cards/card.tscn); sizes below are in those card units.
    private const float CardTabHeight = 54f;

    // Shape proportions, as fractions of the tab size.
    private const float AttackPointDepth = 14f / 72f;   // how far the angled end reaches in
    private const float AttackFlatLength = 18f / 54f;   // length of the flat tip
    private const float StackGap = 4f;                  // between tabs

    // Number styling copied from the card's EnergyLabel in card.tscn: thick outline in a dark shade of the icon's colour,
    // plus a faint drop shadow with the same outline.
    private const int FontSize = 32;
    private const int OutlineSize = 16;
    private static readonly Vector2 NumberShadowOffset = new(2f, 2f);
    private static readonly Color NumberShadow = new(0f, 0f, 0f, 0.188235f);
    private const string FontPath = "res://themes/kreon_bold_shared.tres";
    private static readonly Color Highlight = new(1f, 0.94f, 0.84f, 0.45f);
    private static readonly Color Shadow = new(0f, 0f, 0f, 0.55f);

    private sealed record Palette(Color Top, Color Mid, Color Bottom, Color Rim, Color NumberOutline);
    private static readonly Palette Bronze = new(new("d9965a"), new("b0652b"), new("7a3f17"), new("2e1606"), new("6b3410"));
    private static readonly Palette SteelBlue = new(new("b4c8da"), new("7893ad"), new("4a6580"), new("122235"), new("1f3f5e"));

    private static readonly TransferKind[] Kinds = [TransferKind.Damage, TransferKind.Block];

    /// <param name="Change"> Sign of (current base value - reference base value): picks the number's colour. </param>
    private readonly record struct Tab(TransferKind Kind, int Value, int Change);

    private static Font? _font;
    
    private static Font Font =>
        _font != null && GodotObject.IsInstanceValid(_font) ? _font : _font = ResourceLoader.Load<Font>(FontPath);

    /// <summary>
    /// A fresh copy of each card at each upgrade level, to compare current values against. Null if one couldn't be
    /// built, in which case numbers stay cream.
    /// </summary>
    private static readonly Dictionary<(ModelId, int), CardModel?> ReferenceCards = new();

    private NCard? _card;
    private Tab[] _tabs = [];

    /// <summary> Adds the tabs to <paramref name="card"/> if they aren't there yet, then refreshes them. </summary>
    public static void Attach(NCard card)
    {
        if (card.CardVfxContainer is not Control container || !IsInstanceValid(container))
            return;

        if (container.GetNodeOrNull<CardValueTabs>(NodeName) is not { } tabs)
        {
            tabs = new CardValueTabs { Name = NodeName, _card = card };
            container.AddChild(tabs);
        }

        tabs.UpdateValues();
    }

    /// <summary>
    /// Called right after <see cref="NCard.UpdateVisuals"/>, when the card's preview values are exactly what its text
    /// shows. Values are only read here: setting a DynamicVar's BaseValue (as Transfer does) resets its PreviewValue to
    /// the base until the card next updates its visuals, so reading it at any other time can briefly show the base.
    /// </summary>
    public static void OnVisualsUpdated(NCard card) => Find(card)?.UpdateValues();

    /// <summary>
    /// Called right after NCard.UpdateEnchantmentVisuals, the only place the game shows, hides or moves (for star costs)
    /// the enchantment tab, so the tabs re-stack below it.
    /// </summary>
    public static void OnEnchantmentVisualsUpdated(NCard card) => Find(card)?.QueueRedraw();

    private static CardValueTabs? Find(NCard card) =>
        card.CardVfxContainer is Control container && IsInstanceValid(container)
            ? container.GetNodeOrNull<CardValueTabs>(NodeName)
            : null;

    private void UpdateValues()
    {
        Tab[] tabs = DiscombobulatorConfig.ShowValueTabs && _card is { } card && IsInstanceValid(card) && card.Model is { } model
            ? ComputeTabs(model)
            : [];
        Visible = tabs.Length > 0;

        if (!tabs.SequenceEqual(_tabs))
        {
            _tabs = tabs;
            QueueRedraw();
        }
    }

    /// <summary>
    /// A Damage tab for every Attack and a Block tab for every card that gains Block (Damage first), whenever the card
    /// has the value to show.
    /// </summary>
    private static Tab[] ComputeTabs(CardModel card)
    {
        bool attack = card.Type == CardType.Attack;
        if (!attack && !card.GainsBlock)
            return [];

        var tabs = new List<Tab>(2);
        foreach (var kind in Kinds)
        {
            bool wanted = kind == TransferKind.Damage ? attack : card.GainsBlock;
            if (!wanted ||
                TransferCmd.ReceivingVarName(card, kind) is not { } varName ||
                !card.DynamicVars.TryGetValue(varName, out var dynVar) ||
                TransferCmd.DisplayVar(card, kind) is not { } shownVar)
                continue;

            int change = Reference(card) is { } reference && reference.DynamicVars.TryGetValue(varName, out var refVar)
                ? Math.Sign(dynVar.BaseValue - refVar.BaseValue)
                : 0;
            tabs.Add(new Tab(kind, (int)shownVar.PreviewValue, change));
        }
        return [.. tabs];
    }

    /// <summary> A fresh copy of <paramref name="card"/>'s card at its current upgrade level, built once and cached. </summary>
    private static CardModel? Reference(CardModel card)
    {
        var key = (card.Id, card.CurrentUpgradeLevel);
        if (ReferenceCards.TryGetValue(key, out var reference))
            return reference;

        try
        {
            reference = card.CanonicalInstance.ToMutable();
            for (int i = 0; i < card.CurrentUpgradeLevel; i++)
                reference.UpgradeInternal();
            reference.FinalizeUpgradeInternal();
        }
        catch (Exception e)
        {
            Log.Warn($"CardValueTabs: couldn't build a reference copy of {card.Id} at upgrade {card.CurrentUpgradeLevel}: {e.Message}");
            reference = null;
        }

        ReferenceCards[key] = reference;
        return reference;
    }

    public override void _Draw()
    {
        if (_tabs.Length == 0 || _card == null || !IsInstanceValid(_card) ||
            CardOverlayGeometry.EnchantmentTab(this, _card) is not { } enchantmentTab ||
            CardOverlayGeometry.EnergyIconSpan(this, _card) is not { } energy)
            return;

        var (slot, enchanted) = enchantmentTab;
        var (left, right) = energy;

        // While the enchant animation plays, the game hides the tab and shows the animation in its place: stack below
        // the animation wherever it actually is, so the tabs follow it even if it isn't where the tab will end up.
        if (CardOverlayGeometry.EnchantmentVfxTab(this, _card) is { } vfxTab)
        {
            slot = vfxTab;
            enchanted = true;
        }

        // Vertically the tabs use the enchantment slot (NCard positions it even when hidden); horizontally they span
        // the energy icon, so their edges and numbers line up under the cost.
        float step = slot.Size.Y * (1 + StackGap / CardTabHeight);
        var rect = new Rect2(left, slot.Position.Y, right - left, slot.Size.Y);
        if (enchanted)
            rect.Position += new Vector2(0, step);

        foreach (Tab tab in _tabs)
        {
            DrawTab(rect, tab);
            rect.Position += new Vector2(0, step);
        }
    }

    private void DrawTab(Rect2 rect, Tab tab)
    {
        bool isDamage = tab.Kind == TransferKind.Damage;
        Palette palette = isDamage ? Bronze : SteelBlue;
        float unit = rect.Size.Y / CardTabHeight;

        // Drop shadow, body (split at mid-height for a three-stop vertical gradient), rim and inner highlight.
        Vector2[] outline = Shape(rect, isDamage, 1.5f * unit);
        DrawColoredPolygon(Offset(outline, new Vector2(0, 2 * unit)), Shadow);
        DrawGradientBody(rect, isDamage, palette, 1.5f * unit);
        DrawPolyline(Closed(outline), palette.Rim, 3f * unit, antialiased: true);
        DrawPolyline(Closed(Shape(rect, isDamage, 5f * unit)), Highlight, 1.5f * unit, antialiased: true);

        // Number centred in the tab.
        Font font = Font;
        string text = tab.Value.ToString();
        int fontSize = Mathf.RoundToInt(FontSize * unit);
        int outlineSize = Mathf.Max(1, Mathf.RoundToInt(OutlineSize * unit));
        float width = font.GetStringSize(text, HorizontalAlignment.Left, -1, fontSize).X;
        float baseline = rect.GetCenter().Y + (font.GetAscent(fontSize) - font.GetDescent(fontSize)) / 2;
        var pos = new Vector2(rect.GetCenter().X - width / 2, baseline);
        Vector2 shadowPos = pos + NumberShadowOffset * unit;
        DrawStringOutline(font, shadowPos, text, HorizontalAlignment.Left, -1, fontSize, outlineSize, NumberShadow);
        DrawString(font, shadowPos, text, HorizontalAlignment.Left, -1, fontSize, NumberShadow);
        DrawStringOutline(font, pos, text, HorizontalAlignment.Left, -1, fontSize, outlineSize, palette.NumberOutline);
        Color colour = tab.Change > 0 ? StsColors.green : tab.Change < 0 ? StsColors.red : StsColors.cream;
        DrawString(font, pos, text, HorizontalAlignment.Left, -1, fontSize, colour);
    }

    /// <summary>
    /// The tab outline within <paramref name="r"/>, inset by <paramref name="inset"/>. Damage: square on the outer (left)
    /// side, with the inner end angled in to a short flat tip. Block: a rectangle.
    /// </summary>
    private static Vector2[] Shape(Rect2 r, bool isDamage, float inset)
    {
        float l = r.Position.X + inset, t = r.Position.Y + inset;
        float rt = r.End.X - inset, b = r.End.Y - inset;
        if (!isDamage)
            return [new(l, t), new(rt, t), new(rt, b), new(l, b)];

        float depth = r.Size.X * AttackPointDepth;
        float flat = r.Size.Y * AttackFlatLength;
        float midY = r.GetCenter().Y;
        float shoulder = r.End.X - depth - inset * 0.4f;
        return
        [
            new(l, t), new(shoulder, t), new(rt, midY - flat / 2 + inset * 0.5f),
            new(rt, midY + flat / 2 - inset * 0.5f), new(shoulder, b), new(l, b),
        ];
    }

    private void DrawGradientBody(Rect2 r, bool isDamage, Palette p, float inset)
    {
        // Clip the outline at mid-height into a top and bottom polygon, each with a two-stop gradient.
        Vector2[] full = Shape(r, isDamage, inset);
        float midY = r.GetCenter().Y;
        Vector2[] top = Geometry2D.ClipPolygons(full, HalfPlane(r, midY, below: true)).FirstOrDefault() ?? [];
        Vector2[] bottom = Geometry2D.ClipPolygons(full, HalfPlane(r, midY, below: false)).FirstOrDefault() ?? [];
        float t = r.Position.Y + inset, b = r.End.Y - inset;

        if (top.Length >= 3)
            DrawPolygon(top, top.Select(v => p.Top.Lerp(p.Mid, Mathf.Clamp((v.Y - t) / (midY - t), 0, 1))).ToArray());
        if (bottom.Length >= 3)
            DrawPolygon(bottom, bottom.Select(v => p.Mid.Lerp(p.Bottom, Mathf.Clamp((v.Y - midY) / (b - midY), 0, 1))).ToArray());
    }

    /// <summary> A rectangle covering the part of <paramref name="r"/> below (or above) <paramref name="y"/>, for clipping away. </summary>
    private static Vector2[] HalfPlane(Rect2 r, float y, bool below)
    {
        var grown = r.Grow(4);
        return below
            ? [new(grown.Position.X, y), new(grown.End.X, y), new(grown.End.X, grown.End.Y), new(grown.Position.X, grown.End.Y)]
            : [new(grown.Position.X, grown.Position.Y), new(grown.End.X, grown.Position.Y), new(grown.End.X, y), new(grown.Position.X, y)];
    }

    private static Vector2[] Closed(Vector2[] points) => [.. points, points[0]];

    private static Vector2[] Offset(Vector2[] points, Vector2 by) => points.Select(v => v + by).ToArray();
}
