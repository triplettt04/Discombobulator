// The stats site's Worker. The pages in public/ are served as static files; this code answers only:
//   /data/versions.json       the minor versions with clean runs, newest first: runs, players and releases of each
//   /data/stats/<key>.json    every query in ../queries, run over one minor version's runs ('v0.4' = v0.4.0, v0.4.1, …)
// Releases are grouped by minor version: under semantic versioning a patch plays the same. Every query returns sums,
// never ratios, so the page can add several versions' snapshots together.
// Both come from the stats_snapshot table (migrations/0002_stats_snapshot.sql), so a visitor reads one row instead of
// running the queries. The hourly cron refreshes the version list and the two stalest snapshots; a snapshot nobody has
// built yet is built on its first request.
//
// Why so few at a time: the free plan allows 50 D1 queries per invocation, and one snapshot is 23 of them (two
// snapshots plus the cron's own 3 make 49).

import overview from '../../queries/01_overview.sql';
import cardPicks from '../../queries/02_card_picks.sql';
import cardPlays from '../../queries/03_card_plays.sql';
import relicChoices from '../../queries/04_relic_choices.sql';
import slottedRelics from '../../queries/05_slotted_relics.sql';
import mechanics from '../../queries/06_mechanics.sql';
import events from '../../queries/07_events.sql';
import eventPicks from '../../queries/08_event_picks.sql';
import merchant from '../../queries/09_merchant.sql';
import potions from '../../queries/10_potions.sql';
import deaths from '../../queries/11_deaths.sql';
import encounters from '../../queries/12_encounters.sql';
import perFight from '../../queries/13_per_fight.sql';
import abandons from '../../queries/14_abandons.sql';
import rerollPicks from '../../queries/15_reroll_picks.sql';
import ancients from '../../queries/16_ancients.sql';
import usageFights from '../../queries/17_usage_fights.sql';
import upgrades from '../../queries/18_upgrades.sql';
import runFloors from '../../queries/19_run_floors.sql';
import deckFights from '../../queries/20_deck_fights.sql';
import fightCounts from '../../queries/21_fight_counts.sql';
import herbsMushrooms from '../../queries/22_herbs_mushrooms.sql';

interface Env {
  DB: D1Database;
}

/** The headline numbers. Counts only: no player_hash, run id or timestamp leaves the database. */
const SUMMARY = `
SELECT count(*) AS runs, coalesce(sum(victory), 0) AS wins, count(DISTINCT player_hash) AS players,
       (SELECT count(*) FROM standard_runs) AS standard_runs,
       (SELECT coalesce(sum(victory), 0) FROM standard_runs) AS standard_wins,
       (SELECT coalesce(sum(floor), 0) FROM standard_runs) AS standard_floor,
       (SELECT count(*) FROM v_floors f JOIN clean_runs r ON r.id = f.run_id WHERE f.turns IS NOT NULL) AS fights,
       (SELECT count(*) FROM v_floors f JOIN standard_runs r ON r.id = f.run_id WHERE f.turns IS NOT NULL) AS standard_fights,
       (SELECT coalesce(sum(f.dmg), 0) FROM v_floors f JOIN standard_runs r ON r.id = f.run_id WHERE f.turns IS NOT NULL) AS standard_dmg,
       (SELECT coalesce(sum(f.turns), 0) FROM v_floors f JOIN standard_runs r ON r.id = f.run_id WHERE f.turns IS NOT NULL) AS standard_turns,
       (SELECT count(*) FROM v_floors f JOIN clean_runs r ON r.id = f.run_id WHERE f.type = 'Shop') AS shop_visits
FROM clean_runs`;

/** Each key becomes a section of a snapshot, read by public/app.js. */
const QUERIES: Record<string, string> = {
  summary: SUMMARY,
  overview,
  card_picks: cardPicks,
  card_plays: cardPlays,
  relic_choices: relicChoices,
  slotted_relics: slottedRelics,
  mechanics,
  events,
  event_picks: eventPicks,
  merchant,
  potions,
  deaths,
  encounters,
  per_fight: perFight,
  abandons,
  reroll_picks: rerollPicks,
  ancients,
  usage_fights: usageFights,
  upgrades,
  run_floors: runFloors,
  deck_fights: deckFights,
  fight_counts: fightCounts,
  herbs_mushrooms: herbsMushrooms,
};

/** Bumped when the snapshot's shape changes; a saved snapshot with another number is rebuilt before it is served.
 *  Bump SNAPSHOT_SCHEMA in web/data.js with it, so browsers don't keep a cached copy of the old shape. */
const SNAPSHOT_SCHEMA = 6;

const VERSIONS = '_versions';
/** Snapshots kept for this many of the newest minor versions */
const MAX_VERSIONS = 12;
/** Snapshots refreshed per cron run (23 queries each, under the 50-query limit) */
const PER_CRON = 2;

/** "v0.3.1" -> "v0.3"; a version without a patch number is its own minor version */
const minorOf = (version: string) => /^(v?\d+\.\d+)/.exec(version)?.[1] ?? version;

/** The queries read clean_runs and standard_runs; for one minor version, both are narrowed to its releases. Only a
 *  name after FROM or JOIN is a table: a column alias such as "AS standard_runs" stays as it is. */
const forVersion = (sql: string) =>
  sql.replace(
    /\b(FROM|JOIN)(\s+)(clean_runs|standard_runs)\b/gi,
    "$1$2(SELECT * FROM $3 WHERE mod_version = ?1 OR substr(mod_version, 1, length(?1) + 1) = ?1 || '.')",
  );

/** "v0.10.2" sorts after "v0.9.0" */
const newestFirst = (a: string, b: string) => {
  const pa = a.replace(/^v/, '').split(/[.-]/), pb = b.replace(/^v/, '').split(/[.-]/);
  for (let i = 0; i < Math.max(pa.length, pb.length); i++) {
    const na = Number(pa[i] ?? 0), nb = Number(pb[i] ?? 0);
    if (Number.isNaN(na) || Number.isNaN(nb)) {
      const c = (pb[i] ?? '').localeCompare(pa[i] ?? '');
      if (c) return c;
    } else if (na !== nb) return nb - na;
  }
  return 0;
};

async function save(env: Env, key: string, value: unknown): Promise<string> {
  const generatedAt = new Date().toISOString();
  const body = JSON.stringify({ generated_at: generatedAt, ...(value as object) });
  await env.DB.prepare(
    `INSERT INTO stats_snapshot (version, generated_at, body) VALUES (?, ?, ?)
     ON CONFLICT (version) DO UPDATE SET generated_at = excluded.generated_at, body = excluded.body`,
  )
    .bind(key, generatedAt, body)
    .run();
  return body;
}

interface Version { version: string; runs: number; players: number; releases: string[] }

/** The minor versions, newest first. Player counts are worked out here so no player_hash leaves the Worker. */
async function buildVersions(env: Env): Promise<{ body: string; keys: string[] }> {
  const { results } = await env.DB.prepare(
    `SELECT mod_version AS version, player_hash AS player, count(*) AS runs FROM clean_runs
     WHERE mod_version IS NOT NULL GROUP BY mod_version, player_hash`,
  ).all<{ version: string; player: string; runs: number }>();
  const byMinor = new Map<string, { runs: number; players: Set<string>; releases: Set<string> }>();
  const everyone = new Set<string>();
  for (const r of results) {
    const minor = minorOf(r.version);
    const entry = byMinor.get(minor) ?? { runs: 0, players: new Set(), releases: new Set() };
    entry.runs += r.runs;
    entry.players.add(r.player);
    entry.releases.add(r.version);
    byMinor.set(minor, entry);
    everyone.add(r.player);
  }
  const versions: Version[] = [...byMinor]
    .map(([version, e]) => ({
      version,
      runs: e.runs,
      players: e.players.size,
      releases: [...e.releases].sort(newestFirst),
    }))
    .sort((a, b) => newestFirst(a.version, b.version))
    .slice(0, MAX_VERSIONS);
  const body = await save(env, VERSIONS, { versions, players: everyone.size });
  return { body, keys: versions.map((v) => v.version) };
}

async function buildSnapshot(env: Env, key: string): Promise<string> {
  const statements = Object.values(QUERIES).map((sql) => env.DB.prepare(forVersion(sql)).bind(key));
  const results = await env.DB.batch(statements);
  const sections: Record<string, unknown[]> = {};
  Object.keys(QUERIES).forEach((name, i) => (sections[name] = results[i].results));
  return save(env, key, { snapshot_schema: SNAPSHOT_SCHEMA, version: key, sections });
}

/** A saved snapshot, unless it was built in an older shape */
const current = (body: string | null) => {
  if (!body) return null;
  try {
    return (JSON.parse(body) as { snapshot_schema?: number }).snapshot_schema === SNAPSHOT_SCHEMA ? body : null;
  } catch {
    return null;
  }
};

const read = (env: Env, key: string) =>
  env.DB.prepare('SELECT body FROM stats_snapshot WHERE version = ?').bind(key).first<string>('body');

/** The saved version list, unless it was saved before versions were grouped by minor version */
const readVersions = async (env: Env) => {
  const body = await read(env, VERSIONS);
  return body && body.includes('"releases"') ? body : (await buildVersions(env)).body;
};

const json = (body: string) =>
  new Response(body, {
    headers: { 'Content-Type': 'application/json; charset=utf-8', 'Cache-Control': 'public, max-age=600' },
  });

export default {
  async fetch(request: Request, env: Env): Promise<Response> {
    if (request.method !== 'GET' && request.method !== 'HEAD') return new Response('GET only.', { status: 405 });
    const path = new URL(request.url).pathname;

    if (path === '/data/versions.json') return json(await readVersions(env));

    const match = /^\/data\/stats\/([^/]+)\.json$/.exec(path);
    if (match) {
      const key = decodeURIComponent(match[1]);
      const saved = current(await read(env, key));
      if (saved) return json(saved);
      // Build it only for a version the list knows, so a made-up name can't make the Worker run queries
      const versions = JSON.parse(await readVersions(env)) as {
        versions: { version: string }[];
      };
      if (!versions.versions.some((v) => v.version === key)) return new Response('No such version.', { status: 404 });
      return json(await buildSnapshot(env, key));
    }

    return new Response('Not found.', { status: 404 });
  },

  async scheduled(_controller: ScheduledController, env: Env, ctx: ExecutionContext): Promise<void> {
    ctx.waitUntil(
      (async () => {
        const { keys } = await buildVersions(env);
        const { results } = await env.DB.prepare(
          `SELECT version, generated_at FROM stats_snapshot WHERE json_extract(body, '$.snapshot_schema') = ?`,
        )
          .bind(SNAPSHOT_SCHEMA)
          .all<{ version: string; generated_at: string }>();
        const age = new Map(results.map((r) => [r.version, r.generated_at]));
        // Snapshots of versions no longer listed (single releases from before grouping, old minors) are dropped
        await env.DB.prepare(
          `DELETE FROM stats_snapshot WHERE version != ? AND version NOT IN (SELECT value FROM json_each(?))`,
        )
          .bind(VERSIONS, JSON.stringify(keys))
          .run();
        // Missing first, then oldest
        const stalest = [...keys].sort((a, b) => (age.get(a) ?? '').localeCompare(age.get(b) ?? '')).slice(0, PER_CRON);
        for (const key of stalest) await buildSnapshot(env, key);
      })(),
    );
  },
} satisfies ExportedHandler<Env>;
