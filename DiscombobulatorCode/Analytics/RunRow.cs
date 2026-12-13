using BaseLib.Abstracts;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Discombobulator.DiscombobulatorCode.SlottedRelics;
using MegaCrit.Sts2.Core.Entities.Players;
using MegaCrit.Sts2.Core.Localization;
using MegaCrit.Sts2.Core.Modding;
using MegaCrit.Sts2.Core.Models;
using MegaCrit.Sts2.Core.Platform;
using MegaCrit.Sts2.Core.Rooms;
using MegaCrit.Sts2.Core.Runs.History;
using MegaCrit.Sts2.Core.Saves;
using MegaCrit.Sts2.Core.Saves.Runs;
using MegaCrit.Sts2.Core.Debug;

namespace Discombobulator.DiscombobulatorCode.Analytics;

/// <summary>
/// Builds the analytics row for one finished run, from the local player's point of view.
/// Model ids are written exactly as the game stores them. Bump <see cref="Schema"/> when a field changes meaning.
/// </summary>
internal static class RunRow
{
    public const int Schema = 1;

    // Keeps this dataset's player ids unlinkable to other mods' datasets
    private const string HashSalt = "discombobulator-analytics:";

    public static JsonObject Build(SerializableRun run, bool isVictory, bool abandoned, SerializablePlayer me, Player? live)
    {
        var allPoints = run.MapPointHistory.SelectMany(act => act).ToList();
        var lastRoom = allPoints.LastOrDefault()?.Rooms.LastOrDefault();
        string? killedBy = !isVictory && !abandoned && lastRoom != null && lastRoom.RoomType.IsCombatRoom()
            ? lastRoom.ModelId?.Entry
            : null;
        var discoId = ModelDb.GetId<Character.Discombobulator>();
        var uniqueId = SaveManager.Instance.Progress.UniqueId;

        return new JsonObject
        {
            ["schema"] = Schema,
            // One id per player per run, whatever else in the row changes: the server's duplicate check
            ["run_id"] = Hash($"run:{uniqueId}|{run.SerializableRng?.Seed}|{run.StartTime}", 16),
            // The same for every player in one run, so a multiplayer party's rows can be grouped. Built only from what all
            // players' games agree on: each game stamps its own start time, so that is left out. Repeats only if the same
            // party replays the same seed in the same mode and ascension
            ["shared_run_id"] = Hash($"shared:{run.SerializableRng?.Seed}|{run.GameMode}|{run.Ascension}|"
                + string.Join(",", run.Players.Select(p => p.NetId).Order()), 16),
            ["mod_version"] = ModInfo.Version,
            ["mod_source"] = ModInfo.Source,
            ["game_version"] = ReleaseInfoManager.Instance.ReleaseInfo?.Version ?? "NON-RELEASE-VERSION",
            ["build_type"] = PlatformUtil.GetPlatformBranch().ToName(),
            ["other_mods"] = Strings(ModManager.GetLoadedMods()
                .Where(m => m.manifest is { affectsGameplay: true } && m.manifest.id != MainFile.ModId && m.manifest.id != "BaseLib")
                .Select(m => $"{m.manifest!.id}@{m.manifest.version}")),
            ["player_hash"] = PlayerHash(),
            ["character"] = me.CharacterId?.Entry,
            ["local_is_disco"] = me.CharacterId == discoId,
            ["num_players"] = run.Players.Count,
            ["team"] = Strings(run.Players.Select(p => p.CharacterId?.Entry ?? "unknown")),
            ["game_mode"] = run.GameMode.ToString(),
            ["ascension"] = run.Ascension,
            ["victory"] = isVictory,
            ["abandoned"] = abandoned,
            ["floor"] = allPoints.Count,
            ["acts_reached"] = run.MapPointHistory.Count,
            ["killed_by"] = killedBy,
            ["playtime"] = (int)(run.WinTime > 0 ? run.WinTime : run.RunTime),
            ["num_reloads"] = run.NumReloads,
            ["used_debug"] = run.ExtraFields.UsedDebugCommand,
            ["run"] = RunJson(run, me, live),
            ["disco"] = live != null ? SafeDiscoJson(live) : null,
        };
    }

    private static JsonObject RunJson(SerializableRun run, SerializablePlayer me, Player? live)
    {
        // The run-history patch appends slotted relics to the relic list: report them apart
        var relics = me.Relics.Select(r => r.Id?.Entry ?? "unknown").ToList();
        if (live != null)
        {
            foreach (var slotted in SlottedRelicCatalog.SlottedIds(live))
            {
                int index = relics.LastIndexOf(slotted.Entry);
                if (index >= 0)
                    relics.RemoveAt(index);
            }
        }

        return new JsonObject
        {
            ["max_hp"] = me.MaxHp,
            ["hp"] = me.CurrentHp,
            ["gold"] = me.Gold,
            ["deck"] = DeckJson(me, live),
            ["relics"] = Strings(relics),
            // Without the live player, slotted relics can't be told apart and stay in "relics"
            ["relics_include_slotted"] = live == null,
            ["potions"] = Strings(me.Potions.Select(p => p.Id?.Entry ?? "unknown")),
            ["acts"] = Strings(run.Acts.Select(a => a.Id?.Entry ?? "unknown")),
            ["floors"] = FloorsJson(run, me.NetId, live),
        };
    }

    private static JsonArray DeckJson(SerializablePlayer me, Player? live)
    {
        // The saved deck is built from the live deck in order, so index i is the same card in both
        var liveCards = live?.Deck.Cards.ToList();
        bool aligned = liveCards != null && liveCards.Count == me.Deck.Count;
        var deck = new JsonArray();
        for (int i = 0; i < me.Deck.Count; i++)
        {
            var json = Card(me.Deck[i]);
            if (aligned)
                AddModifiers(json, liveCards![i]);
            deck.Add(json);
        }
        return deck;
    }

    private static JsonObject Card(SerializableCard card)
    {
        var json = new JsonObject { ["id"] = card.Id?.Entry ?? "unknown" };
        if (card.CurrentUpgradeLevel > 0)
            json["upg"] = card.CurrentUpgradeLevel;
        if (card.Enchantment?.Id is { } enchantment)
        {
            json["ench"] = enchantment.Entry;
            if (card.Enchantment.Amount != 0)
                json["ench_amt"] = card.Enchantment.Amount;
        }
        if (card.FloorAddedToDeck is { } floor)
            json["floor"] = floor;
        return json;
    }

    /// <summary> The card's BaseLib modifiers (Reroll, permanent Transfers, ...) exactly as they would be saved. </summary>
    private static void AddModifiers(JsonObject json, CardModel card)
    {
        try
        {
            var mods = new JsonArray();
            foreach (var modifier in CardModifier.DirectModifiers(card))
            {
                var save = CardModifier.ModifierSave.FromModifier(modifier);
                var mod = new JsonObject { ["id"] = save.Id?.Entry ?? "unknown" };
                if (save.Amount != 0)
                    mod["amt"] = save.Amount;
                foreach (var (key, value) in save.IntProperties)
                    mod[key] = value;
                foreach (var (key, value) in save.AdditionalProperties)
                    mod[key] = value;
                mods.Add(mod);
            }
            if (mods.Count > 0)
                json["mods"] = mods;
        }
        catch (Exception e)
        {
            json["mods_error"] = e.GetType().Name;
        }
    }

    private static JsonArray FloorsJson(SerializableRun run, ulong playerId, Player? live)
    {
        var tallyByFloor = live != null ? RunTally.ExportByFloor(live) : [];
        var floors = new JsonArray();
        int floorNo = 0;
        for (int act = 0; act < run.MapPointHistory.Count; act++)
        {
            foreach (var point in run.MapPointHistory[act])
            {
                floorNo++;
                JsonObject json;
                try
                {
                    json = FloorJson(point, act, playerId);
                }
                catch (Exception e)
                {
                    json = new JsonObject { ["act"] = act + 1, ["error"] = e.GetType().Name };
                }
                // The mod's counters for this floor's fight (card plays, Siphons, Rerolls, Transfers)
                if (tallyByFloor.TryGetValue(floorNo, out var counters))
                {
                    var tally = new JsonObject();
                    foreach (var (key, count) in counters)
                        tally[key] = count;
                    json["tally"] = tally;
                }
                floors.Add(json);
            }
        }
        return floors;
    }

    private static JsonObject FloorJson(MapPointHistoryEntry point, int act, ulong playerId)
    {
        var room = point.Rooms.LastOrDefault();
        var p = point.GetEntry(playerId);
        var json = new JsonObject
        {
            ["act"] = act + 1,
            ["type"] = point.MapPointType.ToString(),
            ["room"] = room?.ModelId?.Entry,
            ["room_type"] = room?.RoomType.ToString(),
            ["hp"] = p.CurrentHp,
            ["max_hp"] = p.MaxHp,
            ["gold"] = p.CurrentGold,
        };
        if (room != null && room.RoomType.IsCombatRoom())
            json["turns"] = room.TurnsTaken + 1;
        // "room" is the point's last room; an event that leads into a fight is still named here
        if (point.Rooms.FirstOrDefault(r => r.RoomType == RoomType.Event)?.ModelId is { } eventId)
            json["event"] = eventId.Entry;
        // Every room at this point, in order, with the monsters each fight resolved to
        AddIfAny(json, "rooms", point.Rooms.Select(r =>
        {
            var roomJson = new JsonObject { ["room"] = r.ModelId?.Entry, ["room_type"] = r.RoomType.ToString() };
            if (r.RoomType.IsCombatRoom())
                roomJson["turns"] = r.TurnsTaken + 1;
            AddIds(roomJson, "monsters", r.MonsterIds);
            return (JsonNode)roomJson;
        }));

        AddIfNonZero(json, "dmg", p.DamageTaken);
        AddIfNonZero(json, "healed", p.HpHealed);
        AddIfNonZero(json, "max_hp_gained", p.MaxHpGained);
        AddIfNonZero(json, "max_hp_lost", p.MaxHpLost);
        AddIfNonZero(json, "gold_gained", p.GoldGained);
        AddIfNonZero(json, "gold_spent", p.GoldSpent);
        AddIfNonZero(json, "gold_lost", p.GoldLost);
        AddIfNonZero(json, "gold_stolen", p.GoldStolen);
        AddIfNonZero(json, "stolen_loot", p.StolenLoot);
        if (p.IsAffectedByFurCoat)
            json["fur_coat"] = true;

        AddIfAny(json, "card_choices", p.CardChoices.Select(c =>
        {
            var choice = Card(c.Card);
            choice.Remove("floor");
            choice["picked"] = c.wasPicked;
            return (JsonNode)choice;
        }));
        AddIfAny(json, "relic_choices", p.RelicChoices.Select(c =>
            (JsonNode)new JsonObject { ["id"] = c.choice.Entry, ["picked"] = c.wasPicked }));
        AddIfAny(json, "potion_choices", p.PotionChoices.Select(c =>
            (JsonNode)new JsonObject { ["id"] = c.choice.Entry, ["picked"] = c.wasPicked }));
        AddIfAny(json, "ancient_choices", p.AncientChoices.Select(c =>
            (JsonNode)new JsonObject { ["key"] = OptionKey(c.Title), ["picked"] = c.WasChosen }));
        AddIfAny(json, "event_choices", p.EventChoices.Select(EventChoice));
        AddIfAny(json, "rest", p.RestSiteChoices.Select(c => (JsonNode)c));

        AddIds(json, "cards_gained", p.CardsGained.Select(c => c.Id));
        AddIds(json, "cards_removed", p.CardsRemoved.Select(c => c.Id));
        AddIds(json, "cards_upgraded", p.UpgradedCards);
        AddIds(json, "cards_downgraded", p.DowngradedCards);
        AddIfAny(json, "cards_transformed", p.CardsTransformed.Select(t =>
            (JsonNode)new JsonObject { ["from"] = t.OriginalCard.Id?.Entry, ["to"] = t.FinalCard.Id?.Entry }));
        AddIfAny(json, "cards_enchanted", p.CardsEnchanted.Select(e =>
            (JsonNode)new JsonObject { ["card"] = e.Card.Id?.Entry, ["ench"] = e.Enchantment.Entry }));
        AddIds(json, "relics_removed", p.RelicsRemoved);
        AddIds(json, "potions_used", p.PotionUsed);
        AddIds(json, "potions_discarded", p.PotionDiscarded);
        AddIds(json, "bought_relics", p.BoughtRelics);
        AddIds(json, "bought_potions", p.BoughtPotions);
        AddIds(json, "bought_colorless", p.BoughtColorless);
        AddIds(json, "quests_completed", p.CompletedQuests);
        return json;
    }

    // A player rebuilt from a save may lack something the slotted-relic code expects: keep the rest of the row
    private static JsonObject SafeDiscoJson(Player player)
    {
        try
        {
            return DiscoJson(player);
        }
        catch (Exception e)
        {
            return new JsonObject { ["error"] = e.GetType().Name };
        }
    }

    private static JsonObject DiscoJson(Player player)
    {
        var slotted = new JsonArray();
        foreach (var relicId in SlottedRelicCatalog.SlottedIds(player))
        {
            slotted.Add(new JsonObject
            {
                ["relic"] = relicId.Entry,
                ["slotted_as"] = SlottedRelicCatalog.ForRelic(relicId).Id.Entry,
                ["level"] = SlottedRelicUpgrades.Level(player, relicId),
                ["cd_reduction"] = SlottedRelicModifications.CooldownReduction(player, relicId),
                ["cd_penalty"] = SlottedRelicModifications.CooldownPenalty(player, relicId),
                ["doubled"] = SlottedRelicModifications.IsDoubled(player, relicId),
            });
        }

        var tally = new JsonObject();
        foreach (var (key, count) in RunTally.Export(player))
            tally[key] = count;

        return new JsonObject
        {
            ["can_slot"] = SlottedRelicCatalog.CanSlot(player),
            ["slotted"] = slotted,
            ["slots"] = new JsonObject
            {
                ["total"] = SlottedRelicCatalog.SlotCount(player),
                ["bought"] = SlottedRelicsSpire.ExtraSlots[player],
                ["gained"] = SlottedRelicsSpire.GainedSlots[player],
                ["lost"] = SlottedRelicsSpire.LostSlots[player],
            },
            ["merchant_purchases"] = SlottedRelicMerchantSpire.PurchaseCount[player],
            ["tally"] = tally,
        };
    }

    /// <summary> An event option picked: its key, the page it was on, and the values its text showed (gold, HP, ...). </summary>
    private static JsonNode EventChoice(EventOptionHistoryEntry choice)
    {
        var json = new JsonObject { ["option"] = OptionKey(choice.Title) };
        // "EVENT.pages.<PAGE>.options.<OPTION>.title"
        var parts = choice.Title?.LocEntryKey?.Split('.') ?? [];
        int pages = Array.IndexOf(parts, "pages");
        if (pages >= 0 && pages + 1 < parts.Length)
            json["page"] = parts[pages + 1];

        var vars = new JsonObject();
        foreach (var (name, value) in choice.Variables ?? [])
        {
            if (SerializableDynamicVar.FromDynamicVar(value) is not { } v)
                continue;
            vars[name] = v.type switch
            {
                DynamicVarType.Bool => v.boolValue,
                DynamicVarType.String or DynamicVarType.DynamicString => v.stringValue,
                _ => v.decimalValue,
            };
        }
        if (vars.Count > 0)
            json["vars"] = vars;
        return json;
    }

    // "EVENT.pages.INITIAL.options.TRADE.title" → "TRADE", as vanilla's EventChoiceMetric does
    private static string OptionKey(LocString? title)
    {
        var key = title?.LocEntryKey;
        if (string.IsNullOrEmpty(key))
            return "unknown";
        var parts = key.Split('.');
        return parts.Length >= 2 ? parts[^2] : key;
    }

    private static void AddIfNonZero(JsonObject json, string name, int value)
    {
        if (value != 0)
            json[name] = value;
    }

    private static void AddIfAny(JsonObject json, string name, IEnumerable<JsonNode> items)
    {
        var array = new JsonArray(items.ToArray<JsonNode?>());
        if (array.Count > 0)
            json[name] = array;
    }

    private static void AddIds(JsonObject json, string name, IEnumerable<ModelId?> ids) =>
        AddIfAny(json, name, ids.Select(id => (JsonNode)(id?.Entry ?? "unknown")));

    private static JsonArray Strings(IEnumerable<string> values) =>
        new(values.Select(v => (JsonNode)v).ToArray<JsonNode?>());

    /// <summary> This install's anonymous id: a salted hash of the game's random install id, 16 hex characters. </summary>
    public static string PlayerHash() => Hash(SaveManager.Instance.Progress.UniqueId, 8);

    private static string Hash(string value, int bytes)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(HashSalt + value));
        return Convert.ToHexString(hash, 0, bytes).ToLowerInvariant();
    }
}
