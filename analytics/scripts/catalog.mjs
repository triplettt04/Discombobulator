// Writes stats/public/catalog.json: the English name of every card, relic, potion, power, encounter, event, event option
// and Ancient the stats site might show, and for cards, relics, potions and encounters the metadata it filters on
// (cost, type, rarity, pool, room type). Names come from localization; metadata is read from the C# source of the
// decompiled base game and of the mod, with regexes.
//   node scripts/catalog.mjs [path/to/base-game]   (default: ../../_114, the decompiled game next to this repo)
// Run it again after adding or renaming content. It prints how many classes of each kind it couldn't read, so a new
// way of declaring a card shows up here instead of silently losing its metadata.
import { existsSync, readdirSync, readFileSync, statSync, writeFileSync } from 'node:fs';
import { basename, dirname, join, resolve } from 'node:path';
import { fileURLToPath } from 'node:url';

const root = join(dirname(fileURLToPath(import.meta.url)), '..');
const gameDir = resolve(process.argv[2] ?? join(root, '..', '..', '_114'));
const modDir = join(root, '..');
const models = join(gameDir, 'src', 'Core', 'Models');
const modCode = join(modDir, 'DiscombobulatorCode');
const MOD = 'DISCOMBOBULATOR-';
const MOD_POOL = 'Discombobulator';

const locDirs = [join(gameDir, 'localization', 'eng'), join(modDir, 'Discombobulator', 'localization', 'eng')];
if (!existsSync(locDirs[0])) console.warn(`No base game text at ${locDirs[0]}: only the mod's names are written.`);
if (!existsSync(models)) console.warn(`No base game source at ${models}: only the mod's metadata is written.`);

// ---------- helpers ----------

/** Formatting tags such as [gold] don't belong in a name. */
const clean = (text) => text.replace(/\[\/?[a-z_]+\]/gi, '').replace(/\s+/g, ' ').trim();

/** "BattleTrance" -> "BATTLE_TRANCE", the game's id for a model class */
const idOf = (className) =>
  className
    .replace(/([a-z0-9])([A-Z])/g, '$1_$2')
    .replace(/([A-Z])([A-Z][a-z])/g, '$1_$2')
    .toUpperCase();

/** Every .cs file under a folder */
const csFiles = (dir) => {
  if (!existsSync(dir)) return [];
  const out = [];
  for (const entry of readdirSync(dir)) {
    const path = join(dir, entry);
    if (statSync(path).isDirectory()) out.push(...csFiles(path));
    else if (entry.endsWith('.cs')) out.push(path);
  }
  return out;
};
const text = (path) => readFileSync(path, 'utf8');

const readLoc = (file) => {
  const entries = {};
  for (const dir of locDirs) {
    const path = join(dir, file);
    if (existsSync(path)) Object.assign(entries, JSON.parse(readFileSync(path, 'utf8').replace(/^\uFEFF/, '')));
  }
  return entries;
};
const titles = (file) => {
  const out = {};
  for (const [key, value] of Object.entries(readLoc(file))) {
    const match = /^([^.]+)\.title$/.exec(key);
    if (match) out[match[1]] = clean(value);
  }
  return out;
};

/** Pool name for each class listed in a pools folder: "IroncladCardPool.cs" lists ModelDb.Card<Bash>() -> Bash: Ironclad */
const pools = (folder, suffix, model) => {
  const out = new Map();
  for (const file of csFiles(join(models, folder))) {
    const pool = basename(file, '.cs').replace(suffix, '');
    if (pool === 'Mock' || pool === 'Deprecated') continue;
    for (const m of text(file).matchAll(new RegExp(`ModelDb\\.${model}<(\\w+)>`, 'g'))) if (!out.has(m[1])) out.set(m[1], pool);
  }
  return out;
};

const missed = {};
const miss = (kind, name) => (missed[kind] ??= []).push(name);

// ---------- cards ----------

const cardNames = titles('cards.json');
const cards = {};
const cardPools = pools('CardPools', 'CardPool', 'Card');
for (const file of csFiles(join(models, 'Cards'))) {
  const src = text(file);
  const cls = /class (\w+) : CardModel/.exec(src)?.[1];
  if (!cls) continue;
  const m = /: base\((-?\d+), CardType\.(\w+), CardRarity\.(\w+), TargetType\.\w+/.exec(src);
  const id = idOf(cls);
  if (!m) { miss('cards', cls); continue; }
  cards[id] = {
    cost: /HasEnergyCostX => true/.test(src) ? 'X' : Number(m[1]) < 0 ? null : Number(m[1]),
    type: m[2],
    rarity: m[3],
    pool: cardPools.get(cls) ?? null,
  };
}
for (const file of csFiles(join(modCode, 'Cards'))) {
  const src = text(file);
  for (const m of src.matchAll(/class (\w+)\(\)\s*:\s*DiscombobulatorCard\s*\(\s*(-?\d+)\s*,\s*CardType\.(\w+)\s*,\s*CardRarity\.(\w+)/g))
    cards[MOD + idOf(m[1])] = { cost: Number(m[2]) < 0 ? null : Number(m[2]), type: m[3], rarity: m[4], pool: MOD_POOL };
  for (const m of src.matchAll(/class (\w+)\(\)\s*:\s*DiscombobulatorTokenCard\s*\(\s*(-?\d+)\s*,\s*CardType\.(\w+)/g))
    cards[MOD + idOf(m[1])] = { cost: Number(m[2]) < 0 ? null : Number(m[2]), type: m[3], rarity: 'Token', pool: MOD_POOL };
  for (const m of src.matchAll(/class (\w+)\(\)\s*:\s*Discombobulator\w*Card\b/g))
    if (!cards[MOD + idOf(m[1])]) miss('cards', m[1]);
}

// ---------- relics and potions ----------

/** Base-game classes of one model kind, with their rarity and pool, plus the mod's (any class with a Rarity) */
const rarityKind = ({ folder, model, base, rarityType, modFolder, poolFolder, poolSuffix }) => {
  const out = {};
  const poolOf = pools(poolFolder, poolSuffix, model);
  const rarity = new RegExp(`${rarityType} Rarity =>\\s*${rarityType}\\.(\\w+)`);
  for (const file of csFiles(join(models, folder))) {
    const src = text(file);
    const cls = new RegExp(`class (\\w+) : ${base}\\b`).exec(src)?.[1];
    if (!cls) continue;
    const r = rarity.exec(src)?.[1];
    if (!r) { miss(folder.toLowerCase(), cls); continue; }
    out[idOf(cls)] = { rarity: r, pool: poolOf.get(cls) ?? null };
  }
  // The mod's: a file can hold several classes, and a class can take its rarity from a base class in another file
  const classes = new Map();
  for (const file of csFiles(join(modCode, modFolder))) {
    const src = text(file);
    const decls = [...src.matchAll(/public (abstract |sealed )?(?:partial )?class (\w+)(?:\([^)]*\))?\s*:\s*(\w+)/g)];
    decls.forEach((m, i) => {
      const body = src.slice(m.index, decls[i + 1]?.index ?? src.length);
      classes.set(m[2], { abstract: m[1] === 'abstract ', base: m[3], rarity: rarity.exec(body)?.[1] });
    });
  }
  const rarityOf = (cls, seen = 0) => {
    const c = classes.get(cls);
    return !c || seen > 10 ? undefined : (c.rarity ?? rarityOf(c.base, seen + 1));
  };
  for (const [cls, c] of classes) {
    const r = rarityOf(cls);
    if (!c.abstract && r) out[MOD + idOf(cls)] = { rarity: r, pool: MOD_POOL };
  }
  return out;
};
const relics = rarityKind({
  folder: 'Relics', model: 'Relic', base: 'RelicModel', rarityType: 'RelicRarity', modFolder: 'Relics',
  poolFolder: 'RelicPools', poolSuffix: 'RelicPool',
});
const potions = rarityKind({
  folder: 'Potions', model: 'Potion', base: 'PotionModel', rarityType: 'PotionRarity', modFolder: 'Potions',
  poolFolder: 'PotionPools', poolSuffix: 'PotionPool',
});

// ---------- encounters ----------

const encounters = {};
for (const file of csFiles(join(models, 'Encounters'))) {
  const src = text(file);
  const cls = /class (\w+) : EncounterModel/.exec(src)?.[1];
  if (!cls) continue;
  const r = /RoomType RoomType => RoomType\.(\w+)/.exec(src)?.[1];
  if (!r) { miss('encounters', cls); continue; }
  encounters[idOf(cls)] = { room: r };
}

// ---------- names, and putting it together ----------

/** One kind: every id with a name or metadata, as { name, ...metadata } */
const merge = (names, meta) => {
  const out = {};
  for (const id of new Set([...Object.keys(names), ...Object.keys(meta)])) out[id] = { name: names[id] ?? null, ...meta[id] };
  return out;
};

const eventNames = { ...titles('events.json'), ...titles('ancients.json') };
const options = {};
for (const file of ['events.json', 'ancients.json']) {
  for (const [key, value] of Object.entries(readLoc(file))) {
    const match = /^([^.]+)\.pages\.[^.]+\.options\.([^.]+)\.title$/.exec(key);
    if (match && !options[`${match[1]}.${match[2]}`]) options[`${match[1]}.${match[2]}`] = clean(value);
  }
}

const catalog = {
  cards: merge(cardNames, cards),
  relics: merge(titles('relics.json'), relics),
  potions: merge(titles('potions.json'), potions),
  encounters: merge(titles('encounters.json'), encounters),
  powers: merge(titles('powers.json'), {}),
  events: merge(eventNames, {}),
  options,
};

const out = join(root, 'stats', 'public', 'catalog.json');
writeFileSync(out, JSON.stringify(catalog) + '\n');
console.log(`Wrote ${out}: ` + Object.entries(catalog).map(([kind, map]) => `${Object.keys(map).length} ${kind}`).join(', '));
const withMeta = (map, field) => Object.values(map).filter((x) => x[field] !== undefined).length;
console.log(`With metadata: ${withMeta(catalog.cards, 'type')} cards, ${withMeta(catalog.relics, 'rarity')} relics, ` +
  `${withMeta(catalog.potions, 'rarity')} potions, ${withMeta(catalog.encounters, 'room')} encounters`);
for (const [kind, list] of Object.entries(missed)) console.warn(`Couldn't read ${list.length} ${kind}: ${list.join(', ')}`);
