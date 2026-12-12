// Runs every queries/*.sql against D1 and writes one CSV per query to reports/.
//   node scripts/report.mjs --local    (the local database filled by import-jsonl.mjs)
//   node scripts/report.mjs --remote   (the deployed database)
//   node scripts/report.mjs --local 05  (only queries whose file name contains "05")
import { execFileSync } from 'node:child_process';
import { mkdirSync, readdirSync, writeFileSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const args = process.argv.slice(2);
const target = args.includes('--remote') ? '--remote' : '--local';
const filter = args.find((a) => !a.startsWith('--'));

const csvCell = (value) => {
  if (value === null || value === undefined) return '';
  const text = String(value);
  return /[",\n]/.test(text) ? `"${text.replaceAll('"', '""')}"` : text;
};

// wrangler may print notices before the JSON: take it from the first line that opens the array
const parseJson = (output, name) => {
  const start = output.search(/^\s*\[/m);
  if (start < 0) throw new Error(`${name}: no JSON in wrangler's output:\n${output}`);
  return JSON.parse(output.slice(start));
};

const outDir = join(root, 'reports');
mkdirSync(outDir, { recursive: true });

for (const name of readdirSync(join(root, 'queries')).filter((f) => f.endsWith('.sql')).sort()) {
  if (filter && !name.includes(filter)) continue;
  const output = execFileSync(
    'npx',
    ['wrangler', 'd1', 'execute', 'discombobulator-analytics', target, `--file=${join(root, 'queries', name)}`, '--json'],
    { encoding: 'utf8', shell: process.platform === 'win32', maxBuffer: 64 * 1024 * 1024 },
  );
  const results = parseJson(output, name);
  const rows = results.at(-1)?.results ?? [];
  const columns = rows.length ? Object.keys(rows[0]) : [];
  const csv = [columns.join(','), ...rows.map((row) => columns.map((c) => csvCell(row[c])).join(','))].join('\n');
  const file = join(outDir, name.replace(/\.sql$/, '.csv'));
  writeFileSync(file, csv + '\n');
  console.log(`${name}: ${rows.length} row(s) -> ${file}`);
}
