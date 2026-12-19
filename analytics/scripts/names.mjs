// Writes stats/public/names.json: the English name of every card, relic, potion, power, encounter, event, event option and
// Ancient the stats site might show, so it shows names instead of ids. Only titles are copied.
//   node scripts/names.mjs [path/to/base-game]   (default: ../../_114, the decompiled game next to this repo)
// Run it again after adding or renaming content. Ids it doesn't find are shown tidied up ("TRUDGE_ON" -> "Trudge On").
import { existsSync, readFileSync, writeFileSync } from 'node:fs';
import { dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const gameDir = resolve(process.argv[2] ?? join(root, '..', '..', '_114'));
const locDirs = [join(gameDir, 'localization', 'eng'), join(root, '..', 'Discombobulator', 'localization', 'eng')];
if (!existsSync(locDirs[0])) console.warn(`No base game text at ${locDirs[0]}: only the mod's names are written.`);

/** Formatting tags such as [gold] don't belong in a name. */
const clean = (text) => text.replace(/\[\/?[a-z_]+\]/gi, '').replace(/\s+/g, ' ').trim();

const read = (file) => {
  const entries = {};
  for (const dir of locDirs) {
    const path = join(dir, file);
    if (existsSync(path)) Object.assign(entries, JSON.parse(readFileSync(path, 'utf8').replace(/^\uFEFF/, '')));
  }
  return entries;
};

const names = { cards: {}, relics: {}, potions: {}, powers: {}, encounters: {}, events: {}, options: {} };
const titles = (file, into) => {
  for (const [key, value] of Object.entries(read(file))) {
    const match = /^([^.]+)\.title$/.exec(key);
    if (match) into[match[1]] = clean(value);
  }
};
titles('cards.json', names.cards);
titles('relics.json', names.relics);
titles('potions.json', names.potions);
titles('powers.json', names.powers);
titles('encounters.json', names.encounters);
titles('events.json', names.events);
titles('ancients.json', names.events);

// Event options are keyed "EVENT.OPTION"; the first page that has the option names it
for (const file of ['events.json', 'ancients.json']) {
  for (const [key, value] of Object.entries(read(file))) {
    const match = /^([^.]+)\.pages\.[^.]+\.options\.([^.]+)\.title$/.exec(key);
    if (match && !names.options[`${match[1]}.${match[2]}`]) names.options[`${match[1]}.${match[2]}`] = clean(value);
  }
}

const out = join(root, 'stats', 'public', 'names.json');
writeFileSync(out, JSON.stringify(names) + '\n');
console.log(
  `Wrote ${out}: ` + Object.entries(names).map(([kind, map]) => `${Object.keys(map).length} ${kind}`).join(', '),
);
