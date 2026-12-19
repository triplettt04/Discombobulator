// The stats site's Worker. The pages in public/ are served as static files; this code answers only:
//   /data/versions.json       the mod versions with clean runs, newest first, and how many runs each has
//   /data/stats/<key>.json    every query in ../queries, run over one mod version's runs ('v0.4.0') or all of them ('all')
// Both come from the stats_snapshot table (migrations/0002_stats_snapshot.sql), so a visitor reads one row instead of
// running the queries. The hourly cron refreshes the version list and the two stalest snapshots; a snapshot nobody has
// built yet is built on its first request.
//
// Why so few at a time: the free plan allows 50 D1 queries per invocation, and one snapshot is 17 of them.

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

interface Env {
  DB: D1Database;
}

/** The headline numbers. Counts only: no player_hash, run id or timestamp leaves the database. */
const SUMMARY = `
SELECT count(*) AS runs, coalesce(sum(victory), 0) AS wins, count(DISTINCT player_hash) AS players,
       (SELECT count(*) FROM standard_runs) AS standard_runs,
       (SELECT coalesce(sum(victory), 0) FROM standard_runs) AS standard_wins,
       (SELECT count(*) FROM v_floors f JOIN clean_runs r ON r.id = f.run_id WHERE f.turns IS NOT NULL) AS fights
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
};

const ALL = 'all';
const VERSIONS = '_versions';
/** Snapshots kept for this many of the newest versions; older ones still count in 'all'. */
const MAX_VERSIONS = 12;
/** Snapshots refreshed per cron run (17 queries each, under the 50-query limit) */
const PER_CRON = 2;

/** The queries read clean_runs and standard_runs; for one version, both are narrowed to its runs. Only a name after
 *  FROM or JOIN is a table: a column alias such as "AS standard_runs" stays as it is. */
const forVersion = (sql: string) =>
  sql.replace(/\b(FROM|JOIN)(\s+)(clean_runs|standard_runs)\b/gi, '$1$2(SELECT * FROM $3 WHERE mod_version = ?1)');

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

async function buildVersions(env: Env): Promise<{ body: string; keys: string[] }> {
  const { results } = await env.DB.prepare(
    'SELECT mod_version AS version, count(*) AS runs FROM clean_runs WHERE mod_version IS NOT NULL GROUP BY mod_version',
  ).all<{ version: string; runs: number }>();
  const versions = results.sort((a, b) => newestFirst(a.version, b.version)).slice(0, MAX_VERSIONS);
  const body = await save(env, VERSIONS, { versions });
  return { body, keys: [...versions.map((v) => v.version), ALL] };
}

async function buildSnapshot(env: Env, key: string): Promise<string> {
  const statements = Object.values(QUERIES).map((sql) =>
    key === ALL ? env.DB.prepare(sql) : env.DB.prepare(forVersion(sql)).bind(key),
  );
  const results = await env.DB.batch(statements);
  const sections: Record<string, unknown[]> = {};
  Object.keys(QUERIES).forEach((name, i) => (sections[name] = results[i].results));
  return save(env, key, { version: key, sections });
}

const read = (env: Env, key: string) =>
  env.DB.prepare('SELECT body FROM stats_snapshot WHERE version = ?').bind(key).first<string>('body');

const json = (body: string) =>
  new Response(body, {
    headers: { 'Content-Type': 'application/json; charset=utf-8', 'Cache-Control': 'public, max-age=600' },
  });

export default {
  async fetch(request: Request, env: Env): Promise<Response> {
    if (request.method !== 'GET' && request.method !== 'HEAD') return new Response('GET only.', { status: 405 });
    const path = new URL(request.url).pathname;

    if (path === '/data/versions.json') return json((await read(env, VERSIONS)) ?? (await buildVersions(env)).body);

    const match = /^\/data\/stats\/([^/]+)\.json$/.exec(path);
    if (match) {
      const key = decodeURIComponent(match[1]);
      const saved = await read(env, key);
      if (saved) return json(saved);
      // Build it only for a version the list knows, so a made-up name can't make the Worker run queries
      const versions = JSON.parse((await read(env, VERSIONS)) ?? (await buildVersions(env)).body) as {
        versions: { version: string }[];
      };
      if (key !== ALL && !versions.versions.some((v) => v.version === key)) return new Response('No such version.', { status: 404 });
      return json(await buildSnapshot(env, key));
    }

    return new Response('Not found.', { status: 404 });
  },

  async scheduled(_controller: ScheduledController, env: Env, ctx: ExecutionContext): Promise<void> {
    ctx.waitUntil(
      (async () => {
        const { keys } = await buildVersions(env);
        const { results } = await env.DB.prepare('SELECT version, generated_at FROM stats_snapshot').all<{
          version: string;
          generated_at: string;
        }>();
        const age = new Map(results.map((r) => [r.version, r.generated_at]));
        // Missing first, then oldest
        const stalest = [...keys].sort((a, b) => (age.get(a) ?? '').localeCompare(age.get(b) ?? '')).slice(0, PER_CRON);
        for (const key of stalest) await buildSnapshot(env, key);
      })(),
    );
  },
} satisfies ExportedHandler<Env>;
