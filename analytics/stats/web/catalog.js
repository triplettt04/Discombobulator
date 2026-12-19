// Names and metadata of cards, relics, potions, encounters and the rest, from catalog.json (written by
// analytics/scripts/catalog.mjs). Ids the catalog doesn't know are shown tidied up.

let catalog = { cards: {}, relics: {}, potions: {}, encounters: {}, powers: {}, events: {}, options: {} };

export async function loadCatalog() {
  try {
    const response = await fetch('/catalog.json');
    if (response.ok) catalog = await response.json();
  } catch {
    // Names fall back to tidied ids
  }
}

/** "DISCOMBOBULATOR-TRUDGE_ON" -> "Trudge On" */
export const tidy = (id) =>
  String(id ?? '')
    .replace(/^DISCOMBOBULATOR-/, '')
    .toLowerCase()
    .split('_')
    .map((w) => w.charAt(0).toUpperCase() + w.slice(1))
    .join(' ');

const KINDS = ['cards', 'relics', 'potions', 'encounters', 'powers', 'events'];

/** The name of any id; kind narrows the lookup when an id exists in several kinds */
export const name = (id, kind) => {
  if (id === null || id === undefined || id === '') return '–';
  if (kind && catalog[kind]?.[id]?.name) return catalog[kind][id].name;
  for (const k of KINDS) if (catalog[k]?.[id]?.name) return catalog[k][id].name;
  return tidy(id);
};

export const optionName = (event, option) => catalog.options?.[`${event}.${option}`] ?? name(option);

/** Metadata of an id in one kind: { rarity, type, cost, pool, room } (any may be missing) */
export const meta = (kind, id) => catalog[kind]?.[id] ?? {};

/** Whether an id is the mod's own */
export const isMod = (id) => String(id).startsWith('DISCOMBOBULATOR-');
