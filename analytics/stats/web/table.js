// The table under the chart: the insight's rows with its columns, sortable. In compare mode each column marked
// compare becomes a group: one column per version and Δ (newest minus oldest), under a heading row with its name.

import { rarityColor, rarityGroup } from './charts.js';
import { change, fmt, fmtChange, h } from './util.js';

/** A rarity with the chart's dot for it, the name in text ink */
const badge = (rarity) =>
  h('span', { class: 'badge' }, h('span', { class: 'dot', style: `background: ${rarityColor(rarityGroup(rarity))}` }), rarity);

const isText = (c) => c.type === 'text';

/**
 * rows: the rows to show. columns: the kind's columns. minN: rows under it are marked low data.
 * compare: null, or { versions: ['v0.3', 'v0.4'] (oldest first), byVersion: Map(version -> Map(key -> row)) }.
 * sort: { key, dir } (key is a column key, or "key@version" / "key@delta" in compare mode). onSort(sort).
 */
export function table({ rows, columns, minN, compare, sort, onSort }) {
  const versions = compare?.versions ?? [];
  const grouped = (c) => compare && c.compare;

  /** The value a sort key reads from a row */
  const read = (key, r) => {
    const [k, which] = key.split('@');
    if (!which) return r[k];
    const c = columns.find((x) => x.key === k);
    const at = (v) => compare.byVersion.get(v)?.get(r.key)?.[k];
    return which === 'delta' ? change(c.type, at(versions[0]), at(versions.at(-1))) : at(which);
  };

  // A sort on a column that isn't shown (a version or Δ column after compare was turned off) is ignored
  const [sk, which] = (sort?.key ?? '').split('@');
  if (sort?.key && (!columns.some((c) => c.key === sk) || (which && !(compare && [...versions, 'delta'].includes(which))))) sort = null;

  let shown = rows;
  if (sort?.key) {
    const c = columns.find((x) => x.key === sort.key.split('@')[0]);
    shown = [...rows].sort((a, b) => {
      const va = read(sort.key, a), vb = read(sort.key, b);
      if (va === null || va === undefined) return 1;
      if (vb === null || vb === undefined) return -1;
      return (isText(c) && !sort.key.includes('@') ? String(va).localeCompare(String(vb)) : Number(va) - Number(vb)) * sort.dir;
    });
  }

  const sortButton = (key, label, c, title) => {
    const active = sort?.key === key;
    const button = h('button', { type: 'button', class: 'sort', title: title ?? null }, label);
    button.addEventListener('click', () =>
      onSort(active ? { key, dir: -sort.dir } : { key, dir: isText(c) && !key.includes('@') ? 1 : -1 }));
    return { button, aria: active ? (sort.dir > 0 ? 'ascending' : 'descending') : null };
  };

  const top = [], sub = [];
  for (const c of columns) {
    if (grouped(c)) {
      top.push(h('th', { colspan: versions.length + 1, class: 'group', scope: 'colgroup', title: c.title ?? null }, c.label));
      for (const v of [...versions, 'delta']) {
        const s = sortButton(`${c.key}@${v}`, v === 'delta' ? 'Δ' : v, c, v === 'delta' ? `${versions.at(-1)} minus ${versions[0]}` : null);
        sub.push(h('th', { scope: 'col', class: v === versions[0] ? 'first' : null, 'aria-sort': s.aria }, s.button));
      }
    } else {
      const s = sortButton(c.key, c.label, c, c.title);
      top.push(h('th', { scope: 'col', rowspan: compare ? 2 : null, class: isText(c) ? 'text' : null, 'aria-sort': s.aria }, s.button));
    }
  }

  const cell = (c, v, label, extra = {}) => {
    if (c.badge && v) return h('td', { class: 'text', 'data-l': label, ...extra }, badge(v));
    return h('td', { class: isText(c) ? 'text' : null, 'data-l': label, ...extra }, (fmt[c.type] ?? fmt.text)(v));
  };

  const body = shown.map((r) => {
    const low = r.n < minN;
    return h('tr', { class: low ? 'low' : null }, columns.flatMap((c) => {
      if (!grouped(c)) {
        const td = cell(c, r[c.key], c.label);
        if (c.key === 'name' && low) td.append(' ', h('span', { class: 'low-tag' }, 'low data'));
        return [td];
      }
      const values = versions.map((v) => compare.byVersion.get(v)?.get(r.key)?.[c.key]);
      const delta = change(c.type, values[0], values.at(-1));
      return [
        ...values.map((v, i) => cell(c, v, `${c.label}, ${versions[i]}`, { class: i === 0 ? 'first' : null })),
        h('td', { 'data-l': `${c.label}, Δ`, class: `delta ${delta > 0 ? 'up' : delta < 0 ? 'down' : ''}` }, fmtChange(c.type, delta)),
      ];
    }));
  });

  if (!shown.length) return h('wa-callout', { variant: 'neutral', size: 's' }, 'No rows match these filters.');
  return h('wa-scroller', { class: 'table-frame' },
    h('table', { class: `data wa-hover-rows${compare ? ' compare' : ''}` },
      h('thead', {}, h('tr', {}, top), compare ? h('tr', {}, sub) : null),
      h('tbody', {}, body)));
}
