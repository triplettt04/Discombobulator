using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Relics;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.HoverTips;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Models.Relics;
using MegaCrit.Sts2.Core.Nodes;
using MegaCrit.Sts2.Core.Runs;

namespace Discombobulator.DiscombobulatorCode.SlottedRelics;

/// <summary> Maps relics to their slotted versions. </summary>
public static class SlottedRelicCatalog
{
    private static Dictionary<ModelId, DiscombobulatorSlottedRelic>? _byRelicId;
    private static Dictionary<ModelId, DiscombobulatorSlottedRelic>? _bySlottedId;

    private static Dictionary<ModelId, DiscombobulatorSlottedRelic> BySlottedId =>
        _bySlottedId ??= ModelDb.All
            .OfType<DiscombobulatorSlottedRelic>()
            .ToDictionary(s => s.Id);

    private static Dictionary<ModelId, DiscombobulatorSlottedRelic> ByRelicId =>
        _byRelicId ??= BySlottedId.Values
            .Where(s => s is not MorePebbles)
            .GroupBy(s => s.RelicId)
            .ToDictionary(g => g.Key, g => g.First());

    private static DiscombobulatorSlottedRelic Default =>
        BySlottedId[ModelDb.GetId<MorePebbles>()];

    public static DiscombobulatorSlottedRelic ForRelic(ModelId relicId) =>
        ByRelicId.GetValueOrDefault(relicId) ?? Default;

    public static DiscombobulatorSlottedRelic ForRelic(RelicModel relic) => ForRelic(relic.Id);

    public static DiscombobulatorSlottedRelic Create(ModelId relicId)
    {
        var slotted = (DiscombobulatorSlottedRelic)ForRelic(relicId).ToMutable();
        slotted.RelicId = relicId;
        return slotted;
    }

    public static LocString RelicTitle(DiscombobulatorSlottedRelic slotted) =>
        ModelDb.GetById<RelicModel>(slotted.RelicId).Title;

    public const int MinSlotCount = 1;

    public static bool IsDiscombobulator(Player player) =>
        player.Character.Id.Entry == ModelDb.GetId<Character.Discombobulator>().Entry;

    public static bool HasSiphonCard(Player player) =>
        player.Deck.Cards.Any(c => c.DynamicVars.ContainsKey(SiphonVar.Key));

    public static bool CanSlot(Player player) => IsDiscombobulator(player) || HasSiphonCard(player);

    public static bool UnslotIfNoAccess(Player player)
    {
        if (CanSlot(player) || SlottedRelicsSpire.SlottedRelics[player] is not { Count: > 0 })
            return false;

        foreach (var relicId in SlottedIds(player))
            ReturnToRelics(player, relicId);
        SlottedRelicsSpire.SlottedRelics[player] = [];
        return true;
    }

    public static void UnslotAllIfNoAccess()
    {
        if (RunManager.Instance.State is not { } runState)
            return;

        foreach (var player in runState.Players)
            UnslotIfNoAccess(player);
    }

    public static IHoverTip UnslottableHoverTip =>
        new HoverTip(
            new LocString("static_hover_tips", "DISCOMBOBULATOR-NOT_SLOTTABLE.title"),
            new LocString("static_hover_tips", "DISCOMBOBULATOR-NOT_SLOTTABLE.description"),
            null);

    public static int SlotCount(Player player) =>
        CanSlot(player) ? Math.Max(player.Character.BaseOrbSlotCount, MinSlotCount) : 0;

    public static IHoverTip? SlottedHoverTip(RelicModel relic)
    {
        if (!IsSlottable(relic))
            return null;

        var slotted = ForRelic(relic);
        string mainTitle = slotted.Title.GetFormattedText();
        foreach (var tip in slotted.HoverTips)
        {
            if (tip is not HoverTip hoverTip || hoverTip.Title != mainTitle)
                continue;

            var slottedTitle = new LocString(TipLocTable, "SLOT_RELIC_SCREEN.slotted_tip_title");
            slottedTitle.Add("Name", mainTitle);
            hoverTip.Title = slottedTitle.GetFormattedText();

            var cooldown = new LocString(TipLocTable, "SLOT_RELIC_SCREEN.slotted_tip_cooldown");
            cooldown.Add("MaxCooldown", slotted.MaxCooldown);
            hoverTip.Description = InsertBeforeGreyNote(hoverTip.Description, cooldown.GetFormattedText());
            return hoverTip;
        }

        return null;
    }

    private const string TipLocTable = "rest_site_ui";
    private const string GreyNoteTag = "[color=#8a8a8a]";

    private static string InsertBeforeGreyNote(string description, string line)
    {
        int noteStart = description.LastIndexOf("\n" + GreyNoteTag, StringComparison.Ordinal);
        return noteStart < 0
            ? description + "\n" + line
            : description.Insert(noteStart, "\n" + line);
    }

    public static List<ModelId> SlottedIds(Player player)
    {
        var ids = SlottedRelicsSpire.SlottedRelics[player];
        if (ids == null)
        {
            ids = [];
            SlottedRelicsSpire.SlottedRelics[player] = ids;
        }

        for (int i = 0; i < ids.Count; i++)
        {
            if (BySlottedId.TryGetValue(ids[i], out var legacy))
                ids[i] = legacy.RelicId;
        }
        return ids;
    }

    private static HashSet<ModelId>? _unslottable;

    // The only relics that can't be slotted. Every other relic (including new game relics and other mods'
    // relics) can be: those without their own slotted version slot as More Pebbles (see ForRelic).
    private static HashSet<ModelId> Unslottable => _unslottable ??=
    [
        ModelDb.GetId<SidePouch>(),
        ModelDb.GetId<BoundPhylactery>(),
        ModelDb.GetId<Byrdine>(),
        ModelDb.GetId<Byrdpip>(),
        ModelDb.GetId<PaelsLegion>(),
        ModelDb.GetId<Wuppy>(),
        ModelDb.GetId<ArchaicTooth>(),
        ModelDb.GetId<BeatingRemnant>(),
        ModelDb.GetId<BlackBlood>(),
        ModelDb.GetId<BurningBlood>(),
        ModelDb.GetId<CrackedCore>(),
        ModelDb.GetId<DeprecatedRelic>(),
        ModelDb.GetId<DivineDestiny>(),
        ModelDb.GetId<DivineRight>(),
        ModelDb.GetId<InfusedCore>(),
        ModelDb.GetId<LizardTail>(),
        ModelDb.GetId<PaelsEye>(),
        ModelDb.GetId<PhylacteryUnbound>(),
        ModelDb.GetId<RingOfTheDrake>(),
        ModelDb.GetId<RingOfTheSnake>(),
        ModelDb.GetId<RoyalPoison>(),
        ModelDb.GetId<RunicPyramid>(),
        ModelDb.GetId<SongBow>(),
        ModelDb.GetId<Storyteller>(),
        ModelDb.GetId<SwordOfStone>(),
        ModelDb.GetId<TeaOfDiscourtesy>(),
        ModelDb.GetId<TouchOfOrobas>(),
        ModelDb.GetId<WingedBoots>(),
    ];

    /// <summary>
    /// Every relic is slottable except those in <see cref="Unslottable"/> and melted relics
    /// (a melted relic would come back unmelted when swapped out, since ReturnToRelics creates a fresh copy).
    /// </summary>
    public static bool IsSlottable(RelicModel relic) =>
        !Unslottable.Contains(relic.Id) && !relic.IsMelted;
    
    public static void TakeFromRelics(Player player, RelicModel relic)
    {
        if (player.Relics.Contains(relic))
            player.RemoveRelicInternal(relic);
    }

    public static void ReturnToRelics(Player player, ModelId relicId)
    {
        var relic = ModelDb.GetById<RelicModel>(relicId).ToMutable();
        relic.FloorAddedToDeck = player.RunState.TotalFloor;
        player.AddRelicInternal(relic);

        if (LocalContext.IsMe(player))
            NRun.Instance?.GlobalUi.RelicInventory.AnimateRelic(relic);
    }
}