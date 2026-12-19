// Copies Web Awesome and the site's two fonts from node_modules into stats/public/vendor/, so the stats site serves
// them itself: no CDN, so no visitor's IP address goes to another host. stats/public/vendor/ is generated (gitignored);
// `npm run stats:dev` and `npm run stats:deploy` run this first. To upgrade, bump the versions in package.json.
import { cpSync, existsSync, mkdirSync, readdirSync, rmSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const modules = join(root, 'node_modules');
const out = join(root, 'stats', 'public', 'vendor');

rmSync(out, { recursive: true, force: true });

// Web Awesome's browser build. The loader imports each component from here the first time a page uses it.
const webAwesome = join(modules, '@awesome.me', 'webawesome', 'dist-cdn');
const skip = new Set(['react', 'ssr', 'skills', 'types', 'llms.txt', 'custom-elements.json', 'web-types.json',
  'vscode.html-custom-data.json', 'custom-elements-jsx.d.ts']);
for (const entry of readdirSync(webAwesome)) {
  if (skip.has(entry) || entry.endsWith('.d.ts')) continue;
  cpSync(join(webAwesome, entry), join(out, 'webawesome', entry), { recursive: true });
}

// Fonts (SIL Open Font License): Kreon for headings, IBM Plex Sans for body text and numbers. Latin only.
const fonts = [
  ['@fontsource-variable/kreon', 'kreon-latin-wght-normal.woff2'],
  ['@fontsource/ibm-plex-sans', 'ibm-plex-sans-latin-400-normal.woff2'],
  ['@fontsource/ibm-plex-sans', 'ibm-plex-sans-latin-600-normal.woff2'],
  ['@fontsource/ibm-plex-sans', 'ibm-plex-sans-latin-700-normal.woff2'],
];
mkdirSync(join(out, 'fonts'), { recursive: true });
for (const [pkg, file] of fonts) {
  const from = join(modules, ...pkg.split('/'), 'files', file);
  if (!existsSync(from)) throw new Error(`Missing ${from}: run npm install.`);
  cpSync(from, join(out, 'fonts', file));
}

console.log(`Copied Web Awesome and ${fonts.length} font files to ${out}`);
