// Loads the version list and per-version snapshots (see ../src/index.ts), and adds snapshots together so several
// minor versions can be shown as one. Every query returns sums, so adding is enough: rows with the same key columns
// are added up.

import { newestFirst } from './util.js';

/** The columns that identify a row in each section; every other column is a count to add up */
const KEYS = {
  summary: [],
  overview: ['game_mode', 'ascension', 'num_players'],
  card_picks: ['card'],
  card_plays: ['card'],
  relic_choices: ['relic'],
  slotted_relics: ['relic'],
  mechanics: ['prefix', 'item'],
  events: ['event', 'option'],
  event_picks: ['pick'],
  merchant: ['kind', 'item'],
  potions: ['potion'],
  run_ends: ['game_mode', 'ascension', 'act', 'floor', 'victory', 'abandoned', 'killed_by', 'last_room', 'last_type'],
  encounters: ['act', 'encounter', 'room_type'],
  fight_counts: ['act', 'measure', 'value'],
  reroll_picks: ['kind', 'card'],
  ancients: ['ancient', 'option'],
  item_fights: ['kind', 'item'],
  upgrades: ['kind', 'item', 'upgraded'],
  herbs_mushrooms: ['act', 'prefix', 'item'],
};

const getJson = async (url) => {
  const response = await fetch(url);
  if (!response.ok) throw new Error(`${url}: ${response.status}`);
  return response.json();
};

/** { versions: [{ version: 'v0.4', runs, players, releases }], players } */
export async function loadVersions() {
  const list = await getJson('/data/versions.json');
  list.versions.sort((a, b) => newestFirst(a.version, b.version));
  return list;
}

/** The snapshot shape this page reads: SNAPSHOT_SCHEMA in src/index.ts. It goes in the address, so a browser holding a
 *  cached snapshot of an older shape fetches the new one (the Worker ignores it) */
const SNAPSHOT_SCHEMA = 8;

const snapshots = new Map();
/** One minor version's snapshot, fetched once */
export function loadSnapshot(version) {
  if (!snapshots.has(version)) snapshots.set(version, getJson(`/data/stats/${encodeURIComponent(version)}.json?schema=${SNAPSHOT_SCHEMA}`));
  return snapshots.get(version);
}

/** Several snapshots' sections added together */
export function merge(list) {
  if (list.length === 1) return list[0].sections;
  const out = {};
  for (const [section, keys] of Object.entries(KEYS)) {
    const rows = new Map();
    for (const snap of list) {
      for (const row of snap.sections[section] ?? []) {
        const id = JSON.stringify(keys.map((k) => row[k]));
        const into = rows.get(id);
        if (!into) { rows.set(id, { ...row }); continue; }
        for (const [k, v] of Object.entries(row)) {
          if (keys.includes(k) || typeof v !== 'number') continue;
          into[k] = (into[k] ?? 0) + v;
        }
      }
    }
    out[section] = [...rows.values()];
  }
  return out;
}

/** The newest release time of the snapshots, for the header */
export const generatedAt = (list) => list.map((s) => s.generated_at).sort().at(-1);
