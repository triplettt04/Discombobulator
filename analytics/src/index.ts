// Receives one Discombobulator run row per POST /runs and stores it in D1.
// The mod builds the row in DiscombobulatorCode/Analytics/RunRow.cs; src/row.mjs says what a valid row looks like.
// Only the payload is inserted: the filter columns are generated from it (see migrations/).

import { KNOWN_SCHEMAS, rowProblem } from './row.mjs';

interface Env {
  DB: D1Database;
  RATE_LIMITER?: RateLimit;
}

const MAX_BODY = 262_144;

/** Where the row came from: a player's upload, or one of your own runs.jsonl rows sent by scripts/import-jsonl.mjs. */
const SOURCES = ['upload', 'local'];

const reply = (status: number, message?: string) => new Response(message ?? null, { status });

export default {
  async fetch(request: Request, env: Env): Promise<Response> {
    const url = new URL(request.url);
    if (url.pathname !== '/runs') return reply(404);
    if (request.method !== 'POST') return reply(405, 'POST only.');

    if (env.RATE_LIMITER) {
      const ip = request.headers.get('CF-Connecting-IP') ?? 'unknown';
      const { success } = await env.RATE_LIMITER.limit({ key: ip });
      if (!success) return reply(429, 'Too many uploads. Try again later.');
    }

    // Refuse an oversized body before reading it, when the client says how big it is
    if (Number(request.headers.get('Content-Length') ?? 0) > MAX_BODY) return reply(413, 'The run is too large.');
    const body = await request.text();
    if (body.length > MAX_BODY) return reply(413, 'The run is too large.');

    let run: Record<string, unknown>;
    try {
      run = JSON.parse(body);
    } catch {
      return reply(400, 'The body is not JSON.');
    }
    // A schema this Worker doesn't know yet means the mod was released before the Worker was redeployed. 422 tells the
    // mod to keep the row and send it again later, instead of dropping it like a row that's simply wrong
    if (typeof run === 'object' && run !== null && Number.isInteger(run.schema) && !KNOWN_SCHEMAS.includes(run.schema as number))
      return reply(422, 'Unknown schema. Redeploy the Worker with this schema in KNOWN_SCHEMAS.');

    const problem = rowProblem(run);
    if (problem) return reply(400, problem);

    const source = request.headers.get('X-Run-Source') ?? 'upload';
    if (!SOURCES.includes(source)) return reply(400, 'Unknown X-Run-Source.');

    // run_id is one id per player per run, so a retried upload or a re-import is a no-op
    const result = await env.DB.prepare(
      `INSERT OR IGNORE INTO runs (id, run_id, received_at, source, payload) VALUES (?, ?, ?, ?, ?)`,
    )
      .bind(crypto.randomUUID(), run.run_id, new Date().toISOString(), source, body)
      .run();

    return reply(result.meta.changes > 0 ? 201 : 200);
  },
} satisfies ExportedHandler<Env>;
