// Bundles the stats page's code (stats/web/app.js and what it imports, Observable Plot included) into
// stats/public/build/app.js, which index.html loads. stats/public/build/ is generated (gitignored).
//   node scripts/stats-build.mjs   (`npm run stats:build`; stats:dev and stats:deploy run it first)
import { build } from 'esbuild';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');

export const options = {
  entryPoints: [join(root, 'stats', 'web', 'app.js')],
  outdir: join(root, 'stats', 'public', 'build'),
  bundle: true,
  format: 'esm',
  minify: true,
  sourcemap: true,
  target: 'es2022',
  logLevel: 'info',
};

if (process.argv[1] === fileURLToPath(import.meta.url)) await build(options);
