-- One row per player per finished or abandoned run. Only the payload (the row the mod built) and bookkeeping are written;
-- the filter columns below are generated from the payload, so the Worker and the importer never list them.
-- To filter on a new field later, add a migration with:
--   ALTER TABLE runs ADD COLUMN <name> <type> GENERATED ALWAYS AS (json_extract(payload, '$.<field>')) VIRTUAL;
CREATE TABLE runs (
  id             TEXT NOT NULL PRIMARY KEY,
  run_id         TEXT NOT NULL UNIQUE,   -- from the payload; for rows saved before it existed, a hash of the row
  received_at    TEXT NOT NULL,
  source         TEXT NOT NULL,          -- 'upload' (a player's upload) or 'local' (your imported runs.jsonl)
  payload        TEXT NOT NULL CHECK (json_valid(payload)),

  schema         INTEGER GENERATED ALWAYS AS (json_extract(payload, '$.schema')) VIRTUAL,
  mod_version    TEXT    GENERATED ALWAYS AS (json_extract(payload, '$.mod_version')) VIRTUAL,
  mod_source     TEXT    GENERATED ALWAYS AS (json_extract(payload, '$.mod_source')) VIRTUAL,  -- ModsDirectory or SteamWorkshop
  game_version   TEXT    GENERATED ALWAYS AS (json_extract(payload, '$.game_version')) VIRTUAL,
  player_hash    TEXT    GENERATED ALWAYS AS (json_extract(payload, '$.player_hash')) VIRTUAL,
  character      TEXT    GENERATED ALWAYS AS (json_extract(payload, '$.character')) VIRTUAL,  -- the uploading player's
  local_is_disco INTEGER GENERATED ALWAYS AS (json_extract(payload, '$.local_is_disco')) VIRTUAL,
  num_players    INTEGER GENERATED ALWAYS AS (json_extract(payload, '$.num_players')) VIRTUAL,
  game_mode      TEXT    GENERATED ALWAYS AS (json_extract(payload, '$.game_mode')) VIRTUAL,
  ascension      INTEGER GENERATED ALWAYS AS (json_extract(payload, '$.ascension')) VIRTUAL,
  victory        INTEGER GENERATED ALWAYS AS (json_extract(payload, '$.victory')) VIRTUAL,
  abandoned      INTEGER GENERATED ALWAYS AS (json_extract(payload, '$.abandoned')) VIRTUAL,  -- victory 0, killed_by null
  floor          INTEGER GENERATED ALWAYS AS (json_extract(payload, '$.floor')) VIRTUAL,
  killed_by      TEXT    GENERATED ALWAYS AS (json_extract(payload, '$.killed_by')) VIRTUAL,
  playtime       INTEGER GENERATED ALWAYS AS (json_extract(payload, '$.playtime')) VIRTUAL,
  used_debug     INTEGER GENERATED ALWAYS AS (json_extract(payload, '$.used_debug')) VIRTUAL,
  other_mods     INTEGER GENERATED ALWAYS AS (json_array_length(payload, '$.other_mods')) VIRTUAL,  -- how many other gameplay mods
  shared_run_id  TEXT    GENERATED ALWAYS AS (json_extract(payload, '$.shared_run_id')) VIRTUAL  -- the same for every player in one run
);

CREATE INDEX runs_mod_version ON runs (mod_version);
CREATE INDEX runs_filters ON runs (local_is_disco, used_debug, other_mods, game_mode, ascension);
CREATE INDEX runs_shared_run_id ON runs (shared_run_id);

-- Runs fit for balance numbers: played as the Discombobulator, no console commands, no other gameplay mods.
-- Every game mode is kept (custom runs never reach the table): group or filter on game_mode where modes differ,
-- e.g. win rates, since Dread and Blitz play very differently from Standard.
CREATE VIEW clean_runs AS
SELECT * FROM runs
WHERE local_is_disco = 1 AND used_debug = 0 AND other_mods = 0;

-- Final deck, one row per card. mods is the card's modifier list (Reroll, permanent Transfers) as JSON
CREATE VIEW v_deck AS
SELECT r.id AS run_id, json_extract(c.value, '$.id') AS card, coalesce(json_extract(c.value, '$.upg'), 0) AS upg,
       json_extract(c.value, '$.ench') AS ench, json_extract(c.value, '$.ench_amt') AS ench_amt,
       json_extract(c.value, '$.floor') AS floor_added, json_extract(c.value, '$.mods') AS mods
FROM runs r, json_each(r.payload, '$.run.deck') c;

-- Every floor, in order (floor_no starts at 1)
CREATE VIEW v_floors AS
SELECT r.id AS run_id, f.key + 1 AS floor_no, json_extract(f.value, '$.act') AS act,
       json_extract(f.value, '$.type') AS type, json_extract(f.value, '$.room') AS room,
       json_extract(f.value, '$.room_type') AS room_type, json_extract(f.value, '$.turns') AS turns,
       coalesce(json_extract(f.value, '$.dmg'), 0) AS dmg, json_extract(f.value, '$.hp') AS hp,
       json_extract(f.value, '$.max_hp') AS max_hp, f.value AS floor_json
FROM runs r, json_each(r.payload, '$.run.floors') f;

-- Reward choices: kind is card, relic or potion
CREATE VIEW v_choices AS
SELECT f.run_id, f.floor_no, f.act, 'card' AS kind, json_extract(c.value, '$.id') AS item,
       json_extract(c.value, '$.picked') AS picked
FROM v_floors f, json_each(f.floor_json, '$.card_choices') c
UNION ALL
SELECT f.run_id, f.floor_no, f.act, 'relic', json_extract(c.value, '$.id'), json_extract(c.value, '$.picked')
FROM v_floors f, json_each(f.floor_json, '$.relic_choices') c
UNION ALL
SELECT f.run_id, f.floor_no, f.act, 'potion', json_extract(c.value, '$.id'), json_extract(c.value, '$.picked')
FROM v_floors f, json_each(f.floor_json, '$.potion_choices') c;

-- Relics at the end of the run, held or slotted. Where the row couldn't separate them (relics_include_slotted),
-- a slotted relic shows up in both halves, so those runs' held relics are left out.
CREATE VIEW v_relics AS
SELECT r.id AS run_id, rel.value AS relic, 0 AS slotted
FROM runs r, json_each(r.payload, '$.run.relics') rel
WHERE coalesce(json_extract(r.payload, '$.run.relics_include_slotted'), 0) = 0
UNION ALL
SELECT r.id, json_extract(s.value, '$.relic'), 1
FROM runs r, json_each(r.payload, '$.disco.slotted') s;

-- Slotted relics at the end of the run
CREATE VIEW v_slotted AS
SELECT r.id AS run_id, json_extract(s.value, '$.relic') AS relic, json_extract(s.value, '$.slotted_as') AS slotted_as,
       json_extract(s.value, '$.level') AS level, json_extract(s.value, '$.cd_reduction') AS cd_reduction,
       json_extract(s.value, '$.cd_penalty') AS cd_penalty, json_extract(s.value, '$.doubled') AS doubled
FROM runs r, json_each(r.payload, '$.disco.slotted') s;

-- Run counters: key "prefix:item" (the item can itself hold colons, e.g. event picks).
-- Prefixes are listed in ModAnalytics.Keys (DiscombobulatorCode/Analytics/ModAnalytics.cs).
CREATE VIEW v_tally AS
SELECT r.id AS run_id, t.key AS tally_key,
       CASE WHEN instr(t.key, ':') > 0 THEN substr(t.key, 1, instr(t.key, ':') - 1) ELSE t.key END AS prefix,
       CASE WHEN instr(t.key, ':') > 0 THEN substr(t.key, instr(t.key, ':') + 1) END AS item,
       t.value AS n
FROM runs r, json_each(r.payload, '$.disco.tally') t;

-- The same counters split by fight: one row per counter per floor that had any (card plays, Siphons, Rerolls, Transfers).
-- room is the floor's last room, so the encounter for a fight
CREATE VIEW v_floor_tally AS
SELECT f.run_id, f.floor_no, f.act, f.room, f.room_type, t.key AS tally_key,
       CASE WHEN instr(t.key, ':') > 0 THEN substr(t.key, 1, instr(t.key, ':') - 1) ELSE t.key END AS prefix,
       CASE WHEN instr(t.key, ':') > 0 THEN substr(t.key, instr(t.key, ':') + 1) END AS item,
       t.value AS n
FROM v_floors f, json_each(f.floor_json, '$.tally') t;

-- Options picked in events (several per event when it has more than one page). vars holds the numbers the option showed
CREATE VIEW v_event_choices AS
SELECT f.run_id, f.floor_no, f.act, coalesce(json_extract(f.floor_json, '$.event'), f.room) AS event, e.key AS step,
       json_extract(e.value, '$.option') AS option, json_extract(e.value, '$.page') AS page,
       json_extract(e.value, '$.vars') AS vars
FROM v_floors f, json_each(f.floor_json, '$.event_choices') e
WHERE f.type != 'Ancient';

-- Ancient options: one row per option offered, with picked. option is the option's key (usually the relic it gives).
-- v_event_choices leaves Ancient floors out, so this is where they are
CREATE VIEW v_ancient_choices AS
SELECT f.run_id, f.floor_no, f.act, coalesce(json_extract(f.floor_json, '$.event'), f.room) AS ancient,
       json_extract(a.value, '$.key') AS option, json_extract(a.value, '$.picked') AS picked
FROM v_floors f, json_each(f.floor_json, '$.ancient_choices') a;

-- Items listed per floor: potions used and discarded, cards gained and removed, purchases
CREATE VIEW v_floor_items AS
SELECT f.run_id, f.floor_no, f.act, w.value AS what, i.value AS item
FROM v_floors f,
     -- A JSON list, not a UNION: D1 caps how many SELECTs one compound query may join
     json_each('["potions_used","potions_discarded","cards_gained","cards_removed","cards_upgraded","cards_downgraded",
                "relics_removed","bought_relics","bought_potions","bought_colorless","rest","quests_completed"]') w,
     json_each(f.floor_json, '$.' || w.value) i;

-- Clean runs in the standard modes. Win-rate comparisons use this, so Dread and Blitz runs don't skew them;
-- the overview and deaths reports show every mode side by side.
CREATE VIEW standard_runs AS
SELECT * FROM clean_runs
WHERE game_mode IN ('Standard', 'Daily');
