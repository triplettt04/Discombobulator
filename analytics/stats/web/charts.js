// Charts for the stats page, drawn with Observable Plot. Colours come from the --viz-* tokens in theme.css, read when a
// chart is drawn, so light and dark mode each use their own validated steps. Each chart returns an element.
//
// Rarity colour: seven --rarity-* hues (theme.css) chosen so every pair stays apart on a scatter, for normal vision and
// each kind of colour blindness, in both modes, with each rarity keeping its hue family across modes. Every dot is the
// same size circle; the tooltip and table give its n. Lines and bars that name several groups use
// the --viz-* categorical slots in a fixed order.

import * as Plot from '@observablehq/plot';
import { h } from './util.js';

const css = (name) => getComputedStyle(document.documentElement).getPropertyValue(name).trim();

const theme = () => ({
  slots: [1, 2, 3, 4, 5, 6, 7, 8].map((i) => css(`--viz-${i}`)),
  other: css('--viz-other'),
  bar: css('--app-bar'),
  ink: css('--wa-color-text-normal'),
  quiet: css('--wa-color-text-quiet'),
  grid: css('--viz-grid'),
  axis: css('--viz-axis'),
  surface: css('--wa-color-surface-raised'),
  font: css('--wa-font-family-body'),
});

/** Each rarity's --rarity-* colour, in legend order. Pairs that never meet in one kind share a colour: Basic (cards)
 *  and Starter (relics), Token (cards, potions) and Shop (relics). Rarities that are rarely offered (Status, Curse,
 *  Quest, None, unknown) fold into Other, a neutral. */
export const RARITIES = [
  { name: 'Common', color: 'common' },
  { name: 'Uncommon', color: 'uncommon' },
  { name: 'Rare', color: 'rare' },
  { name: 'Basic', color: 'basic' },
  { name: 'Starter', color: 'basic' },
  { name: 'Ancient', color: 'ancient' },
  { name: 'Token', color: 'token' },
  { name: 'Shop', color: 'token' },
  { name: 'Event', color: 'event' },
  { name: 'Other' },
];
const RARITY = new Map(RARITIES.map((r) => [r.name, r]));
export const rarityGroup = (rarity) => (RARITY.has(rarity) ? rarity : 'Other');
const rarityVar = (group) => { const c = RARITY.get(group)?.color; return c ? `--rarity-${c}` : '--viz-other'; };
/** A rarity's colour as a CSS value */
export const rarityColor = (group) => `var(${rarityVar(group)})`;

const base = (t, width, height, more = {}) => ({
  width,
  height,
  marginLeft: 56,
  marginBottom: 44,
  marginTop: 24,
  marginRight: 24,
  style: { background: 'transparent', color: t.quiet, fontFamily: t.font, fontSize: '12px', overflow: 'visible' },
  ...more,
});

/** A value as a tooltip shows it: a format may carry a .tip variant with fixed rounding (whole %, one decimal), so
 *  numbers keep the same shape as the pointer moves from mark to mark */
const tipFmt = (format) => format?.tip ?? format ?? ((v) => v);

/** An axis label as plain words for a tooltip: no arrows */
const plain = (label) => String(label ?? '').replace(/[↑↓→←]/g, '').trim();

/**
 * The chart in a figure, with an HTML tooltip in place of Plot's: the hovered mark's name as a heading, then one
 * line per measure. tip(d) -> { title, rows: [[label, value], …] } for the datum the pointer mark picked.
 */
const frame = (plot, legend, tip) => {
  const area = h('div', { class: 'chart-area' }, plot);
  if (tip) {
    const box = h('div', { class: 'chart-tip', role: 'status', hidden: true });
    area.append(box);
    let at = [0, 0];
    plot.addEventListener('pointermove', (e) => {
      const r = area.getBoundingClientRect();
      at = [e.clientX - r.left, e.clientY - r.top];
      place();
    });
    const place = () => {
      if (box.hidden) return;
      const w = box.offsetWidth, hgt = box.offsetHeight, max = area.clientWidth;
      const x = at[0] + 16 + w > max ? at[0] - 16 - w : at[0] + 16;
      box.style.left = `${Math.max(0, x)}px`;
      box.style.top = `${Math.max(0, at[1] - hgt - 12)}px`;
    };
    plot.addEventListener('input', () => {
      const d = plot.value;
      if (d == null) { box.hidden = true; return; }
      const { title, rows } = tip(d);
      box.replaceChildren(
        h('div', { class: 'tip-title' }, title),
        h('dl', {}, rows.filter(([, v]) => v != null && v !== '').flatMap(([k, v]) => [h('dt', {}, k), h('dd', {}, v)])),
      );
      box.hidden = false;
      place();
    });
    plot.addEventListener('pointerleave', () => { box.hidden = true; });
  }
  return h('figure', { class: 'chart' }, legend ?? null, area);
};

/** A legend row of swatches, in text ink (identity is never colour alone: the tooltip and table name each mark) */
const legendRow = (items) =>
  h('div', { class: 'legend' }, items.map(([label, color, shape]) =>
    h('span', { class: 'key' }, h('span', { class: `swatch ${shape ?? ''}`, style: `background:${color}` }), label)));

/**
 * A scatter split into four corners by a baseline on each axis.
 * spec: { x: {label, format, base}, y: {label, format, base, reverse}, corners: [tl, tr, bl, br], highlight: Set }
 * rows: { key, name, x, y, n, group }
 */
export function quadScatter(rows, spec, width) {
  const t = theme();
  const groups = RARITIES.map((r) => r.name).filter((g) => rows.some((r) => r.group === g));
  const colorOf = (g) => css(rarityVar(g));
  const xs = rows.map((r) => r.x), ys = rows.map((r) => r.y);
  const pad = (lo, hi, share) => { const p = (hi - lo || Math.abs(hi) || 1) * share; return [lo - p, hi + p]; };
  // The y axis gets more room so the largest dots at its ends stay clear of the corner labels
  const xDomain = pad(Math.min(spec.x.base ?? Infinity, ...xs), Math.max(spec.x.base ?? -Infinity, ...xs), 0.08);
  const yDomain = pad(Math.min(spec.y.base ?? Infinity, ...ys), Math.max(spec.y.base ?? -Infinity, ...ys), 0.18);
  // Corners are where they're drawn: with a reversed y axis the "better" (lower) values are already at the top
  const [tl, tr, bl, br] = spec.corners;
  // Labels: only the dots the search matches (up to 8), skipping any that would sit on one already placed
  const height = 380;
  const near = (a, b) =>
    (Math.abs(a.x - b.x) / (xDomain[1] - xDomain[0])) * width < 90 &&
    (Math.abs(a.y - b.y) / (yDomain[1] - yDomain[0])) * height < 18;
  const labelled = [];
  const candidates = rows.filter((r) => spec.highlight?.has(r.key)).sort((a, b) => b.n - a.n);
  for (const r of candidates) {
    if (labelled.length >= 8) break;
    if (!labelled.some((l) => near(l, r))) labelled.push(r);
  }
  // The plot area's own fill (--rarity-plot), chosen so the rarity colours keep 3:1 against it; halos and dot rings use it
  const ground = css('--rarity-plot') || t.surface;
  const corner = { fill: t.quiet, fontStyle: 'italic', stroke: ground, strokeWidth: 3 };

  const plot = Plot.plot(base(t, width, height, {
    x: { label: spec.x.label, domain: xDomain, tickFormat: spec.x.format, grid: true, nice: false },
    y: { label: spec.y.label, domain: yDomain, tickFormat: spec.y.format, grid: true, reverse: !!spec.y.reverse, nice: false },
    color: { domain: groups, range: groups.map(colorOf) },
    marks: [
      Plot.frame({ fill: ground, stroke: null }),
      Plot.gridX({ stroke: t.grid, strokeOpacity: 1 }),
      Plot.gridY({ stroke: t.grid, strokeOpacity: 1 }),
      spec.x.base != null ? Plot.ruleX([spec.x.base], { stroke: t.axis, strokeDasharray: '4 3' }) : null,
      spec.y.base != null ? Plot.ruleY([spec.y.base], { stroke: t.axis, strokeDasharray: '4 3' }) : null,
      Plot.text([tl], { frameAnchor: 'top-left', dx: 6, dy: 8, ...corner }),
      Plot.text([tr], { frameAnchor: 'top-right', dx: -6, dy: 8, ...corner }),
      Plot.text([bl], { frameAnchor: 'bottom-left', dx: 6, dy: -8, ...corner }),
      Plot.text([br], { frameAnchor: 'bottom-right', dx: -6, dy: -8, ...corner }),
      Plot.dot(rows, { x: 'x', y: 'y', r: 6, fill: 'group', fillOpacity: 0.9, stroke: ground, strokeWidth: 1.5 }),
      Plot.dot(rows, Plot.pointer({ x: 'x', y: 'y', r: 9, stroke: t.ink, strokeWidth: 2, fill: 'none' })),
      Plot.dot(rows.filter((r) => spec.highlight?.has(r.key)), { x: 'x', y: 'y', r: 9, stroke: t.ink, strokeWidth: 2, fill: 'none' }),
      Plot.text(labelled, { x: 'x', y: 'y', text: 'name', dy: -13, fill: t.ink, stroke: ground, strokeWidth: 3, fontWeight: 600 }),
    ].filter(Boolean),
  }));
  return frame(plot, legendRow(groups.map((g) => [g, colorOf(g)])), (d) => ({
    title: d.name,
    rows: [[plain(spec.x.label), tipFmt(spec.x.format)(d.x)], [plain(spec.y.label), tipFmt(spec.y.format)(d.y)], ['Rarity', d.rarity], ['n', d.n]],
  }));
}

/**
 * Bars, one per row. Long category names (encounters, sources) go horizontal; short ordinal ones (Ascension, act)
 * stand up. spec: { value: {label, format}, category: {label}, horizontal, highlight }
 * rows: { key, name, value, n }
 */
export function bars(rows, spec, width) {
  const t = theme();
  // spec.colorBy: { field, values }: each value gets a categorical slot in order (the legend names them)
  const by = spec.colorBy;
  const colorOf = (v) => t.slots[Math.max(0, by.values.indexOf(v))];
  const fill = (r) => (spec.highlight?.has(r.key) ? t.ink : by ? colorOf(r[by.field]) : t.bar);
  const marks = (horizontal) => [
    horizontal ? Plot.gridX({ stroke: t.grid, strokeOpacity: 1 }) : Plot.gridY({ stroke: t.grid, strokeOpacity: 1 }),
    horizontal
      ? Plot.barX(rows, { y: 'name', x: 'value', fill, rx: 2, inset: 1 })
      : Plot.barY(rows, { x: 'name', y: 'value', fill, rx: 2, inset: 2 }),
    horizontal
      ? Plot.barX(rows, Plot.pointerY({ y: 'name', x: 'value', fill: 'none', stroke: t.ink, strokeWidth: 2, rx: 2, inset: 1 }))
      : Plot.barY(rows, Plot.pointerX({ x: 'name', y: 'value', fill: 'none', stroke: t.ink, strokeWidth: 2, rx: 2, inset: 2 })),
    spec.base != null ? (horizontal ? Plot.ruleX([spec.base], { stroke: t.axis, strokeDasharray: '4 3' }) : Plot.ruleY([spec.base], { stroke: t.axis, strokeDasharray: '4 3' })) : null,
    horizontal ? Plot.ruleX([0], { stroke: t.axis }) : Plot.ruleY([0], { stroke: t.axis }),
  ].filter(Boolean);
  const plot = spec.horizontal
    ? Plot.plot(base(t, width, Math.max(160, rows.length * 22 + 64), {
        marginLeft: Math.min(220, 12 + 7 * Math.max(...rows.map((r) => String(r.name).length), 4)),
        x: { label: spec.value.label, tickFormat: spec.value.format, nice: true },
        y: { label: null, domain: rows.map((r) => r.name) },
        marks: marks(true),
      }))
    : Plot.plot(base(t, width, 300, {
        x: { label: spec.category?.label ?? null, domain: rows.map((r) => r.name), padding: 0.25 },
        y: { label: spec.value.label, tickFormat: spec.value.format, nice: true },
        marks: marks(false),
      }));
  const shown = by ? by.values.filter((v) => rows.some((r) => r[by.field] === v)) : [];
  return frame(plot, shown.length ? legendRow(shown.map((v) => [v, colorOf(v)])) : null, (d) => ({
    title: d.name, rows: [[plain(spec.value.label), tipFmt(spec.value.format)(d.value)], ...(by ? [[by.label, d[by.field]]] : []), ['n', d.n]],
  }));
}

/**
 * Bars side by side, one per series in each group: losses and abandons by act, Cooldown reductions and increases.
 * spec: { value: {label, format}, category: {label}, series: [{ id, label }], horizontal }
 * points: { name, series (label), value, n }, in group order
 */
export function groupedBars(points, spec, width) {
  const t = theme();
  const series = spec.series.map((s) => s.label).filter((s) => points.some((p) => p.series === s));
  const colorOf = (s) => t.slots[spec.series.findIndex((x) => x.label === s)];
  const names = [...new Set(points.map((p) => p.name))];
  const color = { domain: series, range: series.map(colorOf) };
  const plot = spec.horizontal
    ? Plot.plot(base(t, width, Math.max(180, names.length * (series.length * 12 + 10) + 64), {
        marginLeft: Math.min(220, 12 + 7 * Math.max(...names.map((n) => String(n).length), 4)),
        x: { label: spec.value.label, tickFormat: spec.value.format, nice: true, grid: true },
        y: { axis: null, domain: series },
        fy: { label: null, domain: names, padding: 0.15 },
        color,
        marks: [
          Plot.barX(points, { fy: 'name', y: 'series', x: 'value', fill: 'series', rx: 2 }),
          Plot.barX(points, Plot.pointer({ fy: 'name', y: 'series', x: 'value', fill: 'none', stroke: t.ink, strokeWidth: 2, rx: 2 })),
          Plot.ruleX([0], { stroke: t.axis }),
        ],
      }))
    : Plot.plot(base(t, width, 300, {
        x: { axis: null, domain: series, padding: 0.1 },
        fx: { label: spec.category?.label ?? null, domain: names, padding: 0.2 },
        y: { label: spec.value.label, tickFormat: spec.value.format, nice: true, grid: true },
        color,
        marks: [
          Plot.barY(points, { fx: 'name', x: 'series', y: 'value', fill: 'series', rx: 2 }),
          Plot.barY(points, Plot.pointer({ fx: 'name', x: 'series', y: 'value', fill: 'none', stroke: t.ink, strokeWidth: 2, rx: 2 })),
          Plot.ruleY([0], { stroke: t.axis }),
        ],
      }));
  return frame(plot, legendRow(series.map((s) => [s, colorOf(s)])), (d) => ({
    title: d.name, rows: [[d.series, tipFmt(spec.value.format)(d.value)], ['n', d.n]],
  }));
}

/**
 * Step lines, one per group, each named at its end. spec: { x: {label}, y: {label, format} }
 * points: { group, x, y }
 */
export function lines(points, spec, width) {
  const t = theme();
  const groups = [...new Set(points.map((p) => p.group))];
  const colorOf = (g) => t.slots[groups.indexOf(g) % t.slots.length];
  const ends = groups.map((g) => points.filter((p) => p.group === g).at(-1));
  const plot = Plot.plot(base(t, width, 340, {
    marginRight: 96,
    x: { label: spec.x.label },
    y: { label: spec.y.label, tickFormat: spec.y.format, domain: [0, 1] },
    color: { domain: groups, range: groups.map(colorOf) },
    marks: [
      Plot.gridY({ stroke: t.grid, strokeOpacity: 1 }),
      Plot.ruleY([0], { stroke: t.axis }),
      Plot.line(points, { x: 'x', y: 'y', stroke: 'group', strokeWidth: 2, curve: 'step-after' }),
      Plot.dot(points, Plot.pointer({ x: 'x', y: 'y', r: 5, fill: 'group', stroke: t.surface, strokeWidth: 2 })),
      groups.length > 1 ? Plot.text(ends, { x: 'x', y: 'y', text: 'group', dx: 8, textAnchor: 'start', fill: t.ink }) : null,
    ].filter(Boolean),
  }));
  return frame(plot, groups.length > 1 ? legendRow(groups.map((g) => [g, colorOf(g), 'line'])) : null, (d) => ({
    title: d.group, rows: [[plain(spec.x.label), d.x], [plain(spec.y.label), tipFmt(spec.y.format)(d.y)]],
  }));
}

/**
 * Two values per row joined by a line: not upgraded and upgraded. spec: { x: {label, format, base}, labels: [a, b] }
 * rows: { key, name, a, b, n }
 */
export function dumbbell(rows, spec, width) {
  const t = theme();
  const [la, lb] = spec.labels;
  const points = rows.flatMap((r) => [
    { name: r.name, x: r.a, which: la, n: r.na, row: r },
    { name: r.name, x: r.b, which: lb, n: r.nb, row: r },
  ]);
  const plot = Plot.plot(base(t, width, Math.max(160, rows.length * 24 + 64), {
    marginLeft: Math.min(220, 12 + 7 * Math.max(...rows.map((r) => String(r.name).length), 4)),
    x: { label: spec.x.label, tickFormat: spec.x.format, domain: spec.x.domain, nice: true },
    y: { label: null, domain: rows.map((r) => r.name) },
    color: { domain: [la, lb], range: [t.slots[0], t.slots[1]] },
    marks: [
      Plot.gridX({ stroke: t.grid, strokeOpacity: 1 }),
      spec.x.base != null ? Plot.ruleX([spec.x.base], { stroke: t.axis, strokeDasharray: '4 3' }) : null,
      Plot.link(rows, { y1: 'name', y2: 'name', x1: 'a', x2: 'b', stroke: t.axis, strokeWidth: 2 }),
      Plot.dot(points, { y: 'name', x: 'x', fill: 'which', r: 6, stroke: t.surface, strokeWidth: 2 }),
      Plot.dot(points, Plot.pointer({ y: 'name', x: 'x', r: 9, stroke: t.ink, strokeWidth: 2, fill: 'none' })),
    ].filter(Boolean),
  }));
  return frame(plot, legendRow([[la, t.slots[0]], [lb, t.slots[1]]]), (d) => ({
    title: d.name,
    rows: [
      [la, d.row.a == null ? null : `${tipFmt(spec.x.format)(d.row.a)} (n=${d.row.na})`],
      [lb, d.row.b == null ? null : `${tipFmt(spec.x.format)(d.row.b)} (n=${d.row.nb})`],
      [spec.gapLabel, d.row.diff == null ? null : spec.gapFormat(d.row.diff)],
    ],
  }));
}
