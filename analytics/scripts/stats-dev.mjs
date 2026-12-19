// `npm run stats:dev`: bundles stats/web/ into stats/public/build/ and keeps rebuilding it on every change, while
// wrangler serves the site and its data from the local database at http://127.0.0.1:8788 (or the PORT variable's port).
import { spawn } from 'node:child_process';
import { context } from 'esbuild';
import { options } from './stats-build.mjs';

const ctx = await context(options);
await ctx.watch();
console.log('Watching stats/web/ for changes.');

const wrangler = spawn(
  'npx',
  ['wrangler', 'dev', '-c', 'stats/wrangler.toml', '--persist-to', '.wrangler/state', '--test-scheduled', '--port', process.env.PORT ?? '8788'],
  { stdio: 'inherit', shell: process.platform === 'win32' },
);
const stop = () => { wrangler.kill(); ctx.dispose(); };
process.on('SIGINT', stop);
process.on('SIGTERM', stop);
wrangler.on('exit', (code) => { ctx.dispose(); process.exit(code ?? 0); });
