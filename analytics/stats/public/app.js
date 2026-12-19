// Draws the stats pages from /data/stats.json (the daily snapshot of analytics/queries, see ../src/index.ts) and
// names.json (written by analytics/scripts/names.mjs). Every page is one section of SECTIONS, picked by the URL hash.

const ALL = 'all';

let names = {};
/** The snapshot being shown, and its version key ('v0.4.0' or 'all') */
let data = { sections: {} };
let version = ALL;
/** Snapshots already loaded, by version key */
const loaded = new Map();

// ---------- names ----------

/** "DISCOMBOBULATOR-TRUDGE_ON" -> "Trudge On", for ids names.json doesn't know */
const tidy = (id) =>
  String(id ?? '')
    .replace(/^DISCOMBOBULATOR-/, '')
    .toLowerCase()
    .split('_')
    .map((w) => w.charAt(0).toUpperCase() + w.slice(1))
    .join(' ');

const KINDS = ['cards', 'relics', 'potions', 'powers', 'encounters', 'events'];
/** The name of any card, relic, potion, power, encounter or event id */
const name = (id) => {
  if (id === null || id === undefined || id === '') return '–';
  for (const kind of KINDS) if (names[kind]?.[id]) return names[kind][id];
  return tidy(id);
};
const optionName = (event, option) => names.options?.[`${event}.${option}`] ?? name(option);

// ---------- formats ----------

const fmt = {
  text: (v) => (v === null || v === undefined || v === '' ? '–' : String(v)),
  int: (v) => (v === null || v === undefined ? '–' : Number(v).toLocaleString('en')),
  dec: (v) => (v === null || v === undefined ? '–' : Number(v).toLocaleString('en', { maximumFractionDigits: 2 })),
  pct: (v) => (v === null || v === undefined ? '–' : `${Number(v).toLocaleString('en', { maximumFractionDigits: 1 })}%`),
  delta: (v) =>
    v === null || v === undefined ? '–' : `${v > 0 ? '+' : v < 0 ? '−' : ''}${Math.abs(v).toLocaleString('en', { maximumFractionDigits: 1 })}`,
};

// ---------- column helpers ----------

const col = (key, label, type = 'int', more = {}) => ({ key, label, type, ...more });
const nameCol = (key, label, more = {}) => col(key, label, 'text', { value: (r) => name(r[key]), ...more });
const textCol = (key, label, more = {}) => col(key, label, 'text', more);
const pctBar = (key, label, more = {}) => col(key, label, 'pct', { bar: 'pct', ...more });
const countBar = (key, label, more = {}) => col(key, label, 'int', { bar: 'max', ...more });
const delta = (key, label, more = {}) => col(key, label, 'delta', { bar: 'delta', ...more });

const modCard = (r) => Number(r.mod_card) === 1;
const byPrefix = (...prefixes) => (r) => prefixes.includes(r.prefix);

// Mechanic tally prefixes and items, as shown on the Mechanics page
const MECHANIC_LABELS = {
  'reroll:random': 'Rerolls, random',
  'reroll:chosen': 'Rerolls, chosen',
  'reroll:forced': 'Rerolls, forced by an effect',
  transfer: 'Transfers',
  transfer_amt: 'Amount transferred',
  'cooldown:cut_current': 'Cooldown cuts',
  'cooldown:cut_max': 'Max cooldown cuts',
  'cooldown:raise_current': 'Cooldown raises',
  'cooldown:raise_max': 'Max cooldown raises',
  'cooldown_amt:cut_current': 'Cooldown cut, total turns',
  'cooldown_amt:cut_max': 'Max cooldown cut, total turns',
  'cooldown_amt:raise_current': 'Cooldown raised, total turns',
  'cooldown_amt:raise_max': 'Max cooldown raised, total turns',
};
const mechanicLabel = (r) => {
  const key = r.item ? `${r.prefix}:${r.item}` : r.prefix;
  if (MECHANIC_LABELS[key]) return MECHANIC_LABELS[key];
  if (MECHANIC_LABELS[r.prefix]) return `${MECHANIC_LABELS[r.prefix]}${r.item ? ` (${tidy(r.item)})` : ''}`;
  return `${tidy(r.prefix)}${r.item ? `: ${tidy(r.item)}` : ''}`;
};
/** "cut_current:POTION_BELT" -> ["Cut current", "Potion Belt"] */
const splitChange = (item) => {
  const at = String(item).indexOf(':');
  return at < 0 ? [tidy(item), '–'] : [tidy(item.slice(0, at)), name(item.slice(at + 1))];
};

/** A per-fight distribution (siphon_fight, reroll_fight) as share of fights */
const distribution = (prefix) => {
  const rows = (data.sections.mechanics ?? []).filter((r) => r.prefix === prefix);
  const fights = rows.reduce((sum, r) => sum + Number(r.total), 0);
  return rows
    .map((r) => ({ count: Number(r.item), fights: Number(r.total), share: fights ? (100 * Number(r.total)) / fights : null }))
    .sort((a, b) => a.count - b.count);
};

// ---------- sections ----------

const SECTIONS = [
  {
    id: 'overview',
    title: 'Overview',
    render: (el) => {
      const s = data.sections.summary?.[0] ?? {};
      el.append(
        tiles([
          ['Runs', fmt.int(s.runs), 'every game mode'],
          ['Players', fmt.int(s.players), 'anonymous installs'],
          ['Win rate', s.standard_runs ? fmt.pct((100 * s.standard_wins) / s.standard_runs) : '–', `of ${fmt.int(s.standard_runs)} Standard and Daily runs`],
          ['Fights', fmt.int(s.fights), 'every combat floor'],
        ]),
      );
      el.append(
        table({
          title: version === ALL ? 'Runs by mode, version and Ascension' : 'Runs by mode and Ascension',
          rows: data.sections.overview,
          columns: [
            textCol('game_mode', 'Mode'), version === ALL ? textCol('mod_version', 'Version') : null, col('ascension', 'Ascension'),
            countBar('runs', 'Runs'), col('wins', 'Wins'), pctBar('win_pct', 'Win %'), pctBar('abandon_pct', 'Abandoned %'),
            col('avg_floor', 'Avg floor', 'dec'), col('players', 'Players'),
          ],
        }),
      );
    },
  },
  {
    id: 'cards',
    title: 'Cards',
    intro: 'How often each Discombobulator card is offered and taken as a reward, and how runs that ended with it went.',
    render: (el) => {
      el.append(
        table({
          title: 'Card rewards',
          rows: data.sections.card_picks,
          sort: ['pick_pct', -1],
          columns: [
            nameCol('card', 'Card'), col('offered', 'Offered'), col('picked', 'Picked'), pctBar('pick_pct', 'Pick %'),
            col('runs_ending_with', 'Runs ending with it'), pctBar('win_pct_with', 'Win % with it'),
            delta('win_pct_vs_all', 'vs all runs', { title: 'Win % of runs ending with the card, minus the win % of all runs' }),
          ],
        }),
        table({
          title: 'Card plays',
          intro: 'Among runs that played the card at least once.',
          rows: data.sections.card_plays,
          sort: ['plays_per_fight', -1],
          toggle: { label: 'Show base-game cards', keep: modCard },
          columns: [
            nameCol('card', 'Card'), col('runs_played', 'Runs'), countBar('plays', 'Plays'),
            col('plays_per_run', 'Per run', 'dec'), col('plays_per_fight', 'Per fight', 'dec'),
          ],
        }),
        table({
          title: 'Chosen Rerolls',
          intro: 'When a Reroll lets the player choose, how often each card is offered and picked.',
          rows: data.sections.reroll_picks,
          sort: ['offered', -1],
          toggle: { label: 'Show base-game cards', keep: modCard },
          columns: [nameCol('card', 'Card'), col('offered', 'Offered'), col('picked', 'Picked'), pctBar('pick_pct', 'Pick %')],
        }),
      );
    },
  },
  {
    id: 'relics',
    title: 'Relics',
    render: (el) => {
      el.append(
        table({
          title: 'Relic rewards',
          intro: 'Pick rate when offered, and how runs that ended with the relic (held or slotted) went.',
          rows: data.sections.relic_choices,
          sort: ['runs_ending_with', -1],
          columns: [
            nameCol('relic', 'Relic'), col('offered', 'Offered'), col('picked', 'Picked'), pctBar('pick_pct', 'Pick %'),
            countBar('runs_ending_with', 'Runs ending with it'), col('ended_slotted', 'Ended slotted'),
            pctBar('win_pct_with', 'Win % with it'),
          ],
        }),
        table({
          title: 'Ancients',
          rows: data.sections.ancients,
          sort: ['offered', -1],
          columns: [
            nameCol('ancient', 'Ancient'), textCol('option', 'Option', { value: (r) => optionName(r.ancient, r.option) }),
            col('offered', 'Offered'), col('picked', 'Picked'), pctBar('pick_pct', 'Pick %'),
            pctBar('win_pct_picked', 'Win % when picked'), col('avg_act', 'Avg act', 'dec'),
          ],
        }),
      );
    },
  },
  {
    id: 'slotted',
    title: 'Slotted relics',
    intro: 'Each Slot Relic screen offers relics to slot and shows the ones already slotted, which the player can keep or swap out.',
    render: (el) => {
      el.append(
        table({
          title: 'Slotted relics',
          rows: data.sections.slotted_relics,
          sort: ['fights_slotted', -1],
          columns: [
            nameCol('relic', 'Relic'), col('offered', 'Offered'), col('times_slotted', 'Slotted'),
            pctBar('slot_pct', 'Slot %', { title: 'Times slotted out of times offered' }),
            col('held', 'Held', { title: 'Slot Relic screens it was already slotted on' }),
            pctBar('kept_pct', 'Kept %', { title: 'Of the screens it was already slotted on, the ones where it was not swapped out' }),
            col('swapped_out', 'Swapped out'), countBar('fights_slotted', 'Fights slotted'),
            col('siphons_per_fight', 'Siphons per fight', 'dec'), col('upgrades', 'Upgrades'),
            col('runs_ending_slotted', 'Runs ending slotted'), col('avg_end_level', 'Avg end level', 'dec'),
            pctBar('win_pct_ending_slotted', 'Win % ending slotted'),
          ],
        }),
        table({
          title: 'Cooldown changes by relic',
          rows: (data.sections.mechanics ?? []).filter(byPrefix('cooldown_relic')),
          sort: ['total', -1],
          columns: [
            textCol('relic', 'Relic', { value: (r) => splitChange(r.item)[1] }),
            textCol('change', 'Change', { value: (r) => splitChange(r.item)[0] }),
            col('runs', 'Runs'), countBar('total', 'Times'), col('per_run', 'Per run', 'dec'),
          ],
        }),
      );
    },
  },
  {
    id: 'mechanics',
    title: 'Mechanics',
    render: (el) => {
      el.append(
        table({
          title: 'Per fight, by act',
          intro: 'Averages over every fight in Standard and Daily runs, including fights where none of these happened.',
          rows: data.sections.per_fight,
          columns: [
            col('act', 'Act'), col('fights', 'Fights'), col('avg_siphons', 'Siphons', 'dec'), col('max_siphons', 'Most Siphons'),
            col('avg_rerolls', 'Rerolls', 'dec'), col('max_rerolls', 'Most Rerolls'), col('avg_transfers', 'Transfers', 'dec'),
            col('avg_transferred', 'Amount transferred', 'dec'), col('avg_cooldown_cuts', 'Cooldown cuts', 'dec'),
            col('avg_mod_card_plays', 'Mod card plays', 'dec'), col('avg_card_plays', 'All card plays', 'dec'),
          ],
        }),
        table({
          title: 'Siphons in one fight',
          rows: distribution('siphon_fight'),
          columns: [col('count', 'Siphons'), col('fights', 'Fights'), col('share', 'Share of fights', 'pct', { bar: 'max' })],
        }),
        table({
          title: 'Rerolls in one fight',
          rows: distribution('reroll_fight'),
          columns: [col('count', 'Rerolls'), col('fights', 'Fights'), col('share', 'Share of fights', 'pct', { bar: 'max' })],
        }),
        table({
          title: 'Totals',
          rows: (data.sections.mechanics ?? []).filter(byPrefix('reroll', 'transfer', 'transfer_amt', 'cooldown', 'cooldown_amt')),
          columns: [
            textCol('what', 'Mechanic', { value: mechanicLabel }), col('runs', 'Runs'), col('total', 'Total'),
            col('per_run', 'Per run', 'dec'),
          ],
        }),
        table({
          title: 'Where Siphons and cooldown cuts come from',
          rows: (data.sections.mechanics ?? []).filter(byPrefix('siphon_src', 'cooldown_src')),
          sort: ['total', -1],
          columns: [
            textCol('kind', 'Mechanic', { value: (r) => (r.prefix === 'siphon_src' ? 'Siphon' : `Cooldown: ${splitChange(r.item)[0]}`) }),
            textCol('source', 'Source', { value: (r) => (r.prefix === 'siphon_src' ? name(r.item) : splitChange(r.item)[1]) }),
            col('runs', 'Runs'), countBar('total', 'Times'), col('per_run', 'Per run', 'dec'),
          ],
        }),
        table({
          title: 'Slot Relic screens',
          rows: (data.sections.mechanics ?? []).filter(byPrefix('slot_screen', 'slot_outcome', 'slot_empty')),
          columns: [
            textCol('what', 'What', {
              value: (r) => ({ slot_screen: 'Opened from', slot_outcome: 'Outcome', slot_empty: 'Empty slots' })[r.prefix] ?? tidy(r.prefix),
            }),
            textCol('item', 'Which', { value: (r) => (r.prefix === 'slot_screen' ? name(r.item) : tidy(r.item)) }),
            col('runs', 'Runs'), countBar('total', 'Times'), col('per_run', 'Per run', 'dec'),
          ],
        }),
        table({
          title: 'Rerolled into',
          intro: 'What Rerolls turned cards and potions into.',
          rows: (data.sections.mechanics ?? []).filter(byPrefix('reroll_into', 'potion_reroll_into')),
          sort: ['total', -1],
          columns: [
            textCol('kind', 'Kind', { value: (r) => (r.prefix === 'reroll_into' ? 'Card' : 'Potion') }),
            nameCol('item', 'Into'), col('runs', 'Runs'), countBar('total', 'Times'),
          ],
        }),
      );
    },
  },
  {
    id: 'events',
    title: 'Events',
    render: (el) => {
      el.append(
        table({
          title: 'Event options',
          intro: 'How often each option is picked, and how runs that picked it went.',
          rows: data.sections.events,
          columns: [
            nameCol('event', 'Event'), textCol('option', 'Option', { value: (r) => optionName(r.event, r.option) }),
            countBar('picks', 'Picks'), col('runs', 'Runs'), pctBar('win_pct', 'Win %'), col('avg_act', 'Avg act', 'dec'),
          ],
        }),
        table({
          title: 'What event options led to',
          intro: 'Which relic, card or result a Discombobulator event option ended in.',
          rows: data.sections.event_picks,
          columns: [
            textCol('event', 'Event', { value: (r) => name(String(r.pick).split(':')[0]) }),
            textCol('choice', 'Choice', { value: (r) => tidy(String(r.pick).split(':')[1]) }),
            textCol('detail', 'Result', { value: (r) => name(String(r.pick).split(':').slice(2).join(':')) }),
            countBar('times', 'Times'), col('runs', 'Runs'), pctBar('win_pct', 'Win %'),
          ],
        }),
      );
    },
  },
  {
    id: 'fights',
    title: 'Fights',
    render: (el) => {
      el.append(
        table({
          title: 'Encounters',
          rows: data.sections.encounters,
          columns: [
            col('act', 'Act'), nameCol('encounter', 'Encounter'), textCol('room_type', 'Type'), col('fights', 'Fights'),
            countBar('avg_dmg', 'Avg damage taken', { type: 'dec' }), col('avg_turns', 'Avg turns', 'dec'),
          ],
        }),
        table({
          title: 'Deaths',
          intro: 'What ended runs that were lost, by game mode and act. Abandoned runs are not counted here.',
          rows: data.sections.deaths,
          sort: ['deaths', -1],
          columns: [
            textCol('game_mode', 'Mode'), col('act', 'Act'), nameCol('killed_by', 'Killed by'), countBar('deaths', 'Deaths'),
            pctBar('pct_of_mode_deaths', '% of deaths in the mode'),
          ],
        }),
        table({
          title: 'Abandoned runs',
          rows: data.sections.abandons,
          sort: ['abandons', -1],
          columns: [
            textCol('game_mode', 'Mode'), col('ascension', 'Ascension'), col('act', 'Act'), col('floor', 'Floor'),
            nameCol('last_room', 'Last room'), textCol('last_type', 'Room type'), countBar('abandons', 'Abandons'),
          ],
        }),
      );
    },
  },
  {
    id: 'items',
    title: 'Potions & shop',
    render: (el) => {
      el.append(
        table({
          title: 'Potions',
          rows: data.sections.potions,
          sort: ['used', -1],
          columns: [
            nameCol('potion', 'Potion'), col('offered', 'Offered'), col('picked', 'Picked'), pctBar('pick_pct', 'Pick %'),
            countBar('used', 'Used'), col('discarded', 'Discarded'), col('bought', 'Bought'), col('rerolled_into', 'Rerolled into'),
          ],
        }),
        table({
          title: 'Merchant services',
          rows: data.sections.merchant,
          columns: [
            textCol('service', 'Service', { value: (r) => tidy(r.service) }), col('bought', 'Bought'),
            pctBar('pct_of_shop_visits', '% of shop visits'), col('avg_gold', 'Avg gold'),
          ],
        }),
      );
    },
  },
];

// ---------- building blocks ----------

const h = (tag, attrs = {}, ...children) => {
  const el = document.createElement(tag);
  for (const [k, v] of Object.entries(attrs)) {
    if (v === undefined || v === null || v === false) continue;
    if (k === 'class') el.className = v;
    else el.setAttribute(k, v === true ? '' : v);
  }
  for (const child of children.flat()) if (child !== null && child !== undefined) el.append(child);
  return el;
};

/** Headline figures: one card each, in a grid that wraps on narrow screens */
function tiles(items) {
  return h('div', { class: 'wa-grid wa-gap-m', style: '--min-column-size: 14ch' }, items.map(([label, value, note]) =>
    h('wa-card', { class: 'figure' },
      h('div', { class: 'wa-stack wa-gap-3xs' },
        h('span', { class: 'wa-caption-m wa-color-text-quiet' }, label),
        h('span', { class: 'value' }, value),
        h('span', { class: 'wa-caption-s wa-color-text-quiet' }, note)))));
}

const valueOf = (c, r) => (c.value ? c.value(r) : r[c.key]);
let nextId = 0;

/** A sortable table. toggle: a switch that shows the rows toggle.keep leaves out. */
function table({ title, intro, rows = [], columns, sort, toggle }) {
  columns = columns.filter(Boolean);
  const wrap = h('section', { class: 'block wa-stack wa-gap-s' });
  let sortKey = sort?.[0];
  let sortDir = sort?.[1] ?? -1;
  let showAll = false;

  const draw = () => {
    wrap.replaceChildren();
    const toggleSwitch = toggle ? h('wa-switch', { size: 's', checked: showAll }, toggle.label) : null;
    toggleSwitch?.addEventListener('change', (e) => { showAll = e.target.checked; draw(); });
    wrap.append(h('div', { class: 'wa-split wa-gap-m wa-align-items-baseline' }, h('h2', {}, title), toggleSwitch));
    if (intro) wrap.append(h('p', { class: 'wa-body-s wa-color-text-quiet' }, intro));

    let shown = rows.filter((r) => showAll || !toggle || toggle.keep(r));
    if (sortKey) {
      const c = columns.find((x) => x.key === sortKey);
      shown = [...shown].sort((a, b) => {
        const va = valueOf(c, a), vb = valueOf(c, b);
        if (va === null || va === undefined) return 1;
        if (vb === null || vb === undefined) return -1;
        return (c.type === 'text' ? String(va).localeCompare(String(vb)) : Number(va) - Number(vb)) * sortDir;
      });
    }

    if (!shown.length) {
      wrap.append(h('wa-callout', { variant: 'neutral', size: 's' }, 'No runs with this yet.'));
      return;
    }

    // Bars scale to the largest value in the table
    const max = {};
    for (const c of columns) if (c.bar === 'max') max[c.key] = Math.max(0, ...shown.map((r) => Number(valueOf(c, r)) || 0));
    for (const c of columns) if (c.bar === 'delta') max[c.key] = Math.max(1, ...shown.map((r) => Math.abs(Number(valueOf(c, r)) || 0)));

    const tips = [];
    const head = h('tr', {}, columns.map((c) => {
      const id = `sort-${++nextId}`;
      const button = h('button', { type: 'button', class: 'sort', id }, c.label);
      button.addEventListener('click', () => {
        if (sortKey === c.key) sortDir = -sortDir;
        else { sortKey = c.key; sortDir = c.type === 'text' ? 1 : -1; }
        draw();
      });
      if (c.title) tips.push(h('wa-tooltip', { for: id }, c.title));
      return h('th', {
        class: c.type === 'text' ? 'text' : null,
        scope: 'col',
        'aria-sort': c.key === sortKey ? (sortDir > 0 ? 'ascending' : 'descending') : null,
      }, button);
    }));

    const body = shown.map((r) => h('tr', {}, columns.map((c) => cell(c, r, max))));
    wrap.append(
      h('wa-scroller', { class: 'table-frame' },
        h('table', { class: 'data wa-hover-rows' }, h('thead', {}, head), h('tbody', {}, body))),
      ...tips,
    );
  };
  draw();
  return wrap;
}

function cell(c, r, max) {
  const v = valueOf(c, r);
  const text = (fmt[c.type] ?? fmt.text)(v);
  const attrs = { 'data-l': c.label };
  if (c.type === 'text') return h('td', { ...attrs, class: 'text' }, text);
  const n = Number(v);
  if (c.bar && v !== null && v !== undefined && !Number.isNaN(n)) {
    if (c.bar === 'delta') {
      const half = (Math.min(Math.abs(n), max[c.key]) / max[c.key]) * 50;
      const fill = h('span', { class: `fill ${n >= 0 ? 'up' : 'down'}` });
      fill.style.setProperty('--from', n >= 0 ? '50%' : `${50 - half}%`);
      fill.style.setProperty('--size', `${half}%`);
      return h('td', { ...attrs, class: 'delta' }, h('span', { class: 'num' }, text), h('span', { class: 'track' }, fill));
    }
    const share = c.bar === 'pct' ? Math.max(0, Math.min(100, n)) : max[c.key] ? (100 * n) / max[c.key] : 0;
    const fill = h('span', { class: 'fill' });
    fill.style.setProperty('--size', `${share}%`);
    return h('td', { ...attrs, class: 'bar' }, h('span', { class: 'num' }, text), h('span', { class: 'track' }, fill));
  }
  return h('td', attrs, text);
}

// ---------- page ----------

const sectionFromHash = () => SECTIONS.find((x) => x.id === location.hash.slice(1)) ?? SECTIONS[0];

/** Draws one section into its tab panel; the other panels are emptied, since only one shows at a time */
function show(section = sectionFromHash()) {
  for (const panel of document.querySelectorAll('#tabs wa-tab-panel')) {
    panel.replaceChildren();
    if (panel.getAttribute('name') !== section.id) continue;
    const content = h('div', { class: 'wa-stack wa-gap-xl' });
    if (section.intro) content.append(h('p', { class: 'wa-body-m wa-color-text-quiet' }, section.intro));
    section.render(content);
    panel.append(content);
  }
  const tabs = document.getElementById('tabs');
  if (tabs.active !== section.id) tabs.active = section.id;
  document.title = `${section.title} · Discombobulator run stats`;
}

const getJson = async (url) => {
  const response = await fetch(url);
  if (!response.ok) throw new Error(`${url}: ${response.status}`);
  return response.json();
};

async function selectVersion(key) {
  const status = document.getElementById('subtitle');
  if (!loaded.has(key)) {
    status.textContent = 'Loading…';
    loaded.set(key, await getJson(`/data/stats/${encodeURIComponent(key)}.json`));
  }
  version = key;
  data = loaded.get(key);
  const url = new URL(location.href);
  url.searchParams.set('v', key);
  history.replaceState(null, '', url);

  const s = data.sections.summary?.[0] ?? {};
  const updated = new Date(data.generated_at).toLocaleString('en', { dateStyle: 'medium', timeStyle: 'short' });
  status.textContent = `${key === ALL ? 'All versions' : key}: ${fmt.int(s.runs)} runs by ${fmt.int(s.players)} ${s.players === 1 ? 'player' : 'players'}. Updated ${updated}.`;
  show();
}

async function start() {
  const tabs = document.getElementById('tabs');
  tabs.append(
    ...SECTIONS.map((x) => h('wa-tab', { panel: x.id }, x.title)),
    ...SECTIONS.map((x) => h('wa-tab-panel', { name: x.id })),
  );
  tabs.setAttribute('active', sectionFromHash().id);
  const picker = document.getElementById('version');
  try {
    const [list, loadedNames] = await Promise.all([
      getJson('/data/versions.json'),
      getJson('/names.json').catch(() => ({})),
      customElements.whenDefined('wa-select'),
      customElements.whenDefined('wa-tab-group'),
    ]);
    names = loadedNames;
    const versions = list.versions;
    picker.append(
      ...versions.map((v) => h('wa-option', { value: v.version }, `${v.version} (${fmt.int(v.runs)} ${v.runs === 1 ? 'run' : 'runs'})`)),
      h('wa-option', { value: ALL }, 'All versions'),
    );
    const asked = new URL(location.href).searchParams.get('v');
    const first = asked === ALL || versions.some((v) => v.version === asked) ? asked : (versions[0]?.version ?? ALL);
    picker.value = first;
    picker.addEventListener('change', () => selectVersion(picker.value).catch(fail));

    // A tab click updates the address, so a section can be linked to; the back button follows it
    tabs.addEventListener('wa-tab-show', (e) => {
      const id = e.detail.name;
      if (location.hash.slice(1) !== id) history.pushState(null, '', `${location.search}#${id}`);
      show(SECTIONS.find((x) => x.id === id));
    });
    window.addEventListener('popstate', () => show());
    await selectVersion(first);
  } catch (error) {
    fail(error);
  }
}

function fail(error) {
  document.getElementById('subtitle').textContent = `Couldn't load the stats (${error.message}).`;
}

start();
