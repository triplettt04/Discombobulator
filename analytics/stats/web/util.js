// Small helpers shared by the stats page: building elements, formatting numbers, ratios.

/** h('div', { class: 'x' }, child, [children], 'text') */
export const h = (tag, attrs = {}, ...children) => {
  const el = document.createElement(tag);
  for (const [k, v] of Object.entries(attrs)) {
    if (v === undefined || v === null || v === false) continue;
    if (k === 'class') el.className = v;
    else if (k.startsWith('on') && typeof v === 'function') el.addEventListener(k.slice(2), v);
    else el.setAttribute(k, v === true ? '' : v);
  }
  for (const child of children.flat(Infinity)) if (child !== null && child !== undefined && child !== false) el.append(child);
  return el;
};

/** a / b, or null when b is 0 or missing */
export const ratio = (a, b) => (b ? Number(a ?? 0) / Number(b) : null);

const none = (v) => v === null || v === undefined || Number.isNaN(v);

/** Number formats. Rates are stored as 0..1; pts are percentage points already. */
export const fmt = {
  text: (v) => (v === null || v === undefined || v === '' ? '–' : String(v)),
  int: (v) => (none(v) ? '–' : Math.round(Number(v)).toLocaleString('en')),
  dec: (v) => (none(v) ? '–' : Number(v).toLocaleString('en', { minimumFractionDigits: 2, maximumFractionDigits: 2 })),
  dec1: (v) => (none(v) ? '–' : Number(v).toLocaleString('en', { minimumFractionDigits: 1, maximumFractionDigits: 1 })),
  pct: (v) => (none(v) ? '–' : `${(100 * Number(v)).toLocaleString('en', { maximumFractionDigits: 0 })}%`),
  delta: (v) => fmtChange('dec', v),
  delta1: (v) => fmtChange('dec1', v),
  /** A signed whole number: the difference of two counts */
  deltaInt: (v) => fmtChange('int', v),
  pts: (v) => (none(v) ? '–' : `${v > 0 ? '+' : v < 0 ? '−' : ''}${Math.abs(Math.round(v))}`),
};

/** The change between two values in a column's own unit: a rate's change is in percentage points */
export const change = (type, a, b) => {
  if (none(a) || none(b)) return null;
  return type === 'pct' ? 100 * (b - a) : b - a;
};
/** How a change is written: points for rates, signed numbers otherwise */
export const fmtChange = (type, v) => {
  if (none(v)) return '–';
  if (type === 'pct' || type === 'pts') return fmt.pts(v);
  const sign = v > 0 ? '+' : v < 0 ? '−' : '';
  const digits = type === 'int' || type === 'deltaInt' ? 0 : type === 'dec1' || type === 'delta1' ? 1 : 2;
  return sign + Math.abs(v).toLocaleString('en', { minimumFractionDigits: digits, maximumFractionDigits: digits });
};

/** "v0.10" sorts after "v0.9" */
export const newestFirst = (a, b) => {
  const pa = a.replace(/^v/, '').split(/[.-]/), pb = b.replace(/^v/, '').split(/[.-]/);
  for (let i = 0; i < Math.max(pa.length, pb.length); i++) {
    const na = Number(pa[i] ?? 0), nb = Number(pb[i] ?? 0);
    if (Number.isNaN(na) || Number.isNaN(nb)) {
      const c = (pb[i] ?? '').localeCompare(pa[i] ?? '');
      if (c) return c;
    } else if (na !== nb) return nb - na;
  }
  return 0;
};

/** Pseudo-samples a shrunk difference is pulled toward 0 by */
export const SHRINK_K = 10;
/**
 * A difference from a baseline, shrunk toward 0 by the sample behind it: n / (n + k) of it, as if k more samples sat
 * exactly on the baseline (empirical-Bayes style). Used to rank, so a 5-run extreme doesn't outrank a 50-run lead;
 * tables and callout sentences still show raw values.
 */
export const shrunk = (diff, n, k = SHRINK_K) => (diff == null || Number.isNaN(diff) || !n ? null : diff * (Number(n) / (Number(n) + k)));

/** Sum of a field over rows */
export const sum = (rows, key) => rows.reduce((s, r) => s + Number(r[key] ?? 0), 0);

/** Group rows by a key function into a Map of arrays */
export const groupBy = (rows, keyOf) => {
  const out = new Map();
  for (const r of rows) {
    const k = keyOf(r);
    if (!out.has(k)) out.set(k, []);
    out.get(k).push(r);
  }
  return out;
};
