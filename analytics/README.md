# Discombobulator run analytics

At the end of every run that has a Discombobulator in the party, abandoned runs included, the mod builds one JSON row: deck, relics, slotted relics, every floor's choices, fights and purchases, plus the mod's own counters (card plays, Siphons, Siphons and Cooldown reductions that found no relic, extra Siphon triggers, Rerolls and the options they showed, Transfers, Cooldown changes, slotting and the relics offered for it, merchant services, event picks). The code is in `DiscombobulatorCode/Analytics/`: the row is built in `RunRow.cs`, and gameplay code records counters through `ModAnalytics.cs`.

The game only tells mods that a run ended when its own **Settings → Upload Data** setting is on, the run wasn't abandoned, it isn't the player's very first run, and the game is a release build. With mods loaded, the game sends nothing to Mega Crit itself. Abandoned runs are caught by `Patches/AbandonedRunAnalyticsPatch.cs`, which applies the same checks apart from the abandon one. A run abandoned from the main menu has no live run state left, so the player is rebuilt from the save (`Player.FromSerializable`), which BaseLib fills with the mod's saved fields: counters and slotted relics come through as for any other run.

Where the row goes:

| Setting (mod config → Analytics) | Effect |
|---|---|
| Keep Run Stats on This Computer (on by default) | Appends the row to `runs.jsonl` in the mod's `ModStorage` folder, `%APPDATA%\SlayTheSpire2\<platform>\<account id>\mod_data\discombobulator-<hash>\data\` (on a Mac, `~/Library/Application Support/SlayTheSpire2/` followed by the same folders), and writes it to `last_run.json` there so you can check what was built. Before 0.4.0 these files were in `%APPDATA%\SlayTheSpire2\discombobulator_analytics\`; the mod leaves the old ones where they are |
| Share Anonymous Run Analytics (off until the player opts in) | Posts the row to the Worker in this folder. A post that fails for a reason worth retrying (offline, rate limited, server error) is queued in `pending\` in the same folder and retried after the next successful upload or the next time the Discombobulator is picked. So is a row whose schema the Worker doesn't know yet (it answers 422): it waits in the queue, which keeps the newest 20 rows, until the Worker is redeployed |
| Copy Analytics ID | Copies the player's `player_hash`, so they can ask for their rows to be deleted |

The Share toggle, the Copy button, the consent prompt and uploads all stay hidden or dormant until `DeployedRunsUrl` in `DiscombobulatorCode/Analytics/AnalyticsEndpoint.cs` is set.

## Consent

The player is asked once, the first time they pick the Discombobulator on any character select screen. Turning Share on or off in the settings counts as an answer too. The answer is stored as `AnalyticsConsentVersion`.

When the row starts holding a new kind of data, bump `AnalyticsConsent.CurrentVersion` and update the prompt text in `settings_ui.json` to say what's new. Players who agreed to an older version stop uploading until they are asked again.

## Adding a metric

1. Add a prefix to `ModAnalytics.Keys` and a method to `ModAnalytics` that builds the key.
2. Call that method at the gameplay site.
3. Add or extend a query in `queries/`.

Events need no new metric for the option itself. The game records every option picked in the floor's history, which `v_event_choices` reads. Inside a `DiscombobulatorEvent`, call `TallyPick(choice, …)` only for the choice an option leads to, such as which relic, card or roll result. It is stored as `event_pick:<event>:<choice>:<detail>`. If a player opens an option and backs out (Overclock, Tip the Scale), the game still records that option alongside the one picked next.

Keys are written as fixed strings (never class or enum names) so renames don't split the data. When a field or key changes meaning, bump the schema (see [Releasing a new version](#releasing-a-new-version)).

Fields and counters worth knowing about:

- `abandoned` on the row (and a generated `abandoned` column). An abandoned run has `victory` false and no `killed_by`. `clean_runs` keeps them, so win rates count them as losses.
- `play:` counts every card the player plays, not only the mod's. Filter on `item LIKE 'DISCOMBOBULATOR-%'` for the mod's cards.
- `transfer_amt:` counts the amount every receiver got, as the game's own Transfer totals do.
- Transfers, with the kind (`damage`, `block` or `energy`) first in the item: `transfer_src:` and `transfer_src_amt:` (item `kind:SOURCE`, the card, power or relic making it), `transfer_give:` (`kind:CARD`, each card that gave), `transfer_recv:` (`kind:CARD`, one per receiving card), `transfer_fanout:` (Transfers that reached exactly n cards, 10 meaning 10 or more), `transfer_bonus:` (`kind:SOURCE`, the extra amount Overcharge, Counterweight and the like added, every receiver's share) and `transfer_ally:` / `transfer_ally_amt:` (item `kind:SOURCE`: another player's cards that received a Transfer, and what they got, such as from Time to Share).
- `cooldown:`, `cooldown_amt:`, `cooldown_relic:` and `cooldown_src:` (the card, power or relic behind it) for each change to a slotted relic's cooldown. The item says `cut_` or `raise_`, then `current`, `max` or `siphon`. `siphon` is a power or relic changing the cooldown a Siphon resets to (Grease Can, Relic Circle), one count per modifier, by its own step against the relic's max cooldown. On a relic with an infinite cooldown it is counted but left out of `cooldown_amt:`. These count in the `cut_%` and `raise_%` totals.
- `siphon_fizzle:` (item: the source, as in `siphon_src:`) for Siphons that found no ready slotted relic. A Siphon N that runs out counts every Siphon it had left; Siphon ALL with nothing ready counts 1. `cooldown_fizzle:` counts a Cooldown reduction (one pick, or a reduce-ALL) that found no slotted relic it could reduce. Neither counts while combat is ending.
- `siphon_extra:` (item: `doubled` for a relic doubled by Rusted Workbench, else the power or relic adding triggers, such as Déjà Vu) and `siphon_extra_relic:` (item: the slotted relic) for the extra times a Siphon fired its relic's effect beyond once. Repeat on the relic itself is not counted.
- `reroll:forced` for a card turned into a set card by an effect (Darkstone Periapt). It is a Reroll in the combat history too, so it counts in `reroll_fight:`.
- `reroll_offer:` and `reroll_pick:` for the options a chosen Reroll showed and the one picked. For each chosen Reroll also `reroll_options:` (how many options it showed), `reroll_opt_src:` (each power, relic or enchantment that changed that number: Loaded Dice, Trick Card, Gardening Gloves) and `reroll_skip:` (the card that stayed) if the choice came back empty. A Reroll makes the player pick one, so this should stay at 0; a count here points to a bug.
- `reroll_src:` for every Reroll by its source (the card, power, relic or potion). `reroll_ally:` (item: source) counts Rerolls a player caused on another player's card (Get You Hooked), credited to the player who caused them; the Reroll itself is counted for the card's owner.
- `potion_reroll_src:` for each potion Reroll by its source, and `potion_reroll_offer:` / `potion_reroll_pick:` for the potions a chosen one offered and the one picked (none with Overuse, which picks at random).
- `siphon_pick:` for how each Siphoned relic was picked: `chosen` (from several), `auto` (the only ready one, taken without asking), `random`, `all` (Siphon ALL) or `direct` (an effect Siphoning a set relic, such as Tool Belt).
- `relic_upgrade:` (per relic) with `relic_upgrade_src:`, and `slot_upgrade:` with `slot_upgrade_src:`, for upgrades by source: `merchant`, or the relic or event's id (Tinkerer's Pouch, Rusted Workbench, Touch of Orobas). Relic Fence carries a traded relic's level over, which counts as upgrades from Relic Fence. Upgrades applied before a relic is owned (Shovel+, Black Star+, upgraded rewards, Relic Shrine) aren't counted.
- For each Slot Relic screen: `slot_screen:` (where it was opened), `slot_offer:` (each relic it offered), `slot_held:` (each relic already slotted, so one the player could have swapped out), `slot_kept:` (of those, each one not swapped out), `slot_empty:` (how many slots were empty) and `slot_outcome:` (`empty` for a relic put in an empty slot, `swap`, or `none`).
- `slotted_fights:` for the fights each relic spent slotted.
- Herb and Mushroom keys start with `herb_` or `mushroom_` and are counted per floor too, so they can be read per fight, per act or per run. They are credited to the player who applied the Herb or Mushroom (whose pool it rolls from), and targets (`self`, `ally`, `enemy`) are seen from that player:
  - `_apply:` and `_apply_amt:` (item: target) for each application and the stacks it added.
  - `_apply_src:` and `_apply_src_amt:` (item: `target:SOURCE`) for the same, by the card, relic, power, potion or enchantment that applied them. A slotted relic is written `RELIC_ID:slotted`. Apply Herb and Mushroom with `HerbPower.Give` / `MushroomPower.Give` (or `GiveToAll`), passing the source, never `PowerCmd.Apply` directly; an application without one falls back to the card, or the model whose hook is running, else `unknown`.
  - `_effect:` and `_effect_amt:` (item: `target:POWER`) for each effect rolled, and its amount as rolled (the absolute value, so Mushroom's −1 Strength counts as 1, before Artifact or other modifiers).
  - `_trigger:` for the stacks triggered (each rolls one effect), by source: `turn_start`, or the card or potion that triggered them early. Slotted relics are written as for `_apply_src:`.
  - `_turn:` for each turn start on which exactly n stacks triggered (all of the player's Herbs or Mushrooms added up; turn starts with none aren't counted), and `_turn_no:` for the stacks triggered at the start of turn n of a fight (10 is 10 or later). These and `_trigger:turn_start` are credited to the player whose turn start it was, which differs from the applier only when an ally gave the Herb.
- `myco_offer:` (item `prune:POWER` or `cultivate:POWER`) for each debuff The Mycologist offered; the pick is `event_pick:DISCOMBOBULATOR-THE_MYCOLOGIST:prune:POWER` (or `cultivate`).

## Prerequisite

Install [Node.js](https://nodejs.org) 20 or later, then run this in this folder:

```
npm install
```

## Commands

The Worker is deployed as `runs` at `https://runs.discombobulator-analytics.workers.dev/runs`, which is `DeployedRunsUrl` in `AnalyticsEndpoint.cs`. Commands marked remote need `npx wrangler login` first.

| Command | Does |
|---|---|
| `npm run migrate` (remote), `npm run migrate:local` | Applies new files in `migrations/` |
| `npm run deploy` (remote) | Deploys the Worker in `src/` |
| `npm run report` (remote), `npm run report:local` | Writes one CSV per query in `queries/` to `reports/` |
| `npm run import:local` | Loads your own `runs.jsonl` files (one per game account) into the local database, which needs no Cloudflare account. Add `-- --remote --url <DeployedRunsUrl>` to post it to the Worker instead. Rows are tagged `source = 'local'`, rows that fail `src/row.mjs` are skipped and counted, and rows already present are skipped |
| `npx wrangler d1 execute discombobulator-analytics --remote --command "…"` | Ad-hoc SQL. Use `--local` for the local database |
| `npm run dev` | Runs the Worker locally. Start the game with `DISCOMBOBULATOR_ANALYTICS_URL=http://localhost:8787/runs` to send runs to it |

**On a Mac**, `npm run import:local` can't find your runs by itself, because it looks in the Windows `%APPDATA%` folder. Pass the path to `runs.jsonl` instead, once per game account:

```sh
npm run import:local -- ~/Library/Application\ Support/SlayTheSpire2/<platform>/<account id>/mod_data/discombobulator-<hash>/data/runs.jsonl
```

Replace the parts in `<>` with the folder names on your Mac (`<platform>` is `steam` for Steam players). `Library` is hidden in Finder: use **Go → Go to Folder** and paste `~/Library/Application Support/SlayTheSpire2`. To post to the Worker, add `--remote --url <DeployedRunsUrl>` after the path.

To set it up on another Cloudflare account: `npx wrangler d1 create discombobulator-analytics`, paste the printed id into `database_id` in `wrangler.toml`, then `npm run migrate`, `npm run deploy`, and put the printed URL plus `/runs` in `DeployedRunsUrl`.

## Stats site

`stats/` is a second Worker that shows the queries as one dashboard page, so you don't have to read the CSVs. It reads the same D1 database.

- The page is one filter bar, a chart with generated callouts beside it, and a table below. The filter bar picks the mod versions, a **Topic** (Cards, Relics, Potions, Choices, Runs & fights, Mechanics, Merchant), one of its **Views** (for Cards: Pick rate, Usage, Upgrades, Rerolled away and into, Transfers; for Mechanics: Siphons, Cooldown, Transfers, Rerolls, Mushrooms, Herbs, Relic upgrades), the view's second select (**Against** an outcome: picked vs skipped, win rate vs all runs, floor reached, damage taken or turns per fight; or **By** a grouping or sub-view), attribute filters (rarity, type, cost, pool, screen, room, act, Cooldown reduce or increase, …) and a minimum sample size. Views that mean the same thing in several topics share an id, so switching from Cards to Relics keeps Pick rate. The attribute filters take several values at once; a view can give one a starting value (`defaultAttrs`: Pick rate's **Screen** starts on Reward). The filter bar ends with a search, which narrows the table and names the matching dots in the chart. The table takes the same filters, and a **Compare versions** switch above it shows each measure once per version with Δ. **Clear filters** resets the second row; **Reset sort** puts the table back in its default order. Everything chosen is in the address, so a view can be linked to.
- Releases are grouped by minor version: v0.3 is v0.3.0, v0.3.1 and so on. Several can be chosen at once; the page adds their snapshots together, which is why every query returns sums (wins and runs, picked and offered) and never finished ratios.
- `stats/web/` holds the page's code: `app.js` (state, filter bar, drawing), `insights.js` (every topic and view: its rows, chart, columns and callouts), `charts.js` ([Observable Plot](https://observablehq.com/plot/), ISC), `table.js`, `data.js` (loading and adding snapshots) and `catalog.js`. `npm run stats:build` bundles it with esbuild into `stats/public/build/` (gitignored), which `stats/public/index.html` loads. To add or change a view, edit `insights.js`; if it needs new data, add a query to `queries/` and to `QUERIES` in `stats/src/index.ts`, and the section's key columns to `KEYS` in `data.js`.
- The page is built with [Web Awesome](https://webawesome.com) (MIT), a library of web components: selects, switches, inputs, callouts. Its files and the two fonts (Kreon for headings, IBM Plex Sans for text and numbers, both SIL Open Font License) come from `node_modules` and are copied into `stats/public/vendor/` by `npm run stats:vendor`, which `stats:dev` and `stats:deploy` run first; that folder is gitignored. The site loads nothing from other hosts.
- **Picked vs skipped** is the default outcome for anything offered (cards, relics, slotted relics, potions, chosen Rerolls, Ancient options): the win rate of runs that were offered it and took it, minus the runs that were offered it and never did. Both groups reached the same choice, so it doesn't favour items that only long runs collect the way "runs ending with it vs all runs" does (still there as **Win rate vs all runs**). The queries return `runs_picked`, `wins_picked`, `floor_picked` and the same for `_skipped`. Cards' Usage has the same comparison as **Played vs not played** (runs that ended with the card unplayed, `runs_unplayed` in `03_card_plays.sql`).
- Callouts name the strongest and weakest rows by their gap to the baseline **shrunk by sample size** (`shrunk` in `util.js`: n / (n + 10) of the gap), so a five-run extreme doesn't outrank a fifty-run lead. Tables and the callout sentences show raw values.
- **Mechanics** gathers everything about one mechanic in one view: Siphons (count per fight, by act, sources, pick method, wasted, extra triggers), Cooldown (count, amount, by act, sources, wasted), Transfers (count, amount, by act, cards reached from `transfer_fanout:`, sources), Rerolls (count, by act, causes), Mushrooms and Herbs (effects rolled, effects by act, stacks applied by target, apply sources, stacks per fight, by act, turn start, turn of the fight, trigger sources) and Relic upgrades (sources). Counts in one fight and per act read `13_fight_counts.sql` (Standard and Daily fights); sources read `06_mechanics.sql` (every mode, and each view's note says so). `viewsKind` in `insights.js` builds a mechanic from other kinds, one per By option; a kind's `attrsFor` gives each option its own attribute filters.
- What a card, relic or potion did elsewhere sits with it: **Cards** and **Potions** have Rerolled away and into, **Cards** has Transfers (how often each card gave and received, plus another player's cards receiving them), **Relics** has Extra Siphon triggers by the relic that fired them, and each Pick rate table has a **Bought** column from the Merchant.
- **Choices** sets what players pick in events and Ancients against an outcome: **Event options** (each option's share of its event's picks, from `07_events.sql`; the game records only the option picked, so there is no picked-vs-skipped), **Choices inside options** (what an option acted on or rolled, such as the relic a Relic Fence trade hit or a Lever result, from `08_event_picks.sql`), **Ancient options** (`16_ancients.sql`) and **The Mycologist** (each debuff's prune and cultivate rate against how often it was offered, from `08_event_picks.sql` and the offers in `22_herbs_mushrooms.sql`).
- **Runs & fights** holds Win rate (by Ascension, mode, party size), Survival, Run ends (losses and abandons by act, floor or encounter, from `11_run_ends.sql`) and Encounters (Standard and Daily fights).
- `theme.css` is the only place tokens are set: Web Awesome's `--wa-*` (the fonts, and the mod's colours for light and dark mode, which follow the system setting) and the charts' `--viz-*` series colours, each mode's own validated steps. `style.css` holds the site's own pieces (header band, filter bar, chart and callout panels, table), built only from those tokens.
- `stats/src/index.ts` answers `/data/versions.json` (each minor version with clean runs, newest first, with its runs, players and releases) and `/data/stats/<version>.json` (every query in `queries/` plus a few headline counts, run over that minor version's runs). They are rows of the `stats_snapshot` table (`migrations/0002_stats_snapshot.sql`), so visitors never run the queries. An hourly cron refreshes the version list and the two stalest snapshots, because the free plan allows 50 D1 queries per run and a snapshot takes 19 (two snapshots plus the cron's own 3 queries make 41, which leaves room for 4 more queries before `PER_CRON` must drop to 1); a snapshot that doesn't exist yet is built on its first request, and one saved in an older shape (`SNAPSHOT_SCHEMA`) is rebuilt before it is served. The newest 12 minor versions get a snapshot. Nothing in them identifies a player: no `player_hash`, run id or timestamp.
- `stats/public/catalog.json` holds the English name of every id, and the metadata the filters use: cost, type, rarity and pool for cards, rarity and pool for relics and potions, room type for encounters. `npm run stats:catalog` rewrites it from the mod's and the base game's `localization/eng` and C# source (the game is read from `../../_114`, or pass its folder), and lists any class it couldn't read. Run it after adding or renaming content. Ids it doesn't know are shown tidied up.
- [stats/ROADMAP.md](stats/ROADMAP.md) is the plan for the site.

| Command | Does |
|---|---|
| `npm run stats:dev` | Builds the page and rebuilds it on every change, and serves the site at http://127.0.0.1:8788 (or `PORT`) from the local database. Run `npm run migrate:local` and `npm run import:local` first. After importing, open http://127.0.0.1:8788/__scheduled to refresh the version list and two snapshots, or delete the `stats_snapshot` rows to rebuild them all on the next visit |
| `npm run stats:build` | Bundles `stats/web/` into `stats/public/build/` |
| `npm run stats:catalog` | Rewrites `stats/public/catalog.json` |
| `npm run stats:deploy` (remote) | Builds the page and deploys it as `stats.discombobulator-analytics.workers.dev`. Run `npm run migrate` first, so the remote database has `stats_snapshot` |

## Releasing a new version

Most releases need nothing: every row carries `mod_version`, so group or filter on it when a balance change makes older numbers misleading. New counters and new row fields need nothing either (old rows just lack them). Otherwise:

| When | Do |
|---|---|
| A key or field changes meaning, is renamed or removed | 1. Bump `RunRow.Schema`. 2. Add the new number to `KNOWN_SCHEMAS` in `src/row.mjs`. 3. Filter or split on `schema` in queries that would mix the two meanings. 4. `npm run deploy`. 5. Release the mod. If the mod goes out before the Worker, rows get a 422 and wait in players' upload queues (newest 20 kept), so some can be lost. |
| The database needs a new column or view | Add a new migration (`migrations/0002_….sql`); never edit one that has run on the deployed database. Run `npm run migrate` (and `npm run migrate:local`) before deploying anything that uses it. |
| A check in `src/row.mjs` changes | Older mod versions keep sending the old shape. Make new fields `orNull(...)`, or bump the schema and keep accepting the old shape for older schema numbers. |
| The row collects a new kind of data (more personal, or from outside the run) | Update the consent prompt and raise `CurrentVersion` in `AnalyticsConsent.cs`, so every player is asked again. |

## The data

`migrations/0001_init.sql` defines the `runs` table: one row per player per run, keyed by the row's `run_id`, with the full row in `payload`. In multiplayer each player whose game uploads sends their own row about themselves; `shared_run_id` is the same in every row from one run, so `GROUP BY shared_run_id` puts a party back together. It only repeats if the same party replays the same seed in the same mode and ascension. The filter columns (`ascension`, `victory`, `game_mode` and so on) are generated from the payload, so the Worker and the importer only insert the payload. To filter on another field later, add a migration with `ALTER TABLE runs ADD COLUMN … GENERATED ALWAYS AS (json_extract(payload, '$.field')) VIRTUAL`.

To tell your own rows apart from players' rows, filter on `source` (`upload` from the game, `local` from the importer), `mod_version` or `mod_source` (`ModsDirectory` is a manual or dev install, `SteamWorkshop` is a subscriber).

Views:

| View | One row per |
|---|---|
| `clean_runs` | Run played as the Discombobulator, with no console commands and no other gameplay mods, in any game mode |
| `standard_runs` | Clean run in Standard or Daily mode. Win-rate comparisons use this, so Dread and Blitz don't skew them |
| `v_deck` | Card in the final deck, with enchantment amount and its modifiers (Reroll, permanent Transfers) as JSON in `mods` |
| `v_floors` | Floor (act, type, room, turns, damage, HP). `room` is the floor's last room; `floor_json` also has every room in `rooms`, with monsters, and the event in `event` |
| `v_choices` | Card, relic or potion reward offered, with `picked` |
| `v_relics` | Relic at the end of the run, held or slotted |
| `v_slotted` | Slotted relic at the end of the run, with level and cooldown changes |
| `v_tally` | Mod counter for the whole run (`prefix`, `item`, `n`); prefixes are listed in `ModAnalytics.Keys` |
| `v_floor_tally` | The combat counters (card plays, Siphons, Rerolls, Transfers, potion Rerolls) for one floor, so one fight, with its `room` |
| `v_event_choices` | Event option picked, with its page and the values its text showed (`vars`) |
| `v_ancient_choices` | Ancient option offered, with `picked` |
| `v_floor_items` | Potion used or discarded, card gained, removed, upgraded or downgraded, relic removed, purchase, rest-site choice, quest completed |

The ready-made reports in `queries/` cover overview, card picks, card plays, relic choices, slotted relics, mechanics, events, event picks, merchant services and purchases, potions, run ends (the floor every run ended on, the encounter that killed lost runs and the room abandoned runs were left in), encounters, counts in one fight by act (Siphons, Rerolls, Transfers, Cooldown changes, card plays and mod card plays, Herb and Mushroom stacks), Reroll picks (cards and potions), Ancient choices, item fights (fights in which a card was played, a relic Siphoned or a potion used, and the fights after a card or relic was gained), upgrades, and Herbs and Mushrooms (by act and per run, plus The Mycologist's offers and picks). Offered items also carry picked-vs-skipped run counts. The overview and run-ends reports are split by game mode. They return sums (wins and runs, picked and offered) rather than percentages, so the stats site can add versions together: divide in your spreadsheet.

## Privacy

A row holds no name, Steam ID or IP address. `player_hash` is a salted SHA-256 of the game's random install id, cut to 16 hex characters, so runs from one player can be grouped without identifying them. `shared_run_id` is a salted hash of the seed, mode, ascension and the party's player ids, so it holds no Steam ID either. A player can copy it from the mod's settings to ask for their rows to be deleted:

```
npx wrangler d1 execute discombobulator-analytics --remote --command "DELETE FROM runs WHERE player_hash = '<id>'"
```

The Worker uses the IP only for its rate limit and never stores it.
