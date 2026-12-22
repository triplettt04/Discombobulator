// Imports runs saved by the mod (runs.jsonl), tagged source = 'local', so the same views and queries work on them.
//   node scripts/import-jsonl.mjs [path/to/runs.jsonl]                       local database, no Cloudflare account
//   node scripts/import-jsonl.mjs [path/to/runs.jsonl] --remote --url <url>  the deployed Worker's /runs url
// --remote posts each row to the Worker, which validates and stores it like a player's upload (a long run is too big
// to inline in a D1 SQL statement). --url defaults to the DISCOMBOBULATOR_ANALYTICS_URL environment variable.
// Without a path, it reads every runs.jsonl the mod has written on this computer, one per game account.
// Rows already present (same run_id) are skipped, so re-importing is safe.
import { createHash, randomUUID } from 'node:crypto';
import { execFileSync } from 'node:child_process';
import { existsSync, mkdtempSync, readdirSync, readFileSync, rmSync, writeFileSync } from 'node:fs';
import { tmpdir } from 'node:os';
import { basename, join } from 'node:path';
import { rowProblem } from '../src/row.mjs';

const args = process.argv.slice(2);
const remote = args.includes('--remote');
const urlIndex = args.indexOf('--url');
const url = urlIndex >= 0 ? args[urlIndex + 1] : process.env.DISCOMBOBULATOR_ANALYTICS_URL;
const userFolder = join(process.env.APPDATA ?? '', 'SlayTheSpire2');
const givenPath = args.find((a, i) => !a.startsWith('--') && args[i - 1] !== '--url');

const subfolders = (folder) =>
  existsSync(folder)
    ? readdirSync(folder, { withFileTypes: true }).filter((e) => e.isDirectory()).map((e) => join(folder, e.name))
    : [];

// The mod's ModStorage folder is <platform>/<account id>/mod_data/discombobulator-<hash>
const defaultPaths = () =>
  subfolders(userFolder)
    .flatMap(subfolders)
    .flatMap((account) => subfolders(join(account, 'mod_data')))
    .filter((folder) => /^discombobulator-[0-9a-f]+$/.test(basename(folder)))
    .map((folder) => join(folder, 'data', 'runs.jsonl'));

const paths = (givenPath ? [givenPath] : defaultPaths()).filter((path) => existsSync(path));

if (paths.length === 0) {
  console.error(`No runs file at ${givenPath ?? userFolder}. Finish a Discombobulator run with the game's Upload Data setting on first.`);
  process.exit(1);
}
if (remote && !url) {
  console.error('--remote needs the Worker url: --url https://<worker>.workers.dev/runs');
  process.exit(1);
}

// Rows saved before the mod wrote run_id get a stable one from their content
const withRunId = (run, line) =>
  run.run_id ? run : { ...run, run_id: createHash('sha256').update(line).digest('hex').slice(0, 32) };

const rows = [];
const problems = new Map();
for (const line of paths.flatMap((path) => readFileSync(path, 'utf8').split('\n'))) {
  if (!line.trim()) continue;
  let run;
  try {
    run = JSON.parse(line);
  } catch {
    problems.set('Not JSON.', (problems.get('Not JSON.') ?? 0) + 1);
    continue;
  }
  run = withRunId(run, line);
  const problem = rowProblem(run);
  if (problem) {
    problems.set(problem, (problems.get(problem) ?? 0) + 1);
    continue;
  }
  rows.push(run);
}
for (const [problem, count] of problems) console.warn(`Skipped ${count} row(s): ${problem}`);
console.log(`Importing ${rows.length} run(s) from ${paths.join(', ')} into the ${remote ? 'deployed' : 'local'} database...`);

if (remote) {
  const counts = { stored: 0, present: 0, failed: 0 };
  for (const run of rows) {
    const response = await fetch(url, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', 'X-Run-Source': 'local' },
      body: JSON.stringify(run),
    });
    if (response.status === 201) counts.stored++;
    else if (response.ok) counts.present++;
    else {
      counts.failed++;
      console.warn(`${run.run_id}: ${response.status} ${await response.text()}`);
      if (response.status === 429) await new Promise((resolve) => setTimeout(resolve, 60_000));
    }
  }
  console.log(`Stored ${counts.stored}, already present ${counts.present}, failed ${counts.failed}.`);
} else {
  const sql = (value) => `'${String(value).replaceAll("'", "''")}'`;
  const statements = rows.map(
    (run) =>
      `INSERT OR IGNORE INTO runs (id, run_id, received_at, source, payload) VALUES (` +
      `${sql(randomUUID())}, ${sql(run.run_id)}, ${sql(new Date().toISOString())}, 'local', ${sql(JSON.stringify(run))});`,
  );
  const dir = mkdtempSync(join(tmpdir(), 'disco-import-'));
  const file = join(dir, 'import.sql');
  writeFileSync(file, statements.join('\n'));
  try {
    execFileSync(
      'npx',
      ['wrangler', 'd1', 'execute', 'discombobulator-analytics', '--local', `--file=${file}`, '--yes'],
      { stdio: 'inherit', shell: process.platform === 'win32' },
    );
  } finally {
    rmSync(dir, { recursive: true, force: true });
  }
}
