using Discombobulator.DiscombobulatorCode.Commands;
using Discombobulator.DiscombobulatorCode.Relics;
using Discombobulator.DiscombobulatorCode.SlottedRelics.Custom.Basic;
using MegaCrit.Sts2.Core.Context;
using MegaCrit.Sts2.Core.Entities.Orbs;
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

    /// <summary> Creates a mutable slotted relic. Pass the player to apply their saved upgrade levels. </summary>
    public static DiscombobulatorSlottedRelic Create(ModelId relicId, Player? player = null)
    {
        var slotted = (DiscombobulatorSlottedRelic)ForRelic(relicId).ToMutable();
        slotted.RelicId = relicId;
        slotted.ForPlayer = player;
        if (player != null)
        {
            SlottedRelicUpgrades.Apply(player, slotted);
            SlottedRelicModifications.Apply(player, slotted);
        }
        return slotted;
    }

    /// <summary> Creates a mutable slotted relic upgraded to <paramref name="level"/>. </summary>
    public static DiscombobulatorSlottedRelic Create(ModelId relicId, int level)
    {
        var slotted = Create(relicId);
        slotted.ApplyUpgradeLevels(level);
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

    public const int MaxSlotCount = OrbQueue.maxCapacity;

    public static int SlotCount(Player player) =>
        CanSlot(player)
            ? Math.Clamp(
                Math.Max(player.Character.BaseOrbSlotCount, MinSlotCount)
                + SlottedRelicsSpire.ExtraSlots[player] + SlottedRelicsSpire.GainedSlots[player]
                - SlottedRelicsSpire.LostSlots[player],
                MinSlotCount, MaxSlotCount)
            : 0;

    /// <summary>
    /// Out-of-combat tip describing what the relic does when slotted. An inventory relic (mutable) shows its own
    /// upgrade level; a canonical relic shows the base version.
    /// </summary>
    public static IHoverTip? SlottedHoverTip(RelicModel relic)
    {
        if (!IsSlottable(relic))
            return null;

        var slotted = relic.IsMutable ? Create(relic.Id, RelicUpgrades.GetLevel(relic)) : ForRelic(relic);
        if (relic.IsMutable)
            slotted.ForPlayer = relic.Owner;
        var hoverTip = new HoverTip(slotted, slotted.DynamicDescription);

        var slottedTitle = new LocString(TipLocTable, "SLOT_RELIC_SCREEN.slotted_tip_title");
        slottedTitle.Add("Name", slotted.Title.GetFormattedText());
        hoverTip.Title = slottedTitle.GetFormattedText();

        var cooldown = new LocString(TipLocTable, "SLOT_RELIC_SCREEN.slotted_tip_cooldown");
        cooldown.Add("MaxCooldown", slotted.MaxCooldown);
        hoverTip.Description = InsertBeforeGreyNote(hoverTip.Description, cooldown.GetFormattedText());
        return hoverTip;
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
        ModelDb.GetId<ToolBelt>(),
        ModelDb.GetId<TrickCard>(),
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
    
    /// <summary>
    /// Removes the relic from the inventory to be slotted, moving its upgrade level to <see cref="SlottedRelicUpgrades"/>.
    /// When swapping, call <see cref="ReturnToRelics"/> for the outgoing relic first: levels are keyed by relic id.
    /// </summary>
    public static void TakeFromRelics(Player player, RelicModel relic)
    {
        if (!player.Relics.Contains(relic))
            return;

        SlottedRelicUpgrades.SetLevel(player, relic.Id, RelicUpgrades.GetLevel(relic));
        player.RemoveRelicInternal(relic);
    }

    /// <summary> Puts a slotted relic back in the inventory as a fresh copy, carrying its upgrade level over. </summary>
    public static void ReturnToRelics(Player player, ModelId relicId)
    {
        var relic = ModelDb.GetById<RelicModel>(relicId).ToMutable();
        relic.FloorAddedToDeck = player.RunState.TotalFloor;
        RelicUpgrades.SetLevel(relic, SlottedRelicUpgrades.Level(player, relicId));
        SlottedRelicUpgrades.SetLevel(player, relicId, 0);
        player.AddRelicInternal(relic);

        if (LocalContext.IsMe(player))
            NRun.Instance?.GlobalUi.RelicInventory.AnimateRelic(relic);
    }
}