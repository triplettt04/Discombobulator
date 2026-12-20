// Every insight the page can show, grouped by what it is about: Cards, Relics, Potions, Choices, Runs & fights,
// Mechanics, Merchant (the Topic select). An insight has kinds, the views of that topic (the View select: Pick rate,
// Usage, Siphons…), and a kind may have a second select: "Against" when it puts an item's measure against an outcome,
// "By" when it splits a measure into groups. A kind turns a snapshot's sections into rows, and says how to chart,
// tabulate and describe them. Kinds that mean the same thing in several topics share an id (pick, usage, upgrades,
// rerolls), so switching topic keeps the view.
//
// Row fields every kind fills: key (unique), name, n (the sample size the minimum-n control tests). Scatter kinds add
// x, y, group and yn (the sample behind y, which callouts weigh); bar kinds add value.

import { isMod, meta, name, optionName, tidy } from './catalog.js';
import { rarityGroup } from './charts.js';
import { fmt, fmtChange, groupBy, ratio, shrunk, sum } from './util.js';

// ---------- shared pieces ----------

const pctTick = (v) => `${Math.round(100 * v)}%`;
const decTick = (v) => Number(v).toLocaleString('en', { maximumFractionDigits: 1 });
const intTick = (v) => Math.round(Number(v)).toLocaleString('en');
/** A difference of two rates (stored 0..1) in percentage points */
const ptsTick = (v) => `${fmt.pts(100 * v)} pts`;
// Tooltips round the same way for every mark: whole percentages, one decimal, whole counts
pctTick.tip = fmt.pct;
decTick.tip = fmt.dec1;
intTick.tip = fmt.int;
ptsTick.tip = ptsTick;

/** Win rate of all Standard and Daily runs, the baseline every "vs all runs" compares to */
const baseWin = (ds) => ratio(ds.summary.standard_wins, ds.summary.standard_runs);
const baseDmg = (ds) => ratio(ds.summary.standard_dmg, ds.summary.standard_fights);
const baseTurns = (ds) => ratio(ds.summary.standard_turns, ds.summary.standard_fights);
/** Average floor reached by all Standard and Daily runs (a win ends on the last floor) */
const baseFloor = (ds) => ratio(ds.summary.standard_floor, ds.summary.standard_runs);

/** Against: picked against skipped, the run-level outcomes (win rate, floor reached) and the per-fight ones */
const AGAINST = {
  delta: { id: 'delta', label: 'Picked vs skipped' },
  played: { id: 'delta', label: 'Played vs not played' },
  win: { id: 'win', label: 'Win rate vs all runs' },
  floor: { id: 'floor', label: 'Floor reached' },
  dmg: { id: 'dmg', label: 'Damage taken per fight' },
  turns: { id: 'turns', label: 'Turns per fight' },
};
const against = (...ids) => ({ label: 'Against', options: ids.map((id) => AGAINST[id]) });
const perFightOpt = (opt) => opt === 'dmg' || opt === 'turns';

/** A run-level outcome for runs with an item: y (win rate or average floor) and vs_all (points, or floors) */
const runOutcome = (opt, wins, floor, runs, ds) => {
  if (opt === 'floor') {
    const y = ratio(floor, runs);
    return { y, vs_all: y == null ? null : y - baseFloor(ds) };
  }
  const y = ratio(wins, runs);
  return { y, vs_all: runs ? 100 * (y - baseWin(ds)) : null };
};
const runAxis = (opt, ds) => opt === 'floor'
  ? { label: '↑ Floor reached', format: decTick, base: baseFloor(ds) }
  : { label: '↑ Win rate', format: pctTick, base: baseWin(ds) };
/** Swap a kind's win columns (Win %, Win % vs all runs) for floor ones when Against is Floor reached */
const outcomeCols = (cols, opt) => opt !== 'floor' ? cols : cols.map((c) =>
  c.key === 'y' && c.type === 'pct' ? col('y', 'Avg floor', 'dec1', { compare: c.compare })
    : c.key === 'vs_all' ? col('vs_all', 'Floor vs all runs', 'delta1', { compare: true, title: 'Average floor reached by runs with it, minus the average over all Standard and Daily runs' })
      : c);
/** "runs with it reach floor 31 on average (+4 vs all runs)" or the win-rate sentence */
const outcomeSays = (opt, r, ds, subject) => opt === 'floor'
  ? `${subject} reach floor ${fmt.dec1(r.y)} on average (${fmtChange('dec1', r.vs_all)} vs all runs)`
  : winVsAll(r.y, baseWin(ds), subject);

/** "runs with it win 12 pts more often than all runs" */
const winVsAll = (y, base, subject) => {
  const pts = Math.round(100 * (y - base));
  if (pts === 0) return `${subject} win as often as all runs`;
  return `${subject} win ${Math.abs(pts)} pts ${pts > 0 ? 'more' : 'less'} often than all runs`;
};

/** The two run groups behind a "picked vs skipped" (or "played vs not played") comparison */
const SPLIT = ['runs_picked', 'wins_picked', 'floor_picked', 'runs_skipped', 'wins_skipped', 'floor_skipped'];
const split = (r) => Object.fromEntries(SPLIT.map((k) => [k, Number(r[k] ?? 0)]));
/** y = win rate of the first group minus the second; yn = the smaller group, the sample the difference rests on */
const splitOutcome = (winsA, runsA, winsB, runsB) => {
  const wp = ratio(winsA, runsA), ws = ratio(winsB, runsB);
  const y = wp != null && ws != null ? wp - ws : null;
  return { wp, ws, y, delta_pts: y == null ? null : 100 * y, yn: Math.min(runsA, runsB) };
};
const deltaAxis = (what) => ({ label: `↑ Win rate when ${what}, minus when not`, format: ptsTick, base: 0 });

/** Metadata columns of each catalog kind */
const metaFields = (catalogKind, id) => {
  const m = meta(catalogKind, id);
  return {
    rarity: m.rarity ?? 'Unknown',
    type: m.type ?? null,
    cost: m.cost === undefined ? null : m.cost === null ? 'Unplayable' : String(m.cost),
    pool: m.pool ?? (isMod(id) ? 'Discombobulator' : 'Unknown'),
    group: rarityGroup(m.rarity),
  };
};

const col = (key, label, type = 'int', more = {}) => ({ key, label, type, ...more });
const nameCol = (label) => col('name', label, 'text', { sticky: true });
const META_COLS = {
  cards: [col('rarity', 'Rarity', 'text', { badge: true }), col('type', 'Type', 'text'), col('cost', 'Cost', 'text'), col('pool', 'Pool', 'text')],
  relics: [col('rarity', 'Rarity', 'text', { badge: true }), col('pool', 'Pool', 'text')],
  potions: [col('rarity', 'Rarity', 'text', { badge: true }), col('pool', 'Pool', 'text')],
};
const ITEM_ATTRS = { cards: ['rarity', 'type', 'cost', 'pool'], relics: ['rarity', 'pool'], potions: ['rarity', 'pool'] };

/** The "vs all runs" column, in points */
const vsAll = (label = 'Win % vs all runs') => col('vs_all', label, 'pts', { compare: true, title: 'Win rate of runs with it, minus the win rate of all Standard and Daily runs, in percentage points' });

/**
 * Callouts for a scatter: the strongest, the weakest, and the best of the rarely picked. Ranked by how far each sits
 * from the y baseline, shrunk by the sample behind it (yn), so a small sample's extreme doesn't win by luck.
 */
function scatterCallouts(rows, spec, sentence) {
  const ok = rows.filter((r) => r.x != null && r.y != null);
  if (!ok.length) return [];
  const sign = spec.y.reverse ? -1 : 1;
  const score = (r) => shrunk(sign * (r.y - (spec.y.base ?? 0)), r.yn ?? r.n) ?? 0;
  const best = ok.reduce((a, b) => (score(b) > score(a) ? b : a));
  const worst = ok.reduce((a, b) => (score(b) < score(a) ? b : a));
  const xBase = spec.x.base ?? 0;
  const hidden = ok.filter((r) => r.x < xBase && score(r) > 0);
  const gem = hidden.length ? hidden.reduce((a, b) => (score(b) > score(a) ? b : a)) : null;
  return [...new Set([best, gem, worst].filter(Boolean))].map(sentence);
}

/** Corner labels: [top left, top right, bottom left, bottom right] */
const CORNERS = {
  pick: ['strong but skipped', 'strong and popular', 'weak and skipped', 'popular but weak'],
  delta: ['under-picked', 'rightly picked', 'rightly skipped', 'over-picked'],
  playDelta: ['pays off, played little', 'pays off, played a lot', "doesn't pay off, played little", "played a lot, doesn't pay off"],
  usage: ['strong but rarely used', 'strong and used a lot', 'weak and rarely used', 'used a lot but weak'],
  dmg: ['less damage taken, rarely used', 'less damage taken, used a lot', 'more damage taken, rarely used', 'more damage taken, used a lot'],
  floor: ['deep runs, rarely used', 'deep runs, used a lot', 'short runs, rarely used', 'short runs, used a lot'],
  pickFloor: ['deep runs but skipped', 'deep runs and popular', 'short runs and skipped', 'popular but short runs'],
  turns: ['short fights, rarely used', 'short fights, used a lot', 'long fights, rarely used', 'long fights, used a lot'],
  pickDmg: ['less damage taken but skipped', 'less damage taken and popular', 'more damage taken and skipped', 'popular but more damage taken'],
  pickTurns: ['shorter fights but skipped', 'shorter fights and popular', 'longer fights and skipped', 'popular but longer fights'],
};

/** x baseline for a scatter: the pooled rate over the rows shown */
const pooled = (rows, num, den) => ratio(sum(rows, num), sum(rows, den));

/** Merchant purchases of one kind (card, relic, potion) by item, every mode */
const boughtBy = (ds, kind) => new Map((ds.s.merchant ?? []).filter((r) => r.kind === kind).map((r) => [r.item, Number(r.bought)]));
const BOUGHT_TITLE = {
  card: 'Bought at the Merchant, in any mode. Runs list only colorless card purchases',
  relic: 'Bought at the Merchant, in any mode',
  potion: 'Bought at the Merchant, in any mode',
};

// ---------- Pick rate ----------

/**
 * A pick-rate kind. take(row) -> { offered, picked, wins/floor/runs (runs with it), and the SPLIT fields }.
 * deckKind: 'card' or 'relic' for items that stay with the player, which can also be measured by the fights after
 * the pick. bought: the Merchant kind whose purchases get a column. noun: the rows' name in the table.
 */
const pickKind = ({ id = 'pick', label = 'Pick rate', catalog, section, idOf, nameOf, take, xLabel = 'Pick rate', columns, attrs, deckKind, filter, bought, took = 'picked' }) => ({
  id, label, attrs: attrs ?? ITEM_ATTRS[catalog] ?? [],
  second: deckKind ? against('delta', 'win', 'floor', 'dmg', 'turns') : against('delta', 'win', 'floor'),
  rows: (ds, opt) => {
    const perFight = deckKind && perFightOpt(opt);
    const fights = perFight ? new Map((ds.s.item_fights ?? []).filter((f) => f.kind === `deck_${deckKind}`).map((f) => [f.item, f])) : null;
    const base = opt === 'dmg' ? baseDmg(ds) : baseTurns(ds);
    const buys = bought ? boughtBy(ds, bought) : null;
    return (ds.s[section] ?? []).filter(filter ?? (() => true)).map((r) => {
      const t = take(r, ds);
      const row = {
        key: idOf(r), name: nameOf(r), ...(catalog ? metaFields(catalog, idOf(r)) : { group: 'Other' }), ...t,
        n: t.offered, x: ratio(t.picked, t.offered), ...runOutcome(opt, t.wins, t.floor, t.runs, ds), yn: t.runs,
        bought: buys ? buys.get(idOf(r)) ?? 0 : null,
      };
      if (opt === 'delta') Object.assign(row, splitOutcome(t.wins_picked, t.runs_picked, t.wins_skipped, t.runs_skipped));
      if (perFight) {
        const f = fights.get(idOf(r)) ?? { fights: 0, sum_dmg: 0, sum_turns: 0 };
        const y = ratio(opt === 'dmg' ? f.sum_dmg : f.sum_turns, f.fights);
        // Both axes need data: the offers behind the pick rate and the fights behind the average
        Object.assign(row, { fights: f.fights, y, yn: f.fights, vs_all: y == null ? null : y - base, n: Math.min(t.offered, f.fights) });
      }
      return row;
    });
  },
  chart: (rows, ds, opt) => ({
    type: 'quad',
    x: { label: `${xLabel} →`, format: pctTick, base: pooled(rows, 'picked', 'offered') },
    y: opt === 'delta' ? deltaAxis(took)
      : deckKind && opt === 'dmg' ? { label: '↑ Less damage taken per fight after picking', format: decTick, base: baseDmg(ds), reverse: true }
      : deckKind && opt === 'turns' ? { label: '↑ Fewer turns per fight after picking', format: decTick, base: baseTurns(ds), reverse: true }
      : runAxis(opt, ds),
    corners: opt === 'delta' ? CORNERS.delta : deckKind && opt === 'dmg' ? CORNERS.pickDmg : deckKind && opt === 'turns' ? CORNERS.pickTurns : opt === 'floor' ? CORNERS.pickFloor : CORNERS.pick,
  }),
  columns: (opt) => {
    const head = columns.slice(0, 3);
    const cols = opt === 'delta'
      ? [...head, col('runs_picked', `Runs ${took} in`, 'int', { title: `Runs that were offered it and ${took} it at least once` }),
          col('wp', `Win %, ${took}`, 'pct'),
          col('runs_skipped', 'Runs skipped in', 'int', { title: `Runs that were offered it and never ${took} it` }),
          col('ws', 'Win %, skipped', 'pct'),
          col('delta_pts', 'Win Δ', 'pts', { compare: true, title: `Win rate of the runs that ${took} it minus the runs that skipped it, in percentage points` })]
      : deckKind && perFightOpt(opt)
        ? [...head,
            col('fights', 'Fights after', { title: deckKind === 'card' ? 'Fights fought with it in the deck, after the floor it was gained on' : 'Fights fought while holding it, after the floor it was gained on' }),
            col('y', opt === 'dmg' ? 'Damage taken per fight' : 'Turns per fight', 'dec', { compare: true }),
            col('vs_all', 'vs all fights', 'delta', { title: 'Minus the average over every fight' })]
        : outcomeCols(columns, opt);
    return [nameCol(catalog === 'cards' ? 'Card' : catalog === 'potions' ? 'Potion' : catalog === 'relics' ? 'Relic' : 'Option'),
      ...(META_COLS[catalog] ?? []), ...cols, ...(bought ? [col('bought', 'Bought', 'int', { title: BOUGHT_TITLE[bought] })] : [])];
  },
  callout: (r, ds, opt) => opt === 'delta'
    ? `${r.name} is ${took} ${fmt.pct(r.x)} of the time it's offered. Runs that ${took} it win ${fmt.pct(r.wp)}, runs that skipped it ${fmt.pct(r.ws)} (${fmt.pts(r.delta_pts)} pts; ${fmt.int(r.runs_picked)} ${took}, ${fmt.int(r.runs_skipped)} skipped).`
    : deckKind && perFightOpt(opt)
      ? `${r.name} is picked ${fmt.pct(r.x)} of the time it's offered. After picking it, ${opt === 'dmg' ? `the player takes ${fmt.dec1(r.y)} damage` : `fights take ${fmt.dec1(r.y)} turns`} per fight on average (${fmtChange('dec', r.vs_all)} vs all fights, ${fmt.int(r.fights)} fights).`
      : `${r.name} is ${took} ${fmt.pct(r.x)} of the time it's offered, and ${outcomeSays(opt, r, ds, 'runs with it')} (n=${r.n}).`,
  note: (opt) => opt === 'delta'
    ? `Runs that were offered it and ${took} it, against runs that were offered it and never did. Both reached the same choice, so a long run doesn't flatter either side. A run that skipped it may still have got it some other way.`
    : deckKind && perFightOpt(opt)
      ? `Counts the fights after the floor it was gained on (from any source${deckKind === 'relic' ? ': a reward or the shop' : ''}) until it was removed.`
      : null,
});

/** The first three columns of a pick kind (offers, picks, pick rate), then the run-outcome ones */
const pickCols = (offered = 'Offered', picked = 'Picked', runs = 'Runs with it', pct = 'Pick %') => [
  col('offered', offered), col('picked', picked), col('x', pct, 'pct', { compare: true }),
  col('runs', runs), col('y', 'Win %', 'pct'), vsAll(),
];

/**
 * One pick kind over two screens: rewards, and the options a chosen Reroll showed. A Screen filter tells them apart
 * and starts on Reward, since the two pick rates mean different things (a Reroll must take one of its options).
 */
const withScreens = (reward, reroll) => ({
  ...reward,
  attrs: [...reward.attrs, 'screen'],
  defaultAttrs: { screen: ['Reward'] },
  rows: (ds, opt) => [
    ...reward.rows(ds, opt).map((r) => ({ ...r, screen: 'Reward' })),
    // The fights after a pick count the card from any source, so per-fight views show the reward rows only
    ...(perFightOpt(opt) ? [] : reroll.rows(ds, opt).map((r) => ({ ...r, key: `reroll:${r.key}`, name: `${r.name} (Reroll)`, screen: 'Chosen Reroll', bought: null }))),
  ],
  columns: (opt) => {
    const cols = reward.columns(opt);
    const at = cols.findIndex((c) => c.key === 'offered');
    return [...cols.slice(0, at), col('screen', 'Screen', 'text'), ...cols.slice(at).map((c) => (c.key === 'runs'
      ? { ...c, title: 'Reward rows: runs that ended with it. Chosen Reroll rows: runs that picked it' } : c))];
  },
  note: (opt) => [reward.note(opt), perFightOpt(opt) ? null : 'Screen: a reward, or the options a chosen Reroll showed.'].filter(Boolean).join(' '),
});

const cardRewardPick = pickKind({
  catalog: 'cards', section: 'card_picks', idOf: (r) => r.card, nameOf: (r) => name(r.card, 'cards'),
  take: (r) => ({ offered: r.offered, picked: r.picked, wins: r.wins_with, floor: r.floor_with, runs: r.runs_with, ...split(r) }),
  columns: pickCols('Offered', 'Picked', 'Runs ending with it'), deckKind: 'card', bought: 'card',
});
const cardRerollPick = pickKind({
  catalog: 'cards', section: 'reroll_picks', idOf: (r) => r.card, nameOf: (r) => name(r.card, 'cards'),
  // Snapshots from before potion Rerolls were recorded have no kind: every row is a card
  filter: (r) => (r.kind ?? 'card') === 'card',
  take: (r) => ({ offered: r.offered, picked: r.picked, wins: r.wins_picked, floor: r.floor_picked, runs: r.runs_picked, ...split(r) }),
  columns: pickCols('Offered', 'Picked', 'Runs that picked it'),
});
const potionRewardPick = pickKind({
  catalog: 'potions', section: 'potions', idOf: (r) => r.potion, nameOf: (r) => name(r.potion, 'potions'),
  take: (r) => ({ offered: r.offered, picked: r.picked, wins: r.wins_used, floor: r.floor_used, runs: r.runs_used, ...split(r) }),
  columns: pickCols('Offered', 'Picked', 'Runs that used it'), bought: 'potion',
});
const potionRerollPick = pickKind({
  catalog: 'potions', section: 'reroll_picks', idOf: (r) => r.card, nameOf: (r) => name(r.card, 'potions'),
  filter: (r) => r.kind === 'potion',
  take: (r) => ({ offered: r.offered, picked: r.picked, wins: r.wins_picked, floor: r.floor_picked, runs: r.runs_picked, ...split(r) }),
  columns: pickCols('Offered', 'Picked', 'Runs that picked it'),
});

const relicPick = pickKind({
  catalog: 'relics', section: 'relic_choices', idOf: (r) => r.relic, nameOf: (r) => name(r.relic, 'relics'),
  take: (r) => ({ offered: r.offered, picked: r.picked, wins: r.wins_with, floor: r.floor_with, runs: r.runs_with, ended_slotted: r.ended_slotted, ...split(r) }),
  columns: [...pickCols('Offered', 'Picked', 'Runs ending with it'), col('ended_slotted', 'Ended slotted')], deckKind: 'relic', bought: 'relic',
});
const slotPick = pickKind({
  id: 'slot', label: 'Slot rate', catalog: 'relics', section: 'slotted_relics', idOf: (r) => r.relic, nameOf: (r) => name(r.relic, 'relics'),
  xLabel: 'Slot rate', took: 'slotted',
  take: (r) => ({
    offered: r.offered, picked: r.slotted, wins: r.wins_slotted, floor: r.floor_slotted, runs: r.runs_slotted,
    kept: ratio(r.kept, r.held), held: r.held, fights_slotted: r.fights_slotted, ...split(r),
  }),
  columns: [
    col('offered', 'Offered'), col('picked', 'Slotted'), col('x', 'Slot %', 'pct', { compare: true }),
    col('held', 'Held', { title: 'Slot Relic screens it was already slotted on' }),
    col('kept', 'Kept %', 'pct', { title: 'Of the screens it was already slotted on, the ones where it was not swapped out' }),
    col('fights_slotted', 'Fights slotted'), col('runs', 'Runs slotted in'), col('y', 'Win %', 'pct'), vsAll(),
  ],
});
const ancientPick = pickKind({
  id: 'ancients', label: 'Ancient options', section: 'ancients', attrs: ['source'],
  idOf: (r) => `${r.ancient}.${r.option}`, nameOf: (r) => `${name(r.ancient, 'events')}: ${optionName(r.ancient, r.option)}`,
  take: (r) => ({ offered: r.offered, picked: r.picked, wins: r.wins_picked, floor: r.floor_picked, runs: r.runs_picked, source: name(r.ancient, 'events'), ...split(r) }),
  columns: [col('offered', 'Offered'), col('picked', 'Picked'), col('x', 'Pick %', 'pct', { compare: true }), col('source', 'Ancient', 'text'),
    col('runs', 'Runs that picked it'), col('y', 'Win %', 'pct'), vsAll()],
});

// ---------- Usage ----------

/**
 * A usage kind: per run against win rate or floor reached, per fight against damage taken or turns. perRun rows may
 * carry runs_unplayed (runs that ended with it but never used it), which adds "Played vs not played".
 */
const usageKind = ({ id = 'usage', label = 'Usage', catalog, verb, noun, perRun, fightKind, splits }) => ({
  id, label, attrs: ITEM_ATTRS[catalog],
  second: splits ? against('played', 'win', 'floor', 'dmg', 'turns') : against('win', 'floor', 'dmg', 'turns'),
  rows(ds, opt) {
    if (!perFightOpt(opt)) {
      return perRun(ds).map((r) => ({
        ...r, ...metaFields(catalog, r.key), name: name(r.key, catalog),
        n: r.runs, x: ratio(r.uses, r.runs), ...runOutcome(opt, r.wins, r.floor, r.runs, ds), yn: r.runs,
        ...(opt === 'delta' ? splitOutcome(r.wins, r.runs, r.wins_unplayed, r.runs_unplayed) : {}),
      }));
    }
    const base = opt === 'dmg' ? baseDmg(ds) : baseTurns(ds);
    return (ds.s.item_fights ?? []).filter((r) => r.kind === fightKind).map((r) => {
      const y = ratio(opt === 'dmg' ? r.sum_dmg : r.sum_turns, r.fights);
      return {
        key: r.item, name: name(r.item, catalog), ...metaFields(catalog, r.item),
        fights: r.fights, uses: r.uses, n: r.fights, yn: r.fights, x: ratio(r.uses, r.fights), y, vs_all: y == null ? null : y - base,
      };
    });
  },
  chart: (rows, ds, opt) => !perFightOpt(opt)
    ? {
        type: 'quad',
        x: { label: `${noun} per run →`, format: decTick, base: pooled(rows, 'uses', 'runs') },
        y: opt === 'delta' ? deltaAxis(verb) : runAxis(opt, ds),
        corners: opt === 'delta' ? CORNERS.playDelta : opt === 'floor' ? CORNERS.floor : CORNERS.usage,
      }
    : {
        type: 'quad',
        x: { label: `${noun} per fight →`, format: decTick, base: pooled(rows, 'uses', 'fights') },
        y: {
          label: opt === 'dmg' ? '↑ Less damage taken per fight' : '↑ Fewer turns per fight', format: decTick,
          base: opt === 'dmg' ? baseDmg(ds) : baseTurns(ds), reverse: true,
        },
        corners: CORNERS[opt],
      },
  columns: (opt) => {
    const head = [nameCol({ cards: 'Card', relics: 'Relic', potions: 'Potion' }[catalog]), ...META_COLS[catalog]];
    if (opt === 'delta') {
      return [...head, col('runs', `Runs that ${verb} it`), col('uses', noun), col('x', `${noun} per run`, 'dec', { compare: true }),
        col('wp', `Win %, ${verb}`, 'pct'),
        col('runs_unplayed', `Runs not ${verb} in`, 'int', { title: `Runs that ended with it in the deck but never ${verb} it` }),
        col('ws', `Win %, not ${verb}`, 'pct'),
        col('delta_pts', 'Win Δ', 'pts', { compare: true, title: `Win rate of the runs that ${verb} it minus the runs that ended with it but never ${verb} it, in percentage points` })];
    }
    return !perFightOpt(opt)
      ? outcomeCols([...head, col('runs', `Runs that ${verb} it`), col('uses', noun),
          col('x', `${noun} per run`, 'dec', { compare: true }), col('y', 'Win %', 'pct'), vsAll()], opt)
      : [...head, col('fights', 'Fights'), col('uses', noun),
          col('x', `${noun} per fight`, 'dec', { compare: true }),
          col('y', opt === 'dmg' ? 'Damage taken per fight' : 'Turns per fight', 'dec', { compare: true }),
          col('vs_all', 'vs all fights', 'delta', { title: 'Minus the average over every fight' })];
  },
  callout: (r, ds, opt) => opt === 'delta'
    ? `${r.name} is ${verb} ${fmt.dec1(r.x)} times a run when it is ${verb}. Those runs win ${fmt.pct(r.wp)}, runs that ended with it but never ${verb} it ${fmt.pct(r.ws)} (${fmt.pts(r.delta_pts)} pts; ${fmt.int(r.runs)} ${verb}, ${fmt.int(r.runs_unplayed)} not).`
    : !perFightOpt(opt)
      ? `${r.name} is ${verb} ${fmt.dec1(r.x)} times a run, and ${outcomeSays(opt, r, ds, 'those runs')} (n=${r.n}).`
      : `${r.name} is ${verb} ${fmt.dec1(r.x)} times a fight, in fights where ${opt === 'dmg' ? `the player takes ${fmt.dec1(r.y)} damage` : `fights take ${fmt.dec1(r.y)} turns`} on average (${fmtChange('dec', r.vs_all)} vs all fights, n=${r.n}).`,
  note: (opt) => (opt === 'delta'
    ? `Runs that ${verb} it at least once, against runs that ended with it in the deck and never ${verb} it. A card ${verb} and then removed counts only on the ${verb} side.`
    : null),
});

const cardUsage = usageKind({
  catalog: 'cards', verb: 'played', noun: 'Plays', fightKind: 'card', splits: true,
  perRun: (ds) => (ds.s.card_plays ?? []).map((r) => ({
    key: r.card, runs: r.runs_played, wins: r.wins_played, floor: r.floor_played, uses: r.plays,
    runs_unplayed: Number(r.runs_unplayed ?? 0), wins_unplayed: Number(r.wins_unplayed ?? 0),
  })),
});
const siphonUsage = usageKind({
  label: 'Siphon usage', catalog: 'relics', verb: 'Siphoned', noun: 'Siphons', fightKind: 'slotted',
  perRun: (ds) => (ds.s.slotted_relics ?? []).map((r) => ({ key: r.relic, runs: r.runs_slotted, wins: r.wins_slotted, floor: r.floor_slotted, uses: r.siphons })),
});
const potionUsage = usageKind({
  catalog: 'potions', verb: 'used', noun: 'Uses', fightKind: 'potion',
  perRun: (ds) => (ds.s.potions ?? []).map((r) => ({ key: r.potion, runs: r.runs_used, wins: r.wins_used, floor: r.floor_used, uses: r.used })),
});

// ---------- Upgrades ----------

const upgradeKind = (label, catalog, kind) => ({
  id: 'upgrades', label, attrs: ITEM_ATTRS[catalog],
  second: against('win', 'floor'),
  rows(ds, opt) {
    const byItem = groupBy((ds.s.upgrades ?? []).filter((r) => r.kind === kind), (r) => r.item);
    const value = (r) => ratio(opt === 'floor' ? r.sum_floor : r.wins, r.runs);
    return [...byItem].map(([item, list]) => {
      const off = list.find((r) => !Number(r.upgraded)) ?? { runs: 0, wins: 0, sum_floor: 0 };
      const on = list.find((r) => Number(r.upgraded)) ?? { runs: 0, wins: 0, sum_floor: 0 };
      const a = value(off), b = value(on);
      return {
        key: item, name: name(item, catalog), ...metaFields(catalog, item),
        na: off.runs, nb: on.runs, a, b, n: off.runs + on.runs,
        diff: a != null && b != null ? (opt === 'floor' ? b - a : 100 * (b - a)) : null,
      };
    });
  },
  chart: (rows, ds, opt) => ({
    type: 'dumbbell', labels: ['Not upgraded', 'Upgraded'],
    x: opt === 'floor'
      ? { label: 'Floor reached →', format: decTick, base: baseFloor(ds) }
      : { label: 'Win rate →', format: pctTick, base: baseWin(ds), domain: [0, 1] },
    gapLabel: 'Upgraded minus not',
    gapFormat: opt === 'floor' ? (v) => fmtChange('dec1', v) : (v) => `${fmt.pts(v)} pts`,
  }),
  columns: (opt) => {
    const head = [nameCol(catalog === 'cards' ? 'Card' : 'Relic'), ...META_COLS[catalog]];
    return opt === 'floor'
      ? [...head, col('na', 'Runs, not upgraded'), col('a', 'Avg floor, not upgraded', 'dec1'),
          col('nb', 'Runs, upgraded'), col('b', 'Avg floor, upgraded', 'dec1'),
          col('diff', 'Upgraded minus not', 'delta1', { compare: true, title: 'Average floor reached when upgraded minus when not' })]
      : [...head, col('na', 'Runs, not upgraded'), col('a', 'Win %, not upgraded', 'pct'),
          col('nb', 'Runs, upgraded'), col('b', 'Win %, upgraded', 'pct'),
          col('diff', 'Upgraded minus not', 'pts', { compare: true, title: 'Win rate when upgraded minus win rate when not, in percentage points' })];
  },
  callout: (r, ds, opt) => opt === 'floor'
    ? `Runs with ${r.name} upgraded reach floor ${fmt.dec1(r.b)} on average, against ${fmt.dec1(r.a)} when it isn't (${fmtChange('dec1', r.diff)}, n=${r.n}).`
    : `Runs with ${r.name} upgraded win ${fmt.pct(r.b)} of the time, against ${fmt.pct(r.a)} when it isn't (${fmt.pts(r.diff)} pts, n=${r.n}).`,
});

// ---------- Rerolled away and into ----------

/** What Rerolls replaced (away) and what they turned things into (into), for cards or potions */
const rerolledKind = (what, catalog) => ({
  id: 'rerolls', label: 'Rerolled away and into', attrs: ITEM_ATTRS[catalog],
  rows(ds) {
    const out = new Map();
    const prefixes = what === 'Card' ? { reroll_from: 'away', reroll_into: 'into' } : { potion_reroll_from: 'away', potion_reroll_into: 'into' };
    for (const r of ds.s.mechanics ?? []) {
      const side = prefixes[r.prefix];
      if (!side) continue;
      const row = out.get(r.item) ?? { key: r.item, name: name(r.item, catalog), ...metaFields(catalog, r.item), away: 0, into: 0 };
      row[side] += Number(r.total);
      out.set(r.item, row);
    }
    return [...out.values()].map((r) => ({ ...r, away_n: r.away, into_n: r.into, net: r.into - r.away, value: r.away + r.into, n: r.away + r.into }))
      .sort((a, b) => b.value - a.value);
  },
  chart: () => ({
    type: 'grouped', horizontal: true, value: { label: 'Times →', format: intTick },
    series: [{ id: 'away', label: 'Rerolled away' }, { id: 'into', label: 'Rerolled into' }],
  }),
  columns: () => [nameCol(what), ...META_COLS[catalog],
    col('away', 'Rerolled away', 'int', { compare: true, title: `Times it was the ${what.toLowerCase()} a Reroll replaced` }),
    col('into', 'Rerolled into', 'int', { compare: true, title: 'Times a Reroll turned something into it (at random, or picked from a chosen Reroll)' }),
    col('net', 'Into minus away', 'deltaInt', { title: 'Positive: Rerolls brought it in more often than they took it away' })],
  callout: (r) => `${r.name} was Rerolled away ${fmt.int(r.away)} times and Rerolled into ${fmt.int(r.into)} times.`,
  note: () => `Rerolled away: the ${what.toLowerCase()} a Reroll replaced. Rerolled into: what the Reroll turned it into, at random or picked from a chosen Reroll. Every mode.`,
});

// ---------- Transfers between cards ----------

const TRANSFER_KINDS = { damage: 'Damage', block: 'Block', energy: 'Energy' };

const transferCardsKind = {
  id: 'transfers', label: 'Transfers', attrs: ['transfer', 'rarity', 'type', 'cost'],
  rows(ds) {
    const out = new Map();
    const splitItem = (item) => {
      const at = String(item).indexOf(':');
      return [TRANSFER_KINDS[item.slice(0, at)] ?? tidy(item.slice(0, at)), item.slice(at + 1)];
    };
    const cardRow = (item) => {
      const [transfer, card] = splitItem(item);
      const key = `${transfer}:${card}`;
      if (!out.has(key)) out.set(key, { key, name: name(card, 'cards'), ...metaFields('cards', card), transfer, gave: 0, received: 0, runs: 0, amount: null });
      return out.get(key);
    };
    const allyRow = (item) => {
      const [transfer, source] = splitItem(item);
      const key = `ally:${transfer}:${source}`;
      if (!out.has(key))
        out.set(key, { key, name: `Allies' cards, from ${sourceName(source)}`, rarity: null, type: null, cost: null, group: 'Other', ally: true, transfer, gave: 0, received: 0, runs: 0, amount: 0 });
      return out.get(key);
    };
    for (const r of ds.s.mechanics ?? []) {
      if (r.prefix === 'transfer_give') { const row = cardRow(r.item); row.gave = Number(r.total); row.runs = Math.max(row.runs, Number(r.runs)); }
      else if (r.prefix === 'transfer_recv') { const row = cardRow(r.item); row.received = Number(r.total); row.runs = Math.max(row.runs, Number(r.runs)); }
      else if (r.prefix === 'transfer_ally') { const row = allyRow(r.item); row.received = Number(r.total); row.runs = Number(r.runs); }
      else if (r.prefix === 'transfer_ally_amt') allyRow(r.item).amount = Number(r.total);
    }
    const rows = [...out.values()];
    // The chart adds up rows with the same name: a card in more than one kind of Transfer gets the kind in its name
    const names = new Map();
    for (const r of rows) names.set(r.name, (names.get(r.name) ?? 0) + 1);
    return rows.map((r) => ({
      ...r, name: names.get(r.name) > 1 && !r.ally ? `${r.name} (${r.transfer.toLowerCase()})` : r.name,
      net: r.received - r.gave, gave_n: r.gave, received_n: r.received, value: r.gave + r.received, n: r.gave + r.received,
    })).sort((a, b) => b.value - a.value);
  },
  chart: () => ({
    type: 'grouped', horizontal: true, value: { label: 'Times →', format: intTick },
    series: [{ id: 'gave', label: 'Gave' }, { id: 'received', label: 'Received' }],
  }),
  columns: () => [nameCol('Card'), col('transfer', 'Transfers', 'text'), ...META_COLS.cards.slice(0, 3), col('runs', 'Runs'),
    col('gave', 'Gave', 'int', { compare: true, title: 'Transfers it gave its value in' }),
    col('received', 'Received', 'int', { compare: true, title: 'Transfers it received' }),
    col('net', 'Received minus gave', 'deltaInt', { title: 'Positive: a payoff that collects Transfers. Negative: an enabler that hands its value out' }),
    col('amount', "Amount to allies' cards", 'int', { title: "Only for the Allies' cards rows: the amount another player's cards received" })],
  callout: (r) => (r.ally
    ? `${r.name}: ${fmt.int(r.received)} of another player's cards received ${r.transfer.toLowerCase()} Transfers, ${fmt.int(r.amount)} in all.`
    : !r.received ? `${r.name} gave its ${r.transfer.toLowerCase()} in ${fmt.int(r.gave)} Transfers and never received any.`
    : !r.gave ? `${r.name} received ${r.transfer.toLowerCase()} in ${fmt.int(r.received)} Transfers and never gave any.`
    : `${r.name} gave its ${r.transfer.toLowerCase()} in ${fmt.int(r.gave)} Transfers and received ${r.transfer.toLowerCase()} in ${fmt.int(r.received)}.`),
  note: () => "Gave: Transfers the card's value was taken from. Received: Transfers it got value from, one per receiving card. Allies' cards rows are another player's cards receiving this player's Transfers (multiplayer only), by what made the Transfer. Every mode.",
};

// ---------- Sources (shared by Mechanics and Relics) ----------

/** A source id as the mod writes it: a slotted relic is "<relic>:slotted" */
const sourceName = (id) => (id === 'turn_start' ? 'Turn start'
  : String(id).endsWith(':slotted') ? `${name(id.slice(0, -8), 'relics')} (slotted)` : name(id));
const SOURCE_KINDS = [['cards', 'Card'], ['relics', 'Relic'], ['potions', 'Potion'], ['powers', 'Power']];
const sourceKind = (id) => (String(id).endsWith(':slotted') ? 'Slotted relic'
  : SOURCE_KINDS.find(([k]) => meta(k, id).name)?.[1] ?? 'Other');

/** Extra times a Siphon fired its relic, by what added them (Source) or by the relic that fired them */
const extraTriggersKind = (by) => ({
  id: 'triggers', label: 'Extra Siphon triggers', attrs: by === 'Source' ? ['what'] : ITEM_ATTRS.relics,
  rows: (ds) => (ds.s.mechanics ?? []).filter((r) => r.prefix === (by === 'Source' ? 'siphon_extra' : 'siphon_extra_relic')).map((r) => (by === 'Source'
    ? { key: r.item, name: r.item === 'doubled' ? 'Doubled (Overclock)' : sourceName(r.item), what: r.item === 'doubled' ? 'Other' : sourceKind(r.item), runs: r.runs, value: Number(r.total), n: Number(r.total) }
    : { key: r.item, name: name(r.item, 'relics'), ...metaFields('relics', r.item), runs: r.runs, value: Number(r.total), n: Number(r.total) }))
    .sort((a, b) => b.value - a.value),
  chart: () => ({ type: 'bars', horizontal: true, value: { label: 'Extra triggers →', format: intTick } }),
  columns: () => [nameCol(by === 'Source' ? 'Source' : 'Relic'), ...(by === 'Source' ? [col('what', 'Kind', 'text')] : META_COLS.relics),
    col('runs', 'Runs'), col('value', 'Extra triggers', 'int', { compare: true })],
  callout: (r) => by === 'Source'
    ? `${r.name} made Siphons fire ${fmt.int(r.value)} extra times over ${fmt.int(r.runs)} runs.`
    : `${r.name} fired ${fmt.int(r.value)} extra times from extra Siphon triggers over ${fmt.int(r.runs)} runs.`,
  note: () => (by === 'Source'
    ? 'Extra times a Siphon fired its relic\'s effect beyond once: a doubled relic (Rusted Workbench\'s Overclock), Déjà Vu, and the like. Relics › Extra Siphon triggers shows the relics that fired them. Every mode.'
    : 'Extra times a Siphon fired this slotted relic\'s effect beyond once. Mechanics › Siphons › Extra triggers shows what added them. Every mode.'),
});

// ---------- Runs & fights ----------

const STANDARD = ['Standard', 'Daily'];
const groupLabel = {
  asc: (r) => [`A${r.ascension}`, Number(r.ascension)],
  mode: (r) => [r.game_mode, 0],
  players: (r) => [`${r.num_players} ${Number(r.num_players) === 1 ? 'player' : 'players'}`, Number(r.num_players)],
};

const winRateKind = {
  id: 'winrate', label: 'Win rate', rowsLabel: 'Groups', attrs: [],
  second: { label: 'By', options: [{ id: 'asc', label: 'Ascension' }, { id: 'mode', label: 'Mode' }, { id: 'players', label: 'Party size' }] },
  rows(ds, opt) {
    const source = (ds.s.overview ?? []).filter((r) => opt === 'mode' || STANDARD.includes(r.game_mode));
    const groups = groupBy(source, (r) => groupLabel[opt](r)[0]);
    return [...groups].map(([label, list]) => ({
      key: label, name: label, order: groupLabel[opt](list[0])[1],
      runs: sum(list, 'runs'), wins: sum(list, 'wins'), n: sum(list, 'runs'),
      value: ratio(sum(list, 'wins'), sum(list, 'runs')), abandon: ratio(sum(list, 'abandoned'), sum(list, 'runs')),
      floor: ratio(sum(list, 'sum_floor'), sum(list, 'runs')),
    })).sort((a, b) => a.order - b.order || a.name.localeCompare(b.name));
  },
  chart: (rows, ds, opt) => ({
    type: 'bars', value: { label: '↑ Win rate', format: pctTick }, category: { label: { asc: 'Ascension', mode: 'Mode', players: 'Party size' }[opt] },
    base: opt === 'mode' ? null : baseWin(ds),
  }),
  columns: (opt) => [nameCol({ asc: 'Ascension', mode: 'Mode', players: 'Party size' }[opt]), col('runs', 'Runs'), col('wins', 'Wins'),
    col('value', 'Win %', 'pct', { compare: true }), col('abandon', 'Abandoned %', 'pct'), col('floor', 'Avg floor reached', 'dec1', { compare: true })],
  callout: (r) => `${r.name}: ${fmt.pct(r.value)} of runs won, reaching floor ${fmt.dec1(r.floor)} on average (n=${r.n}).`,
  note: (opt) => (opt === 'mode' ? null : 'Standard and Daily runs only.'),
};

const survivalKind = {
  id: 'survival', label: 'Survival', rowsLabel: 'Groups', attrs: [],
  second: { label: 'By', options: [{ id: 'mode', label: 'Mode' }, { id: 'asc', label: 'Ascension' }] },
  rows(ds, opt) {
    const source = (ds.s.run_ends ?? []).filter((r) => opt === 'mode' || STANDARD.includes(r.game_mode));
    const groups = groupBy(source, (r) => groupLabel[opt](r)[0]);
    return [...groups].map(([label, list]) => {
      const runs = sum(list, 'runs');
      const floors = list.flatMap((r) => Array(Number(r.runs)).fill(Number(r.floor))).sort((a, b) => a - b);
      const top = floors.at(-1) ?? 0;
      const curve = [];
      for (let f = 1; f <= top; f++) curve.push({ x: f, y: floors.filter((v) => v >= f).length / runs });
      return {
        key: label, name: label, order: groupLabel[opt](list[0])[1], runs, n: runs,
        wins: sum(list.filter((r) => Number(r.victory)), 'runs'),
        value: ratio(sum(list.filter((r) => Number(r.victory)), 'runs'), runs),
        floor: floors.reduce((s, v) => s + v, 0) / runs, median: floors[Math.floor((floors.length - 1) / 2)], curve,
      };
    }).sort((a, b) => a.order - b.order || a.name.localeCompare(b.name));
  },
  chart: () => ({ type: 'lines', x: { label: 'Floor →' }, y: { label: '↑ Runs still alive', format: pctTick } }),
  columns: (opt) => [nameCol(opt === 'mode' ? 'Mode' : 'Ascension'), col('runs', 'Runs'), col('wins', 'Wins'),
    col('value', 'Win %', 'pct', { compare: true }), col('floor', 'Avg floor reached', 'dec1', { compare: true }), col('median', 'Median floor')],
  callout: (r) => `${r.name}: half of runs reach floor ${r.median}, and ${fmt.pct(r.value)} win (n=${r.n}).`,
  note: (opt) => (opt === 'mode' ? null : 'Standard and Daily runs only.'),
};

/** Losses and abandons side by side, by act, floor or the encounter (or room) the run ended in */
const runEndsKind = {
  id: 'ends', label: 'Run ends', rowsLabel: 'Places', attrs: ['mode'],
  second: { label: 'By', options: [{ id: 'act', label: 'Act' }, { id: 'floor', label: 'Floor' }, { id: 'encounter', label: 'Encounter' }] },
  title: (opt) => `Losses and abandons by ${opt.label.toLowerCase()}`,
  rows(ds, opt) {
    const keyOf = (r, room) => ({ act: `Act ${r.act}`, floor: `Floor ${r.floor}`, encounter: name(r[room] ?? '–') }[opt]);
    const orderOf = (r) => (opt === 'floor' ? Number(r.floor) : opt === 'act' ? Number(r.act) : 0);
    const out = new Map();
    const add = (r, room, field) => {
      const label = keyOf(r, room);
      const key = `${r.game_mode}|${label}`;
      const row = out.get(key) ?? { key, name: label, mode: r.game_mode, order: orderOf(r), losses: 0, abandons: 0 };
      row[field] += Number(r.runs ?? 0);
      out.set(key, row);
    };
    for (const r of ds.s.run_ends ?? []) {
      if (Number(r.abandoned)) add(r, 'last_room', 'abandons');
      else if (!Number(r.victory)) add(r, 'killed_by', 'losses');
    }
    const totalLosses = sum([...out.values()], 'losses'), totalAbandons = sum([...out.values()], 'abandons');
    return [...out.values()].map((r) => ({
      ...r, losses_n: r.losses, abandons_n: r.abandons, value: r.losses + r.abandons, n: r.losses + r.abandons,
      loss_share: ratio(r.losses, totalLosses), abandon_share: ratio(r.abandons, totalAbandons),
    })).sort((a, b) => a.order - b.order || b.value - a.value);
  },
  chart: (rows, ds, opt) => ({
    type: 'grouped', horizontal: opt === 'encounter',
    series: [{ id: 'losses', label: 'Losses' }, { id: 'abandons', label: 'Abandons' }],
    value: { label: opt === 'encounter' ? 'Runs →' : '↑ Runs', format: intTick }, category: { label: null },
  }),
  columns: (opt) => [nameCol({ act: 'Act', floor: 'Floor', encounter: 'Encounter or room' }[opt]), col('mode', 'Mode', 'text'),
    col('losses', 'Losses', 'int', { compare: true }), col('loss_share', '% of losses', 'pct'),
    col('abandons', 'Abandons', 'int', { compare: true }), col('abandon_share', '% of abandons', 'pct')],
  callout: (r) => `${r.name}: ${fmt.int(r.losses)} ${r.losses === 1 ? 'loss' : 'losses'} and ${fmt.int(r.abandons)} ${r.abandons === 1 ? 'abandon' : 'abandons'} (${r.mode}).`,
  note: (opt) => (opt === 'encounter' ? 'Losses name the encounter that killed the party; abandons name the room the run was left in.' : null),
};

const ROOMS = ['Monster', 'Elite', 'Boss'];

const encountersKind = {
  id: 'encounters', label: 'Encounters', attrs: ['room', 'act'],
  second: { label: 'Against', options: [AGAINST.dmg, AGAINST.turns, { id: 'losses', label: 'Losses per fight' }] },
  rows(ds, opt) {
    const groups = groupBy((ds.s.encounters ?? []).filter((r) => ROOMS.includes(r.room_type)), (r) => r.encounter);
    return [...groups].map(([enc, list]) => {
      const fights = sum(list, 'fights');
      const r = {
        key: enc, name: name(enc, 'encounters'), room: list[0].room_type, act: String(list[0].act), fights, n: fights,
        dmg: ratio(sum(list, 'sum_dmg'), fights), turns: ratio(sum(list, 'sum_turns'), fights),
        losses: sum(list, 'losses'), loss_rate: ratio(sum(list, 'losses'), fights),
      };
      r.value = { dmg: r.dmg, turns: r.turns, losses: r.loss_rate }[opt];
      return r;
    }).sort((a, b) => b.value - a.value);
  },
  chart: (rows, ds, opt) => ({
    type: 'bars', horizontal: true,
    value: { label: { dmg: 'Damage taken per fight →', turns: 'Turns per fight →', losses: 'Fights that ended the run →' }[opt], format: opt === 'losses' ? pctTick : decTick },
    base: opt === 'dmg' ? baseDmg(ds) : opt === 'turns' ? baseTurns(ds) : null,
    colorBy: { field: 'room', values: ROOMS, label: 'Room' },
  }),
  columns: () => [nameCol('Encounter'), col('room', 'Room', 'text'), col('act', 'Act', 'text'), col('fights', 'Fights'),
    col('dmg', 'Damage taken per fight', 'dec', { compare: true }), col('turns', 'Turns per fight', 'dec', { compare: true }),
    col('losses', 'Losses'), col('loss_rate', 'Loss rate', 'pct', { compare: true, title: 'Fights against it that ended a lost run' })],
  callout: (r, ds, opt) => opt === 'losses'
    ? `${r.name} (${r.room.toLowerCase()}) ended ${fmt.pct(r.loss_rate)} of the runs that fought it (n=${r.n}).`
    : `In ${r.name} (${r.room.toLowerCase()}), the player takes ${fmt.dec1(r.dmg)} damage over ${fmt.dec1(r.turns)} turns per fight (n=${r.n}).`,
  note: () => 'Standard and Daily runs, like the dashed baselines.',
};

// ---------- Mechanics: counts in one fight ----------

/**
 * How a histogram's values are grouped: each value on its own up to 20, otherwise 0 on its own, ranges of a round
 * width up to where 95% of fights fall, and one open bucket for the rest. list: [{ value, fights }] (all directions)
 */
function bucketer(list) {
  const max = Math.max(0, ...list.map((r) => Number(r.value)));
  if (max <= 20) return (v) => ({ name: String(v), order: v });
  const total = sum(list, 'fights');
  let seen = 0, cap = max;
  for (const r of [...list].sort((a, b) => a.value - b.value)) {
    seen += Number(r.fights);
    if (seen >= 0.95 * total) { cap = Number(r.value); break; }
  }
  const step = [1, 2, 5, 10, 20, 25, 50, 100, 200, 500].find((s) => cap / s <= 10) ?? 1000;
  const last = Math.max(1, Math.ceil(cap / step));
  return (v) => {
    if (v === 0) return { name: '0', order: 0 };
    const i = Math.ceil(v / step);
    if (i > last) return { name: `${last * step + 1}+`, order: last + 1 };
    return { name: `${(i - 1) * step + 1}–${i * step}`, order: i };
  };
}

/** Share of fights by value of one or more fight_counts measures, every act added up. series: [[id, measure, change label]] */
function histogramRows(ds, series) {
  const all = ds.s.fight_counts ?? [];
  const bucket = bucketer(all.filter((r) => series.some(([, m]) => m === r.measure)));
  return series.flatMap(([id, measure, change]) => {
    const list = all.filter((r) => r.measure === measure);
    const total = sum(list, 'fights');
    const out = new Map();
    for (const r of list) {
      const b = bucket(Number(r.value));
      const row = out.get(b.name) ?? { key: `${id}:${b.name}`, name: b.name, order: b.order, fights: 0, change };
      row.fights += Number(r.fights);
      out.set(b.name, row);
    }
    return [...out.values()].map((r) => ({ ...r, n: r.fights, value: ratio(r.fights, total), [id]: ratio(r.fights, total), [`${id}_n`]: r.fights }));
  }).sort((a, b) => a.order - b.order);
}

/** Each act's fights, total (value times fights) and most in one fight, for one fight_counts measure */
const actTotals = (ds, measure) => {
  const out = new Map();
  for (const r of ds.s.fight_counts ?? []) {
    if (r.measure !== measure) continue;
    const act = Number(r.act), value = Number(r.value), fights = Number(r.fights);
    const t = out.get(act) ?? { act, fights: 0, total: 0, max: 0 };
    t.fights += fights;
    t.total += value * fights;
    if (fights > 0) t.max = Math.max(t.max, value);
    out.set(act, t);
  }
  return [...out.values()].sort((a, b) => a.act - b.act);
};

/** Per fight in each act: a measure's average, its most in one fight, and optionally an amount measure's average */
const perAct = (measure, { amount, max } = {}) => (ds) => {
  const amounts = amount ? new Map(actTotals(ds, amount).map((t) => [t.act, t.total])) : null;
  return actTotals(ds, measure).map((t) => ({
    key: String(t.act), name: `Act ${t.act}`, order: t.act, fights: t.fights, n: t.fights, value: ratio(t.total, t.fights),
    max: max ? t.max : null, amount: amounts ? ratio(amounts.get(t.act), t.fights) : null,
  }));
};

const cooldownPerAct = (ds) => [['reduce', 'Reduce', 'cuts', 'cut_amt'], ['increase', 'Increase', 'raises', 'raise_amt']].flatMap(([id, change, measure, amt]) => {
  const amounts = new Map(actTotals(ds, amt).map((t) => [t.act, t.total]));
  return actTotals(ds, measure).map((t) => {
    const value = ratio(t.total, t.fights);
    return { key: `${id}:${t.act}`, name: `Act ${t.act}`, order: t.act, change, fights: t.fights, n: t.fights, value, [id]: value, amount: ratio(amounts.get(t.act), t.fights) };
  });
});

const COOLDOWN_SERIES = [{ id: 'reduce', label: 'Reduce' }, { id: 'increase', label: 'Increase' }];

/** Counts of a mechanic. Options: count, amount (histograms of one fight), act (per fight in each act), reach */
const mechanicKind = ({ id, label, noun, countRows, amountRows, actRows, reachRows, grouped, attrs = [] }) => ({
  id, label, attrs,
  rows: (ds, opt) => ({ count: countRows, amount: amountRows, act: actRows, reach: reachRows }[opt])(ds),
  chart: (rows, ds, opt) => {
    if (opt === 'reach')
      return { type: 'bars', value: { label: `↑ Share of ${noun}`, format: pctTick }, category: { label: 'Cards reached' } };
    const value = opt === 'act'
      ? { label: `↑ ${noun} per fight`, format: decTick }
      : { label: '↑ Share of fights', format: pctTick };
    const category = { label: opt === 'count' ? `${noun} in one fight` : opt === 'amount' ? `Amount in one fight` : 'Act' };
    return grouped ? { type: 'grouped', series: COOLDOWN_SERIES, value, category } : { type: 'bars', value, category };
  },
  columns: (opt) => opt === 'reach'
    ? [nameCol('Cards reached'), col('count', noun), col('value', `Share of ${noun}`, 'pct', { compare: true })]
    : opt === 'act'
    ? [nameCol('Act'), ...(grouped ? [col('change', 'Change', 'text')] : []), col('fights', 'Fights'),
        col('value', `${noun} per fight`, 'dec', { compare: true }),
        ...(id === 'siphons' || id === 'rerolls' ? [col('max', 'Most in one fight')] : []),
        ...(id === 'transfers' || grouped ? [col('amount', 'Amount per fight', 'dec', { compare: true })] : [])]
    : [nameCol(opt === 'count' ? `${noun} in one fight` : 'Amount in one fight'), ...(grouped ? [col('change', 'Change', 'text')] : []),
        col('fights', 'Fights'), col('value', 'Share of fights', 'pct', { compare: true })],
  callout: (r, ds, opt) => {
    if (opt === 'reach') return `${fmt.pct(r.value)} of ${noun} reached ${r.name} ${r.name === '1' ? 'card' : 'cards'} (n=${r.n}).`;
    const what = grouped ? `Cooldown ${r.change === 'Reduce' ? 'reductions' : 'increases'}` : noun;
    const one = r.name === '1' ? what.replace(/s$/, '') : what;
    if (opt === 'act') {
      const amount = r.amount == null ? '' : grouped ? `, ${fmt.dec1(r.amount)} turns ${r.change === 'Reduce' ? 'removed' : 'added'}` : `, ${fmt.dec1(r.amount)} moved`;
      return `${r.name}: ${fmt.dec1(r.value)} ${what} per fight${amount} (n=${r.n}).`;
    }
    if (opt === 'amount') return `${fmt.pct(r.value)} of fights ${grouped ? `had ${r.name} turns of Cooldown ${r.change === 'Reduce' ? 'removed' : 'added'}` : `moved ${r.name} in Transfers`} (n=${r.n}).`;
    return `${fmt.pct(r.value)} of fights had ${r.name} ${one} (n=${r.n}).`;
  },
  note: (opt) => (opt === 'reach' ? 'Every mode.' : 'Over every fight in Standard and Daily runs; fights with none count as 0.'),
});

/** Transfers by how many cards each reached (transfer_fanout), the last value meaning that many or more */
const fanOutRows = (ds) => {
  const list = (ds.s.mechanics ?? []).filter((r) => r.prefix === 'transfer_fanout');
  const total = sum(list, 'total');
  return list.map((r) => {
    const n = Number(r.item);
    return { key: String(r.item), name: n >= MAX_FAN_OUT ? `${MAX_FAN_OUT}+` : String(n), order: n, count: Number(r.total), n: Number(r.total), value: ratio(r.total, total) };
  }).sort((a, b) => a.order - b.order);
};
/** ModAnalytics.MaxFanOut in the mod */
const MAX_FAN_OUT = 10;

const SIPHON_COUNTS = mechanicKind({
  id: 'siphons', label: 'Siphons', noun: 'Siphons',
  countRows: (ds) => histogramRows(ds, [['value', 'siphons']]), actRows: perAct('siphons', { max: true }),
});
const REROLL_COUNTS = mechanicKind({
  id: 'rerolls', label: 'Rerolls', noun: 'Rerolls',
  countRows: (ds) => histogramRows(ds, [['value', 'rerolls']]), actRows: perAct('rerolls', { max: true }),
});
const TRANSFER_COUNTS = mechanicKind({
  id: 'transfers', label: 'Transfers', noun: 'Transfers',
  countRows: (ds) => histogramRows(ds, [['value', 'transfers']]), amountRows: (ds) => histogramRows(ds, [['value', 'transferred']]),
  actRows: perAct('transfers', { amount: 'transferred' }), reachRows: fanOutRows,
});
const COOLDOWN_COUNTS = mechanicKind({
  id: 'cooldown', label: 'Cooldown', noun: 'Changes', grouped: true, attrs: ['change'],
  countRows: (ds) => histogramRows(ds, [['reduce', 'cuts', 'Reduce'], ['increase', 'raises', 'Increase']]),
  amountRows: (ds) => histogramRows(ds, [['reduce', 'cut_amt', 'Reduce'], ['increase', 'raise_amt', 'Increase']]),
  actRows: cooldownPerAct,
});

// ---------- Mechanics: sources ----------

/**
 * "cut_current:POTION_BELT" -> { change: 'Reduce', which: 'Current', source: 'POTION_BELT' }. "cut_siphon" is a power or
 * relic changing the Cooldown a Siphon resets to (Grease Can, Relic Circle).
 */
const splitCooldown = (item) => {
  const at = String(item).indexOf(':');
  const label = at < 0 ? String(item) : item.slice(0, at);
  return {
    change: label.startsWith('raise') ? 'Increase' : 'Reduce',
    which: label.endsWith('max') ? 'Max' : label.endsWith('siphon') ? 'On Siphon' : 'Current',
    source: at < 0 ? '' : item.slice(at + 1),
  };
};

/** Siphons or Cooldown reductions done and wasted (no slotted relic could take them), per source */
const wastedKind = (mechanic) => ({
  id: 'wasted', label: 'Wasted', attrs: ['what'],
  rows(ds) {
    const out = new Map();
    const add = (item, field, n, runs) => {
      const row = out.get(item) ?? { key: item, name: sourceName(item), what: sourceKind(item), done: 0, wasted: 0, runs: 0 };
      row[field] += Number(n);
      if (field === 'wasted') row.runs = Math.max(row.runs, Number(runs));
      out.set(item, row);
    };
    for (const r of ds.s.mechanics ?? []) {
      if (mechanic === 'Siphon') {
        if (r.prefix === 'siphon_src') add(r.item, 'done', r.total, r.runs);
        else if (r.prefix === 'siphon_fizzle') add(r.item, 'wasted', r.total, r.runs);
      } else if (r.prefix === 'cooldown_src' && String(r.item).startsWith('cut_') && !String(r.item).startsWith('cut_siphon:')) {
        // A Cooldown source's reductions: one count per relic changed, against the times it found nothing to reduce
        add(splitCooldown(r.item).source, 'done', r.total, r.runs);
      } else if (r.prefix === 'cooldown_fizzle') add(r.item, 'wasted', r.total, r.runs);
    }
    return [...out.values()].filter((r) => r.wasted > 0)
      .map((r) => ({ ...r, n: r.done + r.wasted, value: ratio(r.wasted, r.done + r.wasted) }))
      .sort((a, b) => b.wasted - a.wasted);
  },
  chart: () => ({ type: 'bars', horizontal: true, value: { label: 'Share wasted →', format: pctTick } }),
  columns: () => [nameCol('Source'), col('what', 'Kind', 'text'),
    col('done', 'Done', 'int', { title: mechanic === 'Siphon' ? 'Siphons done' : 'Slotted relics whose Cooldown it reduced' }),
    col('wasted', 'Wasted', 'int', { compare: true, title: mechanic === 'Siphon' ? 'Siphons that found no ready slotted relic' : 'Cooldown reductions that found no slotted relic to reduce' }),
    col('value', 'Share wasted', 'pct', { compare: true }), col('runs', 'Runs wasted in')],
  callout: (r) => `${r.name}: ${fmt.pct(r.value)} of its ${mechanic === 'Siphon' ? 'Siphons' : 'Cooldown reductions'} found no slotted relic to act on (${fmt.int(r.wasted)} of ${fmt.int(r.n)}).`,
  note: () => (mechanic === 'Siphon'
    ? 'Wasted: a Siphon with no ready slotted relic. Only sources that wasted at least once are listed. Every mode.'
    : 'Wasted: a Cooldown reduction with no slotted relic it could reduce. "Done" counts each relic a reduction touched. Only sources that wasted at least once are listed. Every mode.'),
});

const siphonSourcesKind = {
  id: 'sources', label: 'Sources', attrs: [],
  rows: (ds) => (ds.s.mechanics ?? []).filter((r) => r.prefix === 'siphon_src')
    .map((r) => ({ key: r.item, name: name(r.item), runs: r.runs, value: r.total, n: r.total })).sort((a, b) => b.value - a.value),
  chart: () => ({ type: 'bars', horizontal: true, value: { label: 'Siphons →', format: intTick } }),
  columns: () => [nameCol('Source'), col('runs', 'Runs'), col('value', 'Siphons', 'int', { compare: true })],
  callout: (r) => `${r.name} caused ${fmt.int(r.value)} Siphons over ${fmt.int(r.runs)} runs.`,
  note: () => 'Every mode.',
};

const siphonPicksKind = {
  id: 'picks', label: 'Pick method', attrs: [],
  rows(ds) {
    const labels = { chosen: 'Player chose', auto: 'Only ready relic', random: 'Random', all: 'Siphon ALL', direct: 'Set relic (Tool Belt)' };
    const list = (ds.s.mechanics ?? []).filter((r) => r.prefix === 'siphon_pick');
    const total = sum(list, 'total');
    return list.map((r) => ({ key: r.item, name: labels[r.item] ?? tidy(r.item), runs: r.runs, count: Number(r.total), n: Number(r.total), value: ratio(r.total, total) }))
      .sort((a, b) => b.value - a.value);
  },
  chart: () => ({ type: 'bars', horizontal: true, value: { label: 'Share of Siphons →', format: pctTick } }),
  columns: () => [nameCol('Pick'), col('runs', 'Runs'), col('count', 'Siphons', 'int'), col('value', 'Share of Siphons', 'pct', { compare: true })],
  callout: (r) => `${fmt.pct(r.value)} of Siphons: ${r.name.toLowerCase()} (n=${r.n}).`,
  note: () => 'How each Siphon picked its slotted relic. Only ready relic: the one relic that could be Siphoned, taken without asking. Once the player has been asked in a chain of picks, later picks always ask. Every mode.',
};

const cooldownSourcesKind = {
  id: 'sources', label: 'Sources', attrs: ['change'],
  rows: (ds) => (ds.s.mechanics ?? []).filter((r) => r.prefix === 'cooldown_src').map((r) => {
    const c = splitCooldown(r.item);
    return { key: r.item, name: name(c.source), change: c.change, which: c.which, runs: r.runs, value: r.total, n: r.total };
  }).sort((a, b) => b.value - a.value),
  chart: () => ({ type: 'bars', horizontal: true, value: { label: 'Cooldown changes →', format: intTick }, colorBy: { field: 'change', values: ['Reduce', 'Increase'], label: 'Change' } }),
  columns: () => [nameCol('Source'), col('change', 'Change', 'text'), col('which', 'Cooldown', 'text', { title: 'Current: the Cooldown now. Max: the Cooldown it resets to. On Siphon: the Cooldown one Siphon reset to' }),
    col('runs', 'Runs'), col('value', 'Times', 'int', { compare: true })],
  callout: (r) => r.which === 'On Siphon'
    ? `${r.name}: ${r.change === 'Reduce' ? 'lowered' : 'raised'} the Cooldown a Siphon reset to ${fmt.int(r.value)} times over ${fmt.int(r.runs)} runs.`
    : `${r.name}: ${r.change === 'Reduce' ? 'reduced' : 'increased'} a ${r.which.toLowerCase()} Cooldown ${fmt.int(r.value)} times over ${fmt.int(r.runs)} runs.`,
  note: () => 'Each change counts once per relic it touched. Every mode.',
};

const transferSourcesKind = {
  id: 'sources', label: 'Sources', attrs: ['transfer', 'what'],
  rows(ds) {
    const out = new Map();
    const row = (item) => {
      const at = String(item).indexOf(':');
      const kind = TRANSFER_KINDS[item.slice(0, at)] ?? tidy(item.slice(0, at));
      const source = item.slice(at + 1);
      const key = `${kind}:${source}`;
      if (!out.has(key)) out.set(key, { key, name: sourceName(source), transfer: kind, what: sourceKind(source), runs: 0, transfers: 0, amount: 0, bonus: 0 });
      return out.get(key);
    };
    for (const r of ds.s.mechanics ?? []) {
      if (r.prefix === 'transfer_src') Object.assign(row(r.item), { runs: Number(r.runs), transfers: Number(r.total) });
      else if (r.prefix === 'transfer_src_amt') row(r.item).amount = Number(r.total);
      else if (r.prefix === 'transfer_bonus') row(r.item).bonus = Number(r.total);
    }
    return [...out.values()].map((r) => ({ ...r, value: r.transfers, n: r.transfers || r.bonus, per: ratio(r.amount, r.transfers) }))
      .sort((a, b) => b.value - a.value || b.bonus - a.bonus);
  },
  chart: () => ({ type: 'bars', horizontal: true, value: { label: 'Transfers →', format: intTick }, colorBy: { field: 'transfer', values: ['Damage', 'Block', 'Energy'], label: 'Transfers' } }),
  columns: () => [nameCol('Source'), col('transfer', 'Transfers', 'text'), col('what', 'Kind', 'text'), col('runs', 'Runs'),
    col('value', 'Transfers made', 'int', { compare: true }), col('amount', 'Amount moved', 'int', { title: 'Every receiving card\'s share added up' }),
    col('per', 'Per Transfer', 'dec1'), col('bonus', 'Bonus added', 'int', { compare: true, title: 'Extra amount it added to Transfers, every receiving card\'s share added up (Overcharge, Counterweight)' })],
  callout: (r) => r.transfers
    ? `${r.name} made ${fmt.int(r.transfers)} ${r.transfer.toLowerCase()} Transfers, moving ${fmt.dec1(r.per)} on average.`
    : `${r.name} added ${fmt.int(r.bonus)} ${r.transfer.toLowerCase()} to other Transfers.`,
  note: () => 'A source either makes Transfers (the card, power or relic doing it) or adds a bonus to them (Bonus added), or both. Cards › Transfers shows the cards that gave and received. Every mode.',
};

const rerollCausesKind = {
  id: 'causes', label: 'Causes', attrs: ['counter', 'what'],
  rows(ds) {
    const counters = { reroll_src: 'Card Rerolls', potion_reroll_src: 'Potion Rerolls', reroll_opt_src: 'Changed option count', reroll_ally: "Rerolls of an ally's card" };
    return (ds.s.mechanics ?? []).filter((r) => counters[r.prefix]).map((r) => ({
      key: `${r.prefix}:${r.item}`, name: sourceName(r.item), counter: counters[r.prefix], what: sourceKind(r.item),
      runs: r.runs, value: Number(r.total), n: Number(r.total),
    })).sort((a, b) => b.value - a.value);
  },
  chart: () => ({ type: 'bars', horizontal: true, value: { label: 'Times →', format: intTick }, colorBy: { field: 'counter', values: ['Card Rerolls', 'Potion Rerolls', 'Changed option count', "Rerolls of an ally's card"], label: 'Counter' } }),
  columns: () => [nameCol('Source'), col('counter', 'Counter', 'text'), col('what', 'Kind', 'text'), col('runs', 'Runs'), col('value', 'Times', 'int', { compare: true })],
  callout: (r) => ({
    'Card Rerolls': `${r.name} caused ${fmt.int(r.value)} card Rerolls`,
    'Potion Rerolls': `${r.name} caused ${fmt.int(r.value)} potion Rerolls`,
    'Changed option count': `${r.name} changed how many options ${fmt.int(r.value)} chosen Rerolls showed`,
  }[r.counter] ?? `${r.name} Rerolled an ally's card ${fmt.int(r.value)} times`) + ` over ${fmt.int(r.runs)} runs.`,
  note: () => "Changed option count: chosen Rerolls whose number of options it changed (Loaded Dice, Trick Card, Gardening Gloves). Rerolls of an ally's card are counted for the player who caused them. Cards and Potions › Rerolled away and into show what they hit. Every mode.",
};

const relicUpgradeSourcesKind = {
  id: 'sources', label: 'Sources', attrs: ['upgraded'],
  rows(ds) {
    const counters = { relic_upgrade_src: 'Relic', slot_upgrade_src: 'Slotted relic' };
    return (ds.s.mechanics ?? []).filter((r) => counters[r.prefix]).map((r) => ({
      key: `${r.prefix}:${r.item}`, name: r.item === 'merchant' ? 'Merchant' : r.item === 'unknown' ? 'Unknown' : name(r.item),
      upgraded: counters[r.prefix], runs: r.runs, value: Number(r.total), n: Number(r.total),
    })).sort((a, b) => b.value - a.value);
  },
  chart: () => ({ type: 'bars', horizontal: true, value: { label: 'Upgrades →', format: intTick }, colorBy: { field: 'upgraded', values: ['Relic', 'Slotted relic'], label: 'Upgraded' } }),
  columns: () => [nameCol('Source'), col('upgraded', 'Upgraded', 'text'), col('runs', 'Runs'), col('value', 'Upgrades', 'int', { compare: true })],
  callout: (r) => `${r.name} gave ${fmt.int(r.value)} ${r.upgraded.toLowerCase()} upgrades over ${fmt.int(r.runs)} runs.`,
  note: () => "Upgrades bought at the Merchant, or given by a relic or event. Relic Fence's trade carries the old relic's level over, and counts as upgrades from Relic Fence. Every mode.",
};

/**
 * A kind whose views (its By select) are other kinds, each shown with one of its own options.
 * views: [{ id, label, kind, opt, rowsLabel }]
 */
const viewsKind = ({ id, label, views }) => {
  const view = (opt) => views.find((v) => v.id === opt) ?? views[0];
  return {
    id, label, attrs: [],
    attrsFor: Object.fromEntries(views.map((v) => [v.id, v.kind.attrsFor?.[v.opt] ?? v.kind.attrs ?? []])),
    second: { label: 'By', options: views.map((v) => ({ id: v.id, label: v.label })) },
    rowsLabel: (opt) => view(opt).rowsLabel ?? view(opt).label,
    rows: (ds, opt) => view(opt).kind.rows(ds, view(opt).opt),
    chart: (rows, ds, opt) => view(opt).kind.chart(rows, ds, view(opt).opt),
    columns: (opt) => view(opt).kind.columns(view(opt).opt),
    callout: (r, ds, opt) => view(opt).kind.callout(r, ds, view(opt).opt),
    note: (opt) => view(opt).kind.note?.(view(opt).opt) ?? null,
  };
};
const v = (id, label, kind, opt = id, rowsLabel) => ({ id, label, kind, opt, rowsLabel });

// ---------- Herbs & Mushrooms ----------

/** Rows of 22_herbs_mushrooms.sql for one counter: whole runs (act 0), or each act's fights */
const hmRows = (ds, prefix, byAct = false) => (ds.s.herbs_mushrooms ?? [])
  .filter((r) => r.prefix === prefix && (byAct ? Number(r.act) > 0 : Number(r.act) === 0));
const hmFightsByAct = (ds) => new Map(hmRows(ds, 'fights', true).map((r) => [Number(r.act), Number(r.total)]));
const TARGETS = { self: 'Self', ally: 'Ally', enemy: 'Enemy' };
/** "enemy:POISON_POWER" -> ['Enemy', 'POISON_POWER'] */
const splitTarget = (item) => {
  const at = String(item).indexOf(':');
  return [TARGETS[item.slice(0, at)] ?? tidy(item.slice(0, at)), item.slice(at + 1)];
};
const ACT_SERIES = [1, 2, 3, 4].map((a) => ({ id: `a${a}`, label: `Act ${a}` }));
const HM_SERIES = [{ id: 'applied', label: 'Stacks applied' }, { id: 'triggered', label: 'Stacks triggered' }];
const ROLLING_OPTIONS = [
  { id: 'effects', label: 'Effects rolled', rows: 'Effects' }, { id: 'effects_act', label: 'Effects by act', rows: 'Effects' },
  { id: 'targets', label: 'Stacks applied, by target', rows: 'Targets' }, { id: 'apply_src', label: 'Apply sources', rows: 'Sources' },
  { id: 'fight', label: 'Stacks per fight', rows: 'Values' }, { id: 'act', label: 'By act', rows: 'Acts' },
  { id: 'turn', label: 'Turn start', rows: 'Values' }, { id: 'turn_no', label: 'Turn of the fight', rows: 'Turns' },
  { id: 'sources', label: 'Trigger sources', rows: 'Sources' },
];

/** Effects rolled (count and amount) for each "target:POWER", from rows of one scope */
function effectRows(countRows, amountRows) {
  const amounts = new Map(amountRows.map((r) => [`${r.act}|${r.item}`, Number(r.total)]));
  return countRows.map((r) => {
    const [target, power] = splitTarget(r.item);
    const times = Number(r.total);
    const amount = amounts.get(`${r.act}|${r.item}`) ?? 0;
    return { item: r.item, act: Number(r.act), name: `${name(power, 'powers')} (${target.toLowerCase()})`, power: name(power, 'powers'), target, times, amount, avg: ratio(amount, times), runs: Number(r.runs), wins: Number(r.wins), fights_with: Number(r.fights) };
  });
}

/**
 * A kind for Herbs or Mushrooms. key: the tally prefix ("mushroom"); noun: "Mushroom"; effect: "debuff".
 * Options: effects (each power rolled), effects_act (the same per fight in each act), targets (stacks applied),
 * fight (histogram of one fight), act, turn (histogram of one turn start), turn_no, sources (what triggered them).
 */
const rollingKind = ({ id, label, key, noun, effect }) => ({
  id, label, attrs: [],
  second: { label: 'By', options: ROLLING_OPTIONS.map(({ id: o, label: l }) => ({ id: o, label: l })) },
  rowsLabel: (opt) => ROLLING_OPTIONS.find((o) => o.id === opt)?.rows ?? 'Rows',
  attrsFor: { effects: ['target'], effects_act: ['target', 'act'], targets: [], apply_src: ['target', 'what'], sources: ['what'] },
  rows(ds, opt) {
    const fights = ds.summary.standard_fights, runs = ds.summary.standard_runs;
    if (opt === 'effects') {
      const list = effectRows(hmRows(ds, `${key}_effect`), hmRows(ds, `${key}_effect_amt`));
      const total = sum(list, 'times');
      return list.map((r) => ({
        ...r, key: r.item, n: r.times, value: ratio(r.times, total), per_fight: ratio(r.times, fights), per_run: ratio(r.times, runs),
        y: ratio(r.wins, r.runs),
      }));
    }
    if (opt === 'effects_act') {
      const actFights = hmFightsByAct(ds);
      return effectRows(hmRows(ds, `${key}_effect`, true), hmRows(ds, `${key}_effect_amt`, true)).map((r) => {
        const value = ratio(r.times, actFights.get(r.act));
        return {
          ...r, key: `${r.item}@${r.act}`, act: String(r.act), order: r.act, n: r.times, fights: actFights.get(r.act) ?? 0,
          value, [`a${r.act}`]: value, [`a${r.act}_n`]: r.times, amount_per_fight: ratio(r.amount, actFights.get(r.act)),
        };
      }).sort((a, b) => a.order - b.order || b.times - a.times);
    }
    if (opt === 'targets') {
      const stacks = new Map(hmRows(ds, `${key}_apply_amt`).map((r) => [r.item, Number(r.total)]));
      return hmRows(ds, `${key}_apply`).map((r) => {
        const times = Number(r.total), amount = stacks.get(r.item) ?? 0;
        return {
          key: r.item, name: TARGETS[r.item] ?? tidy(r.item), times, amount, n: times, runs: Number(r.runs), avg: ratio(amount, times),
          value: ratio(amount, fights), per_run: ratio(amount, runs), y: ratio(r.wins, r.runs),
        };
      }).sort((a, b) => b.amount - a.amount);
    }
    if (opt === 'apply_src') {
      const stacks = new Map(hmRows(ds, `${key}_apply_src_amt`).map((r) => [r.item, Number(r.total)]));
      const list = hmRows(ds, `${key}_apply_src`).map((r) => {
        const [target, source] = splitTarget(r.item);
        const times = Number(r.total), amount = stacks.get(r.item) ?? 0;
        return {
          key: r.item, name: `${sourceName(source)} (${target.toLowerCase()})`, source: sourceName(source), what: sourceKind(source), target,
          times, amount, n: times, avg: ratio(amount, times), runs: Number(r.runs), per_fight: ratio(amount, fights), y: ratio(r.wins, r.runs),
        };
      });
      const total = sum(list, 'amount');
      return list.map((r) => ({ ...r, value: ratio(r.amount, total) })).sort((a, b) => b.amount - a.amount);
    }
    if (opt === 'fight') {
      return histogramRows(ds, [['applied', `${key}_stacks`, 'Applied'], ['triggered', `${key}_triggered`, 'Triggered']]);
    }
    if (opt === 'act') {
      const actFights = hmFightsByAct(ds);
      const byAct = (prefix) => new Map([...groupBy(hmRows(ds, prefix, true), (r) => Number(r.act))].map(([a, list]) => [a, sum(list, 'total')]));
      const apps = byAct(`${key}_apply`), stacks = byAct(`${key}_apply_amt`), triggered = byAct(`${key}_trigger`), effects = byAct(`${key}_effect`);
      return [...actFights].map(([act, n]) => ({
        key: String(act), name: `Act ${act}`, order: act, fights: n, n,
        apps: apps.get(act) ?? 0, stacks: stacks.get(act) ?? 0, triggered_total: triggered.get(act) ?? 0, effects: effects.get(act) ?? 0,
        applied: ratio(stacks.get(act) ?? 0, n), triggered: ratio(triggered.get(act) ?? 0, n), value: ratio(stacks.get(act) ?? 0, n),
      })).sort((a, b) => a.order - b.order);
    }
    if (opt === 'turn') {
      const list = hmRows(ds, `${key}_turn`).map((r) => ({ value: Number(r.item), fights: Number(r.total) }));
      const bucket = bucketer(list);
      const total = sum(list, 'fights');
      const out = new Map();
      for (const r of list) {
        const b = bucket(r.value);
        const row = out.get(b.name) ?? { key: b.name, name: b.name, order: b.order, turns: 0, stacks: 0 };
        row.turns += r.fights;
        row.stacks += r.value * r.fights;
        out.set(b.name, row);
      }
      return [...out.values()].map((r) => ({ ...r, n: r.turns, value: ratio(r.turns, total) })).sort((a, b) => a.order - b.order);
    }
    if (opt === 'turn_no') {
      return hmRows(ds, `${key}_turn_no`).map((r) => {
        const turn = Number(r.item);
        return { key: String(turn), name: turn >= 10 ? '10+' : String(turn), order: turn, stacks: Number(r.total), n: Number(r.total), value: ratio(r.total, fights) };
      }).sort((a, b) => a.order - b.order);
    }
    // sources
    const list = hmRows(ds, `${key}_trigger`);
    const total = sum(list, 'total');
    return list.map((r) => ({
      key: r.item, name: sourceName(r.item), what: r.item === 'turn_start' ? 'Turn start' : sourceKind(r.item), runs: Number(r.runs), stacks: Number(r.total), n: Number(r.total),
      value: ratio(r.total, total),
    })).sort((a, b) => b.value - a.value);
  },
  chart(rows, ds, opt) {
    const share = { format: pctTick };
    return {
      effects: { type: 'bars', horizontal: true, value: { label: `Share of ${noun} ${effect}s rolled →`, ...share }, colorBy: { field: 'target', values: ['Enemy', 'Self', 'Ally'], label: 'Target' } },
      effects_act: { type: 'grouped', horizontal: true, series: ACT_SERIES, value: { label: 'Times per fight in the act →', format: decTick } },
      targets: { type: 'bars', value: { label: '↑ Stacks applied per fight', format: decTick }, category: { label: 'Target' } },
      apply_src: { type: 'bars', horizontal: true, value: { label: `Share of ${noun} stacks applied →`, ...share }, colorBy: { field: 'target', values: ['Enemy', 'Self', 'Ally'], label: 'Target' } },
      fight: { type: 'grouped', series: HM_SERIES, value: { label: '↑ Share of fights', ...share }, category: { label: `${noun} stacks in one fight` } },
      act: { type: 'grouped', series: HM_SERIES, value: { label: '↑ Stacks per fight', format: decTick }, category: { label: 'Act' } },
      turn: { type: 'bars', value: { label: '↑ Share of turn starts', ...share }, category: { label: `${noun} stacks triggered on one turn start` } },
      turn_no: { type: 'bars', value: { label: '↑ Stacks triggered per fight', format: decTick }, category: { label: 'Turn of the fight' } },
      sources: { type: 'bars', horizontal: true, value: { label: 'Share of stacks triggered →', ...share } },
    }[opt];
  },
  columns(opt) {
    const effectNoun = effect.charAt(0).toUpperCase() + effect.slice(1);
    return {
      effects: [nameCol(effectNoun), col('target', 'Target', 'text'), col('times', 'Times', 'int', { compare: true }),
        col('amount', 'Amount', 'int', { title: 'The amount rolled, before Artifact or other modifiers' }), col('avg', 'Avg amount', 'dec1'),
        col('value', `Share of ${effect}s`, 'pct', { compare: true }), col('per_fight', 'Per fight', 'dec'), col('per_run', 'Per run', 'dec'),
        col('runs', 'Runs with it'), col('y', 'Win %', 'pct', { title: 'Win rate of the runs it was rolled in' })],
      effects_act: [nameCol(effectNoun), col('target', 'Target', 'text'), col('act', 'Act', 'text'), col('fights', 'Fights in act'),
        col('fights_with', 'Fights with it'), col('times', 'Times'), col('amount', 'Amount'),
        col('value', 'Times per fight', 'dec', { compare: true }), col('amount_per_fight', 'Amount per fight', 'dec')],
      targets: [nameCol('Target'), col('times', 'Applications', 'int', { compare: true }), col('amount', 'Stacks applied', 'int', { compare: true }),
        col('avg', 'Stacks per application', 'dec1'), col('value', 'Stacks per fight', 'dec', { compare: true }), col('per_run', 'Stacks per run', 'dec'),
        col('runs', 'Runs with it'), col('y', 'Win %', 'pct')],
      apply_src: [nameCol('Source'), col('what', 'Kind', 'text'), col('target', 'Target', 'text'), col('times', 'Applications', 'int', { compare: true }),
        col('amount', 'Stacks applied', 'int', { compare: true }), col('avg', 'Stacks per application', 'dec1'),
        col('value', 'Share of stacks', 'pct', { compare: true }), col('per_fight', 'Stacks per fight', 'dec'),
        col('runs', 'Runs with it'), col('y', 'Win %', 'pct', { title: 'Win rate of the runs it applied them in' })],
      fight: [nameCol(`${noun} stacks in one fight`), col('change', 'Measure', 'text'), col('fights', 'Fights'), col('value', 'Share of fights', 'pct', { compare: true })],
      act: [nameCol('Act'), col('fights', 'Fights'), col('apps', 'Applications'), col('stacks', 'Stacks applied'),
        col('triggered_total', 'Stacks triggered'), col('applied', 'Applied per fight', 'dec', { compare: true }),
        col('triggered', 'Triggered per fight', 'dec', { compare: true })],
      turn: [nameCol('Stacks triggered'), col('turns', 'Turn starts', 'int', { compare: true }), col('value', 'Share of turn starts', 'pct', { compare: true })],
      turn_no: [nameCol('Turn'), col('stacks', 'Stacks triggered', 'int', { compare: true }), col('value', 'Per fight', 'dec', { compare: true })],
      sources: [nameCol('Source'), col('what', 'Kind', 'text'), col('runs', 'Runs'), col('stacks', 'Stacks triggered', 'int', { compare: true }), col('value', 'Share', 'pct', { compare: true })],
    }[opt];
  },
  callout(r, ds, opt) {
    const stacks = (n) => `${n} ${noun} ${Number(n) === 1 || n === '1' ? 'stack' : 'stacks'}`;
    return {
      effects: () => `${r.power} on ${r.target === 'Self' ? 'the player' : r.target === 'Ally' ? 'an ally' : 'an enemy'} is ${fmt.pct(r.value)} of ${noun} ${effect}s: ${fmt.int(r.times)} ${r.times === 1 ? 'time' : 'times'}, ${fmt.dec1(r.avg)} each on average (n=${r.n}).`,
      effects_act: () => `${r.name} in act ${r.act}: ${fmt.dec1(r.value)} times per fight (n=${r.n}).`,
      targets: () => `${r.name}: ${fmt.dec1(r.value)} ${noun} stacks applied per fight, ${fmt.dec1(r.avg)} per application (n=${r.n}).`,
      apply_src: () => `${r.source} gave ${fmt.pct(r.value)} of ${noun} stacks, to ${r.target === 'Self' ? 'the player' : r.target === 'Ally' ? 'an ally' : 'enemies'}: ${fmt.dec1(r.avg)} per application (n=${r.n}).`,
      fight: () => `${fmt.pct(r.value)} of fights had ${stacks(r.name)} ${r.change === 'Applied' ? 'applied' : 'triggered'} (n=${r.n}).`,
      act: () => `${r.name}: ${fmt.dec1(r.applied)} ${noun} stacks applied and ${fmt.dec1(r.triggered)} triggered per fight (n=${r.n}).`,
      turn: () => `${fmt.pct(r.value)} of turn starts with ${noun} triggered ${stacks(r.name)} (n=${r.n}).`,
      turn_no: () => `Turn ${r.name}: ${fmt.dec1(r.value)} ${noun} stacks triggered per fight (n=${r.n}).`,
      sources: () => `${r.name} triggered ${fmt.pct(r.value)} of ${noun} stacks (${fmt.int(r.stacks)}).`,
    }[opt]();
  },
  note: (opt) => ({
    effects: `Each ${noun} stack that triggers rolls one ${effect}. Target is seen from whoever applied the ${noun}. Per fight and per run are over every Standard and Daily fight and run.`,
    effects_act: 'Times per fight is over every fight in that act, with or without it.',
    targets: 'Stacks per fight and per run are over every Standard and Daily fight and run.',
    apply_src: `The card, relic, power, potion or enchantment that applied the ${noun}.`,
    fight: 'Fights with none count as 0.',
    turn: `Counts only turn starts on which at least one ${noun} stack triggered, adding up every ${noun} the player's turn start triggered.`,
    turn_no: 'Over every fight, so later turns also reflect how few fights last that long. 10+ is turn 10 or later.',
    sources: 'Turn start, or the card or potion that made them trigger early.',
  }[opt] ?? null),
});

// ---------- Choices: events and Ancients ----------

/** "DISCOMBOBULATOR-RELIC_FENCE:trade_in:ANCHOR" -> ['DISCOMBOBULATOR-RELIC_FENCE', 'trade_in', 'ANCHOR'] */
const splitEventPick = (item) => {
  const parts = String(item).split(':');
  return [parts[0], parts[1] ?? '', parts.slice(2).join(':')];
};
const isMycologist = (event) => String(event).endsWith('THE_MYCOLOGIST');

/** Event options picked. The game records only the option picked, so the x axis is each option's share of its event's picks */
const eventOptionsKind = {
  id: 'events', label: 'Event options', rowsLabel: 'Options', attrs: ['source'],
  second: against('win', 'floor'),
  rows(ds, opt) {
    const totals = groupBy(ds.s.events ?? [], (r) => r.event);
    return (ds.s.events ?? []).map((r) => ({
      key: `${r.event}.${r.option}`, name: `${name(r.event, 'events')}: ${optionName(r.event, r.option)}`, group: 'Other',
      source: name(r.event, 'events'), picks: r.picks, runs: r.runs, wins: r.wins,
      n: r.picks, yn: r.runs, x: ratio(r.picks, sum(totals.get(r.event), 'picks')), ...runOutcome(opt, r.wins, r.floor, r.runs, ds),
    }));
  },
  chart: (rows, ds, opt) => ({
    type: 'quad',
    x: { label: "Share of the event's picks →", format: pctTick, base: 0.5 },
    y: runAxis(opt, ds),
    corners: opt === 'floor' ? CORNERS.pickFloor : CORNERS.pick,
  }),
  columns: (opt) => outcomeCols([nameCol('Option'), col('source', 'Event', 'text'), col('picks', 'Picks'),
    col('x', "Share of event's picks", 'pct', { compare: true }), col('runs', 'Runs'), col('y', 'Win %', 'pct'), vsAll()], opt),
  callout: (r, ds, opt) => `${r.name} takes ${fmt.pct(r.x)} of its event's picks, and ${outcomeSays(opt, r, ds, 'runs that pick it')} (n=${r.n}).`,
  note: () => "The game records only the option picked, not the ones passed over, so there is no picked-vs-skipped comparison here.",
};

/** The choice made inside an option (TallyPick): which relic, card or roll result, against the run's outcome */
const eventChoicesKind = {
  id: 'choices', label: 'Choices inside options', rowsLabel: 'Choices', attrs: ['source', 'choice'],
  second: against('win', 'floor'),
  rows(ds, opt) {
    const list = (ds.s.event_picks ?? []).map((r) => ({ ...r, parts: splitEventPick(r.pick) })).filter((r) => !isMycologist(r.parts[0]));
    const groups = groupBy(list, (r) => `${r.parts[0]}:${r.parts[1]}`);
    return list.map((r) => {
      const [event, choice, detail] = r.parts;
      const group = groups.get(`${event}:${choice}`);
      return {
        key: r.pick, name: `${name(event, 'events')}: ${tidy(choice)} → ${name(detail)}`, group: 'Other',
        source: name(event, 'events'), choice: tidy(choice), times: Number(r.times), runs: Number(r.runs),
        n: Number(r.times), yn: Number(r.runs), x: ratio(r.times, sum(group, 'times')), even: 1 / group.length,
        ...runOutcome(opt, r.wins, r.floor, r.runs, ds),
      };
    });
  },
  chart: (rows, ds, opt) => ({
    type: 'quad',
    // An even split across the choices each one competed with, on average
    x: { label: 'Share of the choice\'s picks →', format: pctTick, base: rows.length ? sum(rows, 'even') / rows.length : 0.5 },
    y: runAxis(opt, ds),
    corners: opt === 'floor' ? CORNERS.pickFloor : CORNERS.pick,
  }),
  columns: (opt) => outcomeCols([nameCol('Choice'), col('source', 'Event', 'text'), col('choice', 'Option', 'text'), col('times', 'Times'),
    col('x', 'Share of the option\'s picks', 'pct', { compare: true }), col('runs', 'Runs'), col('y', 'Win %', 'pct'), vsAll()], opt),
  callout: (r, ds, opt) => `${r.name} is ${fmt.pct(r.x)} of ${r.source}'s ${r.choice} picks, and ${outcomeSays(opt, r, ds, 'runs that made it')} (n=${r.n}).`,
  note: () => 'What an option acted on or rolled: the relic a trade or tune-up hit, a Lever result, the card folded, and so on. Share is of the picks of the same option of the same event. The dashed line is an even split, averaged over the choices shown. Older versions don\'t have the floor reached.',
};

/** The Mycologist's prune and cultivate picks against how often each debuff was offered, and the run's outcome */
const mycologistKind = {
  id: 'mycologist', label: 'The Mycologist', rowsLabel: 'Debuffs', attrs: ['action'],
  second: against('win', 'floor'),
  rows(ds, opt) {
    const out = new Map();
    const row = (action, power) => {
      const key = `${action}:${power}`;
      if (!out.has(key)) out.set(key, { key, name: name(power, 'powers'), group: 'Other', action: action === 'prune' ? 'Prune' : 'Cultivate', which: action, offered: 0, picked: 0, runs: 0, wins: 0, floor: 0 });
      return out.get(key);
    };
    for (const r of hmRows(ds, 'myco_offer')) {
      const [action, power] = String(r.item).split(':');
      row(action, power).offered += Number(r.total);
    }
    for (const r of ds.s.event_picks ?? []) {
      const [event, action, power] = splitEventPick(r.pick);
      if (!isMycologist(event) || (action !== 'prune' && action !== 'cultivate')) continue;
      const x = row(action, power);
      x.picked += Number(r.times);
      x.runs += Number(r.runs);
      x.wins += Number(r.wins);
      x.floor += Number(r.floor ?? 0);
    }
    return [...out.values()].map((r) => ({
      // n is the offers, the sample behind the pick rate (older versions recorded picks without offers)
      ...r, n: Math.max(r.offered, r.picked), yn: r.runs, x: ratio(r.picked, r.offered), ...runOutcome(opt, r.wins, r.floor, r.runs, ds),
    }));
  },
  chart: (rows, ds, opt) => ({
    type: 'quad',
    x: { label: 'Pick rate →', format: pctTick, base: pooled(rows, 'picked', 'offered') },
    y: runAxis(opt, ds),
    corners: opt === 'floor' ? CORNERS.pickFloor : CORNERS.pick,
  }),
  columns: (opt) => outcomeCols([nameCol('Debuff'), col('action', 'Choice', 'text'), col('offered', 'Offered'), col('picked', 'Picked', 'int', { compare: true }),
    col('x', 'Pick %', 'pct', { compare: true }), col('runs', 'Runs that picked it'), col('y', 'Win %', 'pct'), vsAll()], opt),
  callout: (r, ds, opt) => `${r.name} was ${r.which === 'prune' ? 'pruned' : 'cultivated'} ${r.x == null ? `${fmt.int(r.picked)} times` : `${fmt.pct(r.x)} of the times it was offered`}, and ${outcomeSays(opt, r, ds, 'runs that picked it')} (n=${r.n}).`,
  note: () => 'Prune removes the debuff from the Mushroom pool; Cultivate adds one more copy of it (the first doubles its odds). Offers are counted from v0.4 on; earlier picks have none and are left off the chart.',
};

// ---------- Merchant ----------

const servicesKind = {
  id: 'services', label: 'Services', attrs: [],
  rows: (ds) => (ds.s.merchant ?? []).filter((r) => r.kind === 'service').map((r) => ({
    key: r.item, name: tidy(r.item), bought: r.bought, n: r.bought, value: ratio(r.bought, ds.summary.shop_visits),
    gold: ratio(r.gold, r.bought),
  })).sort((a, b) => b.value - a.value),
  chart: () => ({ type: 'bars', horizontal: true, value: { label: 'Bought, per shop visit →', format: pctTick } }),
  columns: () => [nameCol('Service'), col('bought', 'Bought', 'int', { compare: true }),
    col('value', '% of shop visits', 'pct', { compare: true }), col('gold', 'Avg gold', 'int', { compare: true })],
  callout: (r) => `${r.name} is bought on ${fmt.pct(r.value)} of shop visits, for ${fmt.int(r.gold)} gold on average.`,
  note: () => "Every mode. Cards, relics and potions bought are in the Bought column of each one's Pick rate.",
};

// ---------- Topics ----------

const CARDS = {
  id: 'cards', label: 'Cards', rowsLabel: 'Cards',
  kinds: [withScreens(cardRewardPick, cardRerollPick), cardUsage, upgradeKind('Upgrades', 'cards', 'card'), rerolledKind('Card', 'cards'), transferCardsKind],
};

const RELICS = {
  id: 'relics', label: 'Relics', rowsLabel: 'Relics',
  kinds: [relicPick, slotPick, siphonUsage, upgradeKind('Upgrades (slotted)', 'relics', 'slotted'), extraTriggersKind('Relic')],
};

const POTIONS = {
  id: 'potions', label: 'Potions', rowsLabel: 'Potions',
  kinds: [withScreens(potionRewardPick, potionRerollPick), potionUsage, rerolledKind('Potion', 'potions')],
};

const CHOICES = {
  id: 'choices', label: 'Choices',
  kinds: [eventOptionsKind, eventChoicesKind, { ...ancientPick, rowsLabel: 'Options' }, mycologistKind],
};

const RUNS = {
  id: 'runs', label: 'Runs & fights',
  kinds: [winRateKind, survivalKind, runEndsKind, encountersKind],
};

const ROLLING = [
  rollingKind({ id: 'mushrooms', label: 'Mushrooms', key: 'mushroom', noun: 'Mushroom', effect: 'debuff' }),
  rollingKind({ id: 'herbs', label: 'Herbs', key: 'herb', noun: 'Herb', effect: 'buff' }),
];

const MECHANICS = {
  id: 'mechanics', label: 'Mechanics',
  kinds: [
    viewsKind({ id: 'siphons', label: 'Siphons', views: [
      v('count', 'Count per fight', SIPHON_COUNTS, 'count', 'Values'), v('act', 'By act', SIPHON_COUNTS, 'act', 'Acts'),
      v('sources', 'Sources', siphonSourcesKind, null, 'Sources'), v('picks', 'Pick method', siphonPicksKind, null, 'Methods'),
      v('wasted', 'Wasted', wastedKind('Siphon'), null, 'Sources'), v('triggers', 'Extra triggers', extraTriggersKind('Source'), null, 'Sources'),
    ] }),
    viewsKind({ id: 'cooldown', label: 'Cooldown', views: [
      v('count', 'Count per fight', COOLDOWN_COUNTS, 'count', 'Values'), v('amount', 'Amount per fight', COOLDOWN_COUNTS, 'amount', 'Values'),
      v('act', 'By act', COOLDOWN_COUNTS, 'act', 'Acts'), v('sources', 'Sources', cooldownSourcesKind, null, 'Sources'),
      v('wasted', 'Wasted', wastedKind('Cooldown'), null, 'Sources'),
    ] }),
    viewsKind({ id: 'transfers', label: 'Transfers', views: [
      v('count', 'Count per fight', TRANSFER_COUNTS, 'count', 'Values'), v('amount', 'Amount per fight', TRANSFER_COUNTS, 'amount', 'Values'),
      v('act', 'By act', TRANSFER_COUNTS, 'act', 'Acts'), v('reach', 'Cards reached', TRANSFER_COUNTS, 'reach', 'Values'),
      v('sources', 'Sources', transferSourcesKind, null, 'Sources'),
    ] }),
    viewsKind({ id: 'rerolls', label: 'Rerolls', views: [
      v('count', 'Count per fight', REROLL_COUNTS, 'count', 'Values'), v('act', 'By act', REROLL_COUNTS, 'act', 'Acts'),
      v('causes', 'Causes', rerollCausesKind, null, 'Sources'),
    ] }),
    ...ROLLING,
    viewsKind({ id: 'upgrades', label: 'Relic upgrades', views: [v('sources', 'Sources', relicUpgradeSourcesKind, null, 'Sources')] }),
  ],
};

const MERCHANT = { id: 'merchant', label: 'Merchant', kinds: [servicesKind] };

export const INSIGHTS = [CARDS, RELICS, POTIONS, CHOICES, RUNS, MECHANICS, MERCHANT];

/** Labels and value order of the attribute filters */
export const ATTRS = {
  rarity: { label: 'Rarity', order: ['Starter', 'Basic', 'Common', 'Uncommon', 'Rare', 'Ancient', 'Shop', 'Event', 'Boss', 'Token', 'Special', 'Status', 'Curse', 'Quest', 'None', 'Unknown'] },
  type: { label: 'Type', order: ['Attack', 'Skill', 'Power', 'Status', 'Curse', 'Quest'] },
  cost: { label: 'Cost', order: ['0', '1', '2', '3', '4', '5', 'X', 'Unplayable'] },
  pool: { label: 'Pool', order: ['Discombobulator'] },
  screen: { label: 'Screen', order: ['Reward', 'Chosen Reroll'] },
  act: { label: 'Act', order: ['1', '2', '3', '4'] },
  mode: { label: 'Mode', order: ['Standard', 'Daily'] },
  source: { label: 'Source', order: [] },
  what: { label: 'Kind', order: ['Card', 'Potion', 'Relic', 'Slotted relic', 'Power', 'Turn start', 'Other'] },
  change: { label: 'Change', order: ['Reduce', 'Increase'] },
  transfer: { label: 'Transfers', order: ['Damage', 'Block', 'Energy'] },
  counter: { label: 'Counter', order: ['Card Rerolls', 'Potion Rerolls', 'Changed option count', "Rerolls of an ally's card"] },
  upgraded: { label: 'Upgraded', order: ['Relic', 'Slotted relic'] },
  room: { label: 'Room', order: ['Monster', 'Elite', 'Boss'] },
  target: { label: 'Target', order: ['Enemy', 'Self', 'Ally'] },
  action: { label: 'Choice', order: ['Prune', 'Cultivate'] },
  choice: { label: 'Option', order: [] },
};

export { scatterCallouts };
