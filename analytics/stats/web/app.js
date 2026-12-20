// The stats page: one filter bar (versions, topic, view, the view's second select, attribute filters, minimum n)
// decides what the chart, its callouts and the table below show, plus a search (which labels the chart's matching dots
// and narrows the table) and a switch that compares the chosen versions in the table. Everything chosen lives in the address, so a view can be linked to.
// Built into ../public/build/app.js by `npm run stats:build`.

import { loadCatalog } from './catalog.js';
import { bars, dumbbell, groupedBars, lines, quadScatter } from './charts.js';
import { generatedAt, loadSnapshot, loadVersions, merge } from './data.js';
import { ATTRS, INSIGHTS, scatterCallouts } from './insights.js';
import { table } from './table.js';
import { fmt, h, newestFirst, shrunk, sum } from './util.js';

const MIN_N = [1, 3, 5, 10, 20, 50];

let versionList = { versions: [], players: 0 };
const state = {
  versions: [], insight: INSIGHTS[0].id, kind: null, option: null, attrs: {}, minN: 5, q: '', compare: false, sort: null,
};

const $ = (id) => document.getElementById(id);

// ---------- address ----------

function readUrl() {
  const p = new URL(location.href).searchParams;
  const known = versionList.versions.map((v) => v.version);
  const asked = (p.get('v') ?? '').split(',').filter((v) => known.includes(v));
  state.versions = asked.length ? asked : known.slice(0, 1);
  state.insight = INSIGHTS.some((i) => i.id === p.get('i')) ? p.get('i') : INSIGHTS[0].id;
  state.kind = p.get('k');
  state.option = p.get('o');
  state.minN = MIN_N.includes(Number(p.get('n'))) ? Number(p.get('n')) : 5;
  state.q = p.get('q') ?? '';
  state.compare = p.get('cmp') === '1';
  state.attrs = {};
  // Attribute filters hold a list of values; none chosen means any. A filter left out of the address takes its
  // default (defaultAttrs); one given empty ("f.screen=") was cleared on purpose
  for (const [k, v] of p) if (k.startsWith('f.')) state.attrs[k.slice(2)] = v.split(',').filter(Boolean);
  fixChoices();
}

function writeUrl() {
  const p = new URLSearchParams();
  p.set('v', state.versions.join(','));
  p.set('i', state.insight);
  p.set('k', state.kind);
  if (state.option) p.set('o', state.option);
  for (const [k, v] of Object.entries(state.attrs)) if (!sameValues(v, defaults()[k])) p.set(`f.${k}`, (v ?? []).join(','));
  if (state.minN !== 5) p.set('n', state.minN);
  if (state.q) p.set('q', state.q);
  if (state.compare) p.set('cmp', '1');
  history.replaceState(null, '', `${location.pathname}?${p}`);
}

// ---------- what is chosen ----------

// An insight is a topic (Cards, Relics, Mechanics…); its kinds are the topic's views (Pick rate, Usage, Siphons…)
const insight = () => INSIGHTS.find((i) => i.id === state.insight);
const kind = () => insight().kinds.find((k) => k.id === state.kind);
/** The attribute filters of the chosen kind, or of its chosen option when they differ by option (attrsFor) */
const kindAttrs = () => kind().attrsFor?.[state.option] ?? kind().attrs;
/** The kind's second select (Against or By), if it has one */
const second = () => kind().second ?? insight().second ?? null;
/** The second select's options this kind supports */
const options = () => (second()?.options ?? []).filter((o) => !kind().options || kind().options.includes(o.id));
/** The attribute filters' starting values for this kind (a Screen filter starts on Reward) */
const defaults = () => kind().defaultAttrs ?? {};
/** Whether two filter value lists hold the same values (missing is empty) */
const sameValues = (a = [], b = []) => a.length === b.length && a.every((x) => b.includes(x));
/** What the rows are called in the table title and the callouts' counts */
const rowsLabel = () => {
  const label = kind().rowsLabel ?? insight().rowsLabel ?? kind().label;
  return typeof label === 'function' ? label(state.option) : label;
};

/** Keep kind and option valid for the insight, falling back to the defaults */
function fixChoices() {
  const ins = insight();
  if (!ins.kinds.some((k) => k.id === state.kind)) state.kind = ins.kinds[0].id;
  const opts = options();
  if (!opts.some((o) => o.id === state.option)) state.option = opts[0]?.id ?? null;
  for (const k of Object.keys(state.attrs)) if (!kindAttrs().includes(k)) delete state.attrs[k];
  for (const [k, v] of Object.entries(defaults())) if (!(k in state.attrs) && kindAttrs().includes(k)) state.attrs[k] = [...v];
}

/** Oldest first, for compare columns */
const chosenOldestFirst = () => [...state.versions].sort((a, b) => newestFirst(b, a));

// ---------- filter bar ----------

const field = (control) => h('div', { class: 'field' }, control);

/** A multi-select's choices as one line of text ("Uncommon, Rare"), cut with an ellipsis when it runs long, in place
 *  of Web Awesome's tags: tags squeeze each other and push the chevron out of a narrow box */
function summaryTags(el) {
  el.maxOptionsVisible = 0;
  el.getTag = (option, index) => {
    if (index > 0) return '';
    // In the list's order, not the order they were clicked
    const text = [...el.querySelectorAll('wa-option')].filter((o) => o.selected).map((o) => o.label).join(', ');
    const span = document.createElement('span');
    span.textContent = text;
    span.title = text;
    span.style.cssText = 'display:block; min-width:0; overflow:hidden; text-overflow:ellipsis; white-space:nowrap;';
    return span;
  };
}

/** When every version is chosen, the Versions select says "All versions" in place of a tag per version */
function allVersionsTag(el, all) {
  if (!all) return;
  el.maxOptionsVisible = 0;
  el.getTag = (option, index) => (index === 0 ? Object.assign(document.createElement('span'), { textContent: 'All versions' }) : '');
}

function select({ label, value, items, multiple, summary, onChange, hint, placeholder, allChosen }) {
  const el = h('wa-select', { label, size: 's', multiple: multiple || null, 'max-options-visible': multiple ? 1 : null, hint: hint ?? null, placeholder: placeholder ?? null },
    items.map(([v, text]) => h('wa-option', { value: encodeURIComponent(v) }, text)));
  if (summary) summaryTags(el);
  allVersionsTag(el, allChosen);
  customElements.whenDefined('wa-select').then(() => {
    el.value = multiple ? value.map(encodeURIComponent) : encodeURIComponent(value);
  });
  el.addEventListener('change', () => {
    const v = el.value;
    onChange(multiple ? (v ?? []).map(decodeURIComponent) : decodeURIComponent(v ?? ''));
  });
  return field(el);
}

/** "v0.3" for one minor version; the minor versions chosen otherwise */
const versionsLabel = () => (state.versions.length === versionList.versions.length && state.versions.length > 1
  ? 'All versions'
  : chosenOldestFirst().reverse().join(', '));

/** Attribute values present in the kind's rows, in the filter's own order */
function attrValues(rows, attr) {
  const order = ATTRS[attr].order;
  const values = [...new Set(rows.map((r) => r[attr]).filter((v) => v !== null && v !== undefined && v !== ''))].map(String);
  return values.sort((a, b) => {
    const ia = order.indexOf(a), ib = order.indexOf(b);
    if (ia >= 0 || ib >= 0) return (ia < 0 ? 999 : ia) - (ib < 0 ? 999 : ib);
    return a.localeCompare(b, 'en', { numeric: true });
  });
}

function drawFilters(rows) {
  const ins = insight();
  const opts = options();
  const main = [
    select({
      label: 'Versions', value: state.versions, multiple: true,
      allChosen: versionList.versions.length > 1 && state.versions.length === versionList.versions.length,
      items: [...versionList.versions.map((v) => [v.version, v.version]), ['*', 'All versions']],
      onChange: (v) => {
        const known = versionList.versions.map((x) => x.version);
        state.versions = v.includes('*') ? known : v.filter((x) => known.includes(x));
        if (!state.versions.length) state.versions = known.slice(0, 1);
        update(true);
      },
    }),
    // Switching topic keeps the view (and its second select) when the new topic has it: Cards' Pick rate to Relics'
    select({
      label: 'Topic', value: state.insight, items: INSIGHTS.map((i) => [i.id, i.label]),
      onChange: (v) => { state.insight = v; state.sort = null; fixChoices(); update(true); },
    }),
    select({
      label: 'View', value: state.kind, items: ins.kinds.map((k) => [k.id, k.label]),
      onChange: (v) => { state.kind = v; state.sort = null; fixChoices(); update(true); },
    }),
    opts.length > 1
      ? select({
          label: second().label, value: state.option, items: opts.map((o) => [o.id, o.label]),
          onChange: (v) => { state.option = v; state.sort = null; fixChoices(); update(true); },
        })
      : null,
  ];
  const attrs = [
    ...kindAttrs().map((a) => select({
      label: ATTRS[a].label, value: state.attrs[a] ?? [], multiple: true, summary: true, placeholder: 'Any',
      items: attrValues(rows, a).map((v) => [v, v]),
      onChange: (v) => { state.attrs[a] = v; update(); syncClear(); },
    })),
    Object.assign(select({
      label: 'Min n', value: String(state.minN), items: MIN_N.map((n) => [String(n), String(n)]),
      onChange: (v) => { state.minN = Number(v); update(); syncClear(); },
      hint: null,
    }), { className: 'field min-n' }),
  ];
  // Search ends the second row: it narrows the table and labels the chart's matching dots. Clear filters puts this
  // row back to its defaults
  const clear = h('wa-button', { appearance: 'plain', size: 's', class: 'clear-filters' }, 'Clear filters');
  clear.disabled = !rowIsSet();
  clear.addEventListener('click', () => {
    state.attrs = {};
    fixChoices();
    state.minN = 5;
    state.q = '';
    $('search').value = '';
    update(true);
  });
  $('filters').replaceChildren(
    h('div', { class: 'filter-row' }, main),
    h('div', { class: 'filter-row secondary' }, attrs, $('search-field'), clear),
  );
}

/** Turn Clear filters on or off without redrawing the filter bar */
const syncClear = () => { const b = document.querySelector('.clear-filters'); if (b) b.disabled = !rowIsSet(); };

/** Whether anything in the second row differs from its default */
const rowIsSet = () => Object.entries(state.attrs).some(([k, v]) => !sameValues(v, defaults()[k])) || state.minN !== 5 || !!state.q;

// ---------- drawing ----------

const keep = (r) => Object.entries(state.attrs).every(([a, v]) => !v?.length || v.includes(String(r[a])));
const matches = (r) => !state.q || String(r.name).toLowerCase().includes(state.q.toLowerCase());

/** The rows a chart draws: enough data, and the fields its form needs */
function chartRows(spec, rows) {
  const enough = rows.filter((r) => r.n >= state.minN);
  if (spec.type === 'quad') return enough.filter((r) => r.x != null && r.y != null);
  // Upgrades: the 20 largest gaps either way, ordered from upgraded doing best to upgraded doing worst
  if (spec.type === 'dumbbell') {
    return enough.filter((r) => r.na > 0 && r.nb > 0 && r.diff != null)
      .sort((a, b) => Math.abs(b.diff) - Math.abs(a.diff)).slice(0, 20)
      .sort((a, b) => b.diff - a.diff);
  }
  if (spec.type === 'lines') return enough;
  // Grouped bars: one bar per series in each group. Rows with the same name (one per mode, or one per series) add up
  if (spec.type === 'grouped') {
    const byName = new Map();
    for (const r of enough) {
      for (const s of spec.series) {
        if (r[s.id] == null) continue;
        const key = `${r.name}|${s.id}`;
        const p = byName.get(key) ?? { name: r.name, series: s.label, value: 0, n: 0, order: r.order ?? 0 };
        p.value += r[s.id];
        p.n += r[`${s.id}_n`] ?? r.n;
        byName.set(key, p);
      }
    }
    const points = [...byName.values()];
    if (!spec.horizontal) return points;
    const totals = new Map();
    for (const p of points) totals.set(p.name, (totals.get(p.name) ?? 0) + p.value);
    const top = new Set([...totals].sort((a, b) => b[1] - a[1]).slice(0, 25).map(([n]) => n));
    return points.filter((p) => top.has(p.name)).sort((a, b) => totals.get(b.name) - totals.get(a.name));
  }
  const valued = enough.filter((r) => r.value != null);
  return spec.horizontal ? [...valued].sort((a, b) => b.value - a.value).slice(0, 25) : valued;
}

function callouts(spec, rows, ds) {
  const k = kind();
  const say = (r) => k.callout(r, ds, state.option);
  if (!rows.length) return [];
  if (spec.type === 'quad') return scatterCallouts(rows, spec, say);
  // Ranked by a shrunk gap (util.js shrunk), so the extremes named are the ones the data backs, not the smallest samples
  if (spec.type === 'dumbbell') {
    const score = (r) => shrunk(r.diff, Math.min(r.na, r.nb)) ?? 0;
    const sorted = [...rows].filter((r) => r.diff != null).sort((a, b) => score(b) - score(a));
    const top = sorted[0]?.diff > 0 ? sorted[0] : null, bottom = sorted.at(-1)?.diff < 0 ? sorted.at(-1) : null;
    return [top, bottom].filter(Boolean).map(say);
  }
  if (spec.type === 'lines') return rows.slice(0, 3).map(say);
  // Bars with a baseline (win rate by Ascension, encounters against the average fight) rank by the shrunk gap to it
  const score = (r) => (spec.base == null ? r.value : spec.base + (shrunk(r.value - spec.base, r.n) ?? 0));
  const sorted = [...rows].sort((a, b) => score(b) - score(a));
  return [...new Set([sorted[0], sorted[1], sorted.at(-1)].filter(Boolean))].slice(0, 3).map(say);
}

const plain = (label) => String(label ?? '').replace(/[→↑]/g, '').trim().replace(/^(less|more|fewer) /i, '');

/** The numbers the callouts are measured against: the chosen versions' runs and win rate, how many rows have enough
 *  data to be drawn, and the chart's own baselines (its dashed lines) */
function baseline(spec, rows, drawn, ds) {
  const k = kind(), sm = ds.summary;
  const items = [
    ['Runs', fmt.int(sm.runs)],
    ['Win rate', sm.standard_runs ? fmt.pct(sm.standard_wins / sm.standard_runs) : '–'],
    // A grouped chart draws one bar per series, so count its rows rather than its bars
    [`${rowsLabel()} with n ≥ ${state.minN}`, `${fmt.int(spec.type === 'grouped' ? rows.filter((r) => r.n >= state.minN).length : drawn.length)} of ${fmt.int(rows.length)}`],
  ];
  const add = (axis, value) => {
    if (value == null || !axis || /win rate/i.test(axis.label)) return;
    items.push([`Avg ${plain(axis.label).toLowerCase()}`, axis.format(value)]);
  };
  if (spec.type === 'quad') { add(spec.x, spec.x.base); add(spec.y, spec.y.base); }
  if (spec.type === 'bars') add(spec.value, spec.base);
  return h('dl', { class: 'baseline' }, items.flatMap(([t, d]) => [h('dt', {}, t), h('dd', {}, d)]));
}

function drawChart(spec, rows, highlight) {
  const width = Math.max(320, $('chart').clientWidth || 640);
  if (!rows.length) {
    return h('wa-callout', { variant: 'neutral' },
      `Not enough runs for this view yet. Lower Min n (now ${state.minN}) or choose more versions.`);
  }
  const withHighlight = { ...spec, highlight };
  if (spec.type === 'quad') return quadScatter(rows, withHighlight, width);
  if (spec.type === 'dumbbell') return dumbbell(rows, withHighlight, width);
  if (spec.type === 'grouped') return groupedBars(rows, spec, width);
  if (spec.type === 'lines') return lines(rows.flatMap((r) => r.curve.map((p) => ({ ...p, group: r.name }))), spec, width);
  return bars(rows, withHighlight, width);
}

/** "Cards · Pick rate · Picked vs skipped", unless the kind words its own (title(option)) */
const title = () => {
  const ins = insight(), k = kind(), opt = options().find((o) => o.id === state.option);
  if (k.title && opt) return k.title(opt);
  return [ins.label, k.label, opt && options().length > 1 ? opt.label : null].filter(Boolean).join(' · ');
};

let drawing = 0;
/** Redraw everything from state. filtersToo: the filter bar's choices changed shape (insight, kind, versions). */
async function update(filtersToo = false) {
  const ticket = ++drawing;
  writeUrl();
  const snaps = await Promise.all(state.versions.map((v) => loadSnapshot(v)));
  if (ticket !== drawing) return;
  const merged = merge(snaps);
  const ds = { s: merged, summary: merged.summary?.[0] ?? {} };
  const k = kind();

  const all = k.rows(ds, state.option);
  if (filtersToo || !$('filters').childElementCount) drawFilters(all);
  const rows = all.filter(keep);
  const spec = k.chart(rows.filter((r) => r.n >= state.minN), ds, state.option);
  const drawn = chartRows(spec, rows);
  const highlight = new Set(state.q ? drawn.filter(matches).map((r) => r.key) : []);

  // Header: every version's totals, whatever is chosen
  const allRuns = sum(versionList.versions, 'runs');
  const updated = new Date(generatedAt(snaps)).toLocaleString('en', { dateStyle: 'medium', timeStyle: 'short' });
  $('subtitle').textContent = `${fmt.int(allRuns)} ${allRuns === 1 ? 'run' : 'runs'} by ${fmt.int(versionList.players)} ${versionList.players === 1 ? 'player' : 'players'} across ${versionList.versions.length === 1 ? versionList.versions[0].version : `${versionList.versions.at(-1).version}–${versionList.versions[0].version}`}. Updated ${updated}.`;

  // Chart and callouts
  $('chart-title').textContent = title();
  $('chart').replaceChildren(drawChart(spec, drawn, highlight));
  // Grouped bars draw one bar per series; their callouts read the table's rows, which carry every series and field
  const notes = callouts(spec, spec.type === 'grouped' ? rows.filter((r) => r.n >= state.minN) : drawn, ds);
  const note = k.note?.(state.option);
  $('callouts').replaceChildren(...[
    baseline(spec, rows, drawn, ds),
    notes.length ? h('ul', { class: 'callout-list' }, notes.map((t) => h('li', {}, t))) : h('p', { class: 'quiet' }, 'Nothing stands out with this much data yet.'),
    note ? h('p', { class: 'quiet note' }, note) : null,
  ].filter(Boolean));

  // Table
  const versions = chosenOldestFirst();
  const comparing = state.compare && versions.length > 1;
  $('compare').hidden = versions.length < 2;
  $('compare').checked = comparing;
  let compare = null;
  if (comparing) {
    const byVersion = new Map();
    versions.forEach((v) => {
      const snap = snaps[state.versions.indexOf(v)];
      const one = { s: snap.sections, summary: snap.sections.summary?.[0] ?? {} };
      byVersion.set(v, new Map(k.rows(one, state.option).map((r) => [r.key, r])));
    });
    compare = { versions, byVersion };
  }
  // Drop a sort on a version or Δ column that compare mode no longer shows
  const sortWhich = state.sort?.key.split('@')[1];
  if (sortWhich && !(comparing && [...versions, 'delta'].includes(sortWhich))) state.sort = null;
  $('reset-sort').hidden = !state.sort;
  $('table-title').textContent = rowsLabel();
  const tableRows = rows.filter(matches);
  const sorted = state.sort ? tableRows : tableRows.some((r) => r.order !== undefined) ? tableRows : [...tableRows].sort((a, b) => b.n - a.n);
  $('table').replaceChildren(table({
    rows: sorted, columns: k.columns(state.option), minN: state.minN, compare, sort: state.sort,
    onSort: (sort) => { state.sort = sort; update(); },
  }));
}

// ---------- start ----------

async function start() {
  try {
    // Web Awesome defines a component the first time one is in the page, so the selects are built before waiting on it
    const [list] = await Promise.all([loadVersions(), loadCatalog()]);
    versionList = list;
    if (!list.versions.length) { $('subtitle').textContent = 'No runs yet.'; return; }
    readUrl();

    const search = $('search');
    search.value = state.q;
    search.addEventListener('input', () => { state.q = search.value.trim(); update(); syncClear(); });
    $('reset-sort').addEventListener('click', () => { state.sort = null; update(); });
    $('compare').addEventListener('change', (e) => { state.compare = e.target.checked; update(); });
    let resize;
    window.addEventListener('resize', () => { clearTimeout(resize); resize = setTimeout(() => update(), 200); });
    // Charts read their colours when drawn, so redraw when the theme changes
    matchMedia('(prefers-color-scheme: dark)').addEventListener('change', () => setTimeout(() => update(), 0));
    document.addEventListener('themechange', () => update());

    await update(true);
  } catch (error) {
    $('subtitle').textContent = `Couldn't load the stats (${error.message}).`;
    console.error(error);
  }
}

start();
