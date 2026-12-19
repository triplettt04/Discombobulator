// Every insight the page can show. An insight has kinds (what its rows are: cards, relics, runs…) and, for some,
// a second select: "Against" when it puts an item's measure against an outcome, "By" when it splits a measure into
// groups. A kind turns a snapshot's sections into rows, and says how to chart, tabulate and describe them.
//
// Row fields every kind fills: key (unique), name, n (the sample size the minimum-n control tests). Scatter kinds add
// x, y and group; bar kinds add value.

import { isMod, meta, name, optionName, tidy } from './catalog.js';
import { rarityGroup } from './charts.js';
import { fmt, fmtChange, groupBy, ratio, sum } from './util.js';

// ---------- shared pieces ----------

const pctTick = (v) => `${Math.round(100 * v)}%`;
const decTick = (v) => Number(v).toLocaleString('en', { maximumFractionDigits: 1 });
const intTick = (v) => Math.round(Number(v)).toLocaleString('en');
// Tooltips round the same way for every mark: whole percentages, one decimal, whole counts
pctTick.tip = fmt.pct;
decTick.tip = fmt.dec1;
intTick.tip = fmt.int;

/** Win rate of all Standard and Daily runs, the baseline every "vs all runs" compares to */
const baseWin = (ds) => ratio(ds.summary.standard_wins, ds.summary.standard_runs);
const baseDmg = (ds) => ratio(ds.summary.standard_dmg, ds.summary.standard_fights);
const baseTurns = (ds) => ratio(ds.summary.standard_turns, ds.summary.standard_fights);
/** Average floor reached by all Standard and Daily runs (a win ends on the last floor) */
const baseFloor = (ds) => ratio(ds.summary.standard_floor, ds.summary.standard_runs);

/** Against: the run-level outcomes (win rate, floor reached) and the per-fight ones (damage taken, turns) */
const AGAINST = {
  win: { id: 'win', label: 'Win rate' },
  floor: { id: 'floor', label: 'Floor reached' },
  dmg: { id: 'dmg', label: 'Damage taken per fight' },
  turns: { id: 'turns', label: 'Turns per fight' },
};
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

/** Callouts for a scatter: the strongest, the weakest, and the best of the rarely picked */
function scatterCallouts(rows, spec, sentence) {
  const ok = rows.filter((r) => r.x != null && r.y != null);
  if (!ok.length) return [];
  const better = (a, b) => (spec.y.reverse ? a.y < b.y : a.y > b.y);
  const best = ok.reduce((a, b) => (better(b, a) ? b : a));
  const worst = ok.reduce((a, b) => (better(a, b) ? b : a));
  const xBase = spec.x.base ?? 0;
  const hidden = ok.filter((r) => r.x < xBase && (spec.y.reverse ? r.y < spec.y.base : r.y > spec.y.base));
  const gem = hidden.length ? hidden.reduce((a, b) => (better(b, a) ? b : a)) : null;
  return [...new Set([best, gem, worst].filter(Boolean))].map(sentence);
}

/** Corner labels: [top left, top right, bottom left, bottom right] */
const CORNERS = {
  pick: ['strong but skipped', 'strong and popular', 'weak and skipped', 'popular but weak'],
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

// ---------- Pick rate ----------

/** A kind for the Pick rate insight. take(row) -> { x numerator/denominator, wins/runs } */
const pickKind = ({ id, label, catalog, section, idOf, nameOf, take, xLabel = 'Pick rate', columns, attrs, deckKind }) => ({
  id, label, attrs: attrs ?? ITEM_ATTRS[catalog] ?? [],
  // Kinds that stay with the player (cards in the deck, relics held) can also be measured by the fights after the pick
  options: deckKind ? ['win', 'floor', 'dmg', 'turns'] : ['win', 'floor'],
  rows: (ds, opt) => {
    const perFight = deckKind && perFightOpt(opt);
    const fights = perFight ? new Map((ds.s.deck_fights ?? []).filter((f) => f.kind === deckKind).map((f) => [f.item, f])) : null;
    const base = opt === 'dmg' ? baseDmg(ds) : baseTurns(ds);
    return (ds.s[section] ?? []).map((r) => {
      const t = take(r, ds);
      const row = {
        key: idOf(r), name: nameOf(r), ...(catalog ? metaFields(catalog, idOf(r)) : { group: 'Other' }), ...t,
        n: t.offered, x: ratio(t.picked, t.offered), ...runOutcome(opt, t.wins, t.floor, t.runs, ds),
      };
      if (perFight) {
        const f = fights.get(idOf(r)) ?? { fights: 0, sum_dmg: 0, sum_turns: 0 };
        const y = ratio(opt === 'dmg' ? f.sum_dmg : f.sum_turns, f.fights);
        // Both axes need data: the offers behind the pick rate and the fights behind the average
        Object.assign(row, { fights: f.fights, y, vs_all: y == null ? null : y - base, n: Math.min(t.offered, f.fights) });
      }
      return row;
    });
  },
  chart: (rows, ds, opt) => ({
    type: 'quad',
    x: { label: `${xLabel} →`, format: pctTick, base: pooled(rows, 'picked', 'offered') },
    y: deckKind && opt === 'dmg' ? { label: '↑ Less damage taken per fight after picking', format: decTick, base: baseDmg(ds), reverse: true }
      : deckKind && opt === 'turns' ? { label: '↑ Fewer turns per fight after picking', format: decTick, base: baseTurns(ds), reverse: true }
      : runAxis(opt, ds),
    corners: deckKind && opt === 'dmg' ? CORNERS.pickDmg : deckKind && opt === 'turns' ? CORNERS.pickTurns : opt === 'floor' ? CORNERS.pickFloor : CORNERS.pick,
  }),
  columns: (opt) => [nameCol(label.replace(/s$/, '')), ...(META_COLS[catalog] ?? []),
    ...(deckKind && perFightOpt(opt)
      ? [col('offered', 'Offered'), col('picked', 'Picked'), col('x', 'Pick %', 'pct', { compare: true }),
          col('fights', 'Fights after', { title: deckKind === 'card' ? 'Fights fought with it in the deck, after the floor it was gained on' : 'Fights fought while holding it, after the floor it was gained on' }),
          col('y', opt === 'dmg' ? 'Damage taken per fight' : 'Turns per fight', 'dec', { compare: true }),
          col('vs_all', 'vs all fights', 'delta', { title: 'Minus the average over every fight' })]
      : outcomeCols(columns, opt))],
  callout: (r, ds, opt) => deckKind && perFightOpt(opt)
    ? `${r.name} is picked ${fmt.pct(r.x)} of the time it's offered. After picking it, ${opt === 'dmg' ? `the player takes ${fmt.dec1(r.y)} damage` : `fights take ${fmt.dec1(r.y)} turns`} per fight on average (${fmtChange('dec', r.vs_all)} vs all fights, ${fmt.int(r.fights)} fights).`
    : `${r.name} is picked ${fmt.pct(r.x)} of the time it's offered, and ${outcomeSays(opt, r, ds, 'runs with it')} (n=${r.n}).`,
  note: (opt) => (deckKind && perFightOpt(opt)
    ? `Counts the fights after the floor it was gained on (from any source${deckKind === 'relic' ? ': a reward or the shop' : ''}) until it was removed.`
    : null),
});

const pickCols = (offered = 'Offered', picked = 'Picked', runs = 'Runs with it') => [
  col('offered', offered), col('picked', picked), col('x', 'Pick %', 'pct', { compare: true }),
  col('runs', runs), col('y', 'Win %', 'pct'), vsAll(),
];

const PICK = {
  id: 'pick',
  label: 'Pick rate',
  second: {
    label: 'Against',
    options: [AGAINST.win, AGAINST.floor, AGAINST.dmg, AGAINST.turns],
  },
  kinds: [
    pickKind({
      id: 'cards', label: 'Cards', catalog: 'cards', section: 'card_picks', idOf: (r) => r.card, nameOf: (r) => name(r.card, 'cards'),
      take: (r) => ({ offered: r.offered, picked: r.picked, wins: r.wins_with, floor: r.floor_with, runs: r.runs_with }),
      columns: pickCols('Offered', 'Picked', 'Runs ending with it'), deckKind: 'card',
    }),
    pickKind({
      id: 'relics', label: 'Relics', catalog: 'relics', section: 'relic_choices', idOf: (r) => r.relic, nameOf: (r) => name(r.relic, 'relics'),
      take: (r) => ({ offered: r.offered, picked: r.picked, wins: r.wins_with, floor: r.floor_with, runs: r.runs_with, ended_slotted: r.ended_slotted }),
      columns: [...pickCols('Offered', 'Picked', 'Runs ending with it'), col('ended_slotted', 'Ended slotted')], deckKind: 'relic',
    }),
    pickKind({
      id: 'slotted', label: 'Slotted relics', catalog: 'relics', section: 'slotted_relics', idOf: (r) => r.relic, nameOf: (r) => name(r.relic, 'relics'),
      xLabel: 'Slot rate',
      take: (r) => ({
        offered: r.offered, picked: r.slotted, wins: r.wins_slotted, floor: r.floor_slotted, runs: r.runs_slotted,
        kept: ratio(r.kept, r.held), held: r.held, fights_slotted: r.fights_slotted,
      }),
      columns: [
        col('offered', 'Offered'), col('picked', 'Slotted'), col('x', 'Slot %', 'pct', { compare: true }),
        col('held', 'Held', { title: 'Slot Relic screens it was already slotted on' }),
        col('kept', 'Kept %', 'pct', { title: 'Of the screens it was already slotted on, the ones where it was not swapped out' }),
        col('fights_slotted', 'Fights slotted'), col('runs', 'Runs slotted in'), col('y', 'Win %', 'pct'), vsAll(),
      ],
    }),
    pickKind({
      id: 'potions', label: 'Potions', catalog: 'potions', section: 'potions', idOf: (r) => r.potion, nameOf: (r) => name(r.potion, 'potions'),
      take: (r) => ({ offered: r.offered, picked: r.picked, wins: r.wins_used, floor: r.floor_used, runs: r.runs_used }),
      columns: pickCols('Offered', 'Picked', 'Runs that used it'),
    }),
    pickKind({
      id: 'ancients', label: 'Ancient options', section: 'ancients', attrs: ['source'],
      idOf: (r) => `${r.ancient}.${r.option}`, nameOf: (r) => `${name(r.ancient, 'events')}: ${optionName(r.ancient, r.option)}`,
      take: (r) => ({ offered: r.offered, picked: r.picked, wins: r.wins_picked, floor: r.floor_picked, runs: r.picked, source: name(r.ancient, 'events') }),
      columns: [col('source', 'Ancient', 'text'), ...pickCols('Offered', 'Picked', 'Runs that picked it')],
    }),
    {
      ...pickKind({
        id: 'events', label: 'Event options', section: 'events', attrs: ['source'], xLabel: "Share of the event's picks",
        idOf: (r) => `${r.event}.${r.option}`, nameOf: (r) => `${name(r.event, 'events')}: ${optionName(r.event, r.option)}`,
        take: (r) => ({ offered: r.picks, picked: r.picks, wins: r.wins, floor: r.floor, runs: r.runs, source: name(r.event, 'events') }),
        columns: [],
      }),
      // The game records only the option picked, so the x axis is each option's share of its event's picks
      rows(ds, opt) {
        const totals = groupBy(ds.s.events ?? [], (r) => r.event);
        return (ds.s.events ?? []).map((r) => ({
          key: `${r.event}.${r.option}`, name: `${name(r.event, 'events')}: ${optionName(r.event, r.option)}`, group: 'Other',
          source: name(r.event, 'events'), picks: r.picks, runs: r.runs, wins: r.wins,
          n: r.picks, x: ratio(r.picks, sum(totals.get(r.event), 'picks')), ...runOutcome(opt, r.wins, r.floor, r.runs, ds),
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
    },
    pickKind({
      id: 'rerolls', label: 'Chosen Rerolls', catalog: 'cards', section: 'reroll_picks', idOf: (r) => r.card, nameOf: (r) => name(r.card, 'cards'),
      take: (r) => ({ offered: r.offered, picked: r.picked, wins: r.wins_picked, floor: r.floor_picked, runs: r.runs_picked }),
      columns: pickCols('Offered', 'Picked', 'Runs that picked it'),
    }),
  ],
};

// ---------- Usage ----------

/** A kind for the Play rate insight: per run against win rate or floor reached, per fight against damage taken or turns */
const usageKind = ({ id, label, catalog, verb, noun, perRun, fightKind }) => ({
  id, label, attrs: ITEM_ATTRS[catalog],
  rows(ds, opt) {
    if (!perFightOpt(opt)) {
      return perRun(ds).map((r) => ({
        ...r, ...metaFields(catalog, r.key), name: name(r.key, catalog),
        n: r.runs, x: ratio(r.uses, r.runs), ...runOutcome(opt, r.wins, r.floor, r.runs, ds),
      }));
    }
    const base = opt === 'dmg' ? baseDmg(ds) : baseTurns(ds);
    return (ds.s.usage_fights ?? []).filter((r) => r.kind === fightKind).map((r) => {
      const y = ratio(opt === 'dmg' ? r.sum_dmg : r.sum_turns, r.fights);
      return {
        key: r.item, name: name(r.item, catalog), ...metaFields(catalog, r.item),
        fights: r.fights, uses: r.uses, n: r.fights, x: ratio(r.uses, r.fights), y, vs_all: y == null ? null : y - base,
      };
    });
  },
  chart: (rows, ds, opt) => !perFightOpt(opt)
    ? {
        type: 'quad',
        x: { label: `${noun} per run →`, format: decTick, base: pooled(rows, 'uses', 'runs') },
        y: runAxis(opt, ds),
        corners: opt === 'floor' ? CORNERS.floor : CORNERS.usage,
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
  columns: (opt) => !perFightOpt(opt)
    ? outcomeCols([nameCol(label.replace(/s$/, '')), ...META_COLS[catalog], col('runs', `Runs that ${verb} it`), col('uses', noun),
        col('x', `${noun} per run`, 'dec', { compare: true }), col('y', 'Win %', 'pct'), vsAll()], opt)
    : [nameCol(label.replace(/s$/, '')), ...META_COLS[catalog], col('fights', 'Fights'), col('uses', noun),
        col('x', `${noun} per fight`, 'dec', { compare: true }),
        col('y', opt === 'dmg' ? 'Damage taken per fight' : 'Turns per fight', 'dec', { compare: true }),
        col('vs_all', 'vs all fights', 'delta', { title: 'Minus the average over every fight' })],
  callout: (r, ds, opt) => !perFightOpt(opt)
    ? `${r.name} is ${verb} ${fmt.dec1(r.x)} times a run, and ${outcomeSays(opt, r, ds, 'those runs')} (n=${r.n}).`
    : `${r.name} is ${verb} ${fmt.dec1(r.x)} times a fight, in fights where ${opt === 'dmg' ? `the player takes ${fmt.dec1(r.y)} damage` : `fights take ${fmt.dec1(r.y)} turns`} on average (${fmtChange('dec', r.vs_all)} vs all fights, n=${r.n}).`,
});

const USAGE = {
  id: 'usage',
  label: 'Usage',
  second: {
    label: 'Against',
    options: [AGAINST.win, AGAINST.floor, AGAINST.dmg, AGAINST.turns],
  },
  kinds: [
    usageKind({
      id: 'cards', label: 'Cards', catalog: 'cards', verb: 'played', noun: 'Plays', fightKind: 'card',
      perRun: (ds) => (ds.s.card_plays ?? []).map((r) => ({ key: r.card, runs: r.runs_played, wins: r.wins_played, floor: r.floor_played, uses: r.plays })),
    }),
    usageKind({
      id: 'slotted', label: 'Slotted relics', catalog: 'relics', verb: 'Siphoned', noun: 'Siphons', fightKind: 'slotted',
      perRun: (ds) => (ds.s.slotted_relics ?? []).map((r) => ({ key: r.relic, runs: r.runs_slotted, wins: r.wins_slotted, floor: r.floor_slotted, uses: r.siphons })),
    }),
    usageKind({
      id: 'potions', label: 'Potions', catalog: 'potions', verb: 'used', noun: 'Uses', fightKind: 'potion',
      perRun: (ds) => (ds.s.potions ?? []).map((r) => ({ key: r.potion, runs: r.runs_used, wins: r.wins_used, floor: r.floor_used, uses: r.used })),
    }),
  ],
};

// ---------- Upgrades ----------

const upgradeKind = (id, label, catalog, kind) => ({
  id, label, attrs: ITEM_ATTRS[catalog],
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
  columns: (opt) => opt === 'floor'
    ? [nameCol(label.replace(/s$/, '')), ...META_COLS[catalog],
        col('na', 'Runs, not upgraded'), col('a', 'Avg floor, not upgraded', 'dec1'),
        col('nb', 'Runs, upgraded'), col('b', 'Avg floor, upgraded', 'dec1'),
        col('diff', 'Upgraded minus not', 'delta1', { compare: true, title: 'Average floor reached when upgraded minus when not' })]
    : [nameCol(label.replace(/s$/, '')), ...META_COLS[catalog],
        col('na', 'Runs, not upgraded'), col('a', 'Win %, not upgraded', 'pct'),
        col('nb', 'Runs, upgraded'), col('b', 'Win %, upgraded', 'pct'),
        col('diff', 'Upgraded minus not', 'pts', { compare: true, title: 'Win rate when upgraded minus win rate when not, in percentage points' })],
  callout: (r, ds, opt) => opt === 'floor'
    ? `Runs with ${r.name} upgraded reach floor ${fmt.dec1(r.b)} on average, against ${fmt.dec1(r.a)} when it isn't (${fmtChange('dec1', r.diff)}, n=${r.n}).`
    : `Runs with ${r.name} upgraded win ${fmt.pct(r.b)} of the time, against ${fmt.pct(r.a)} when it isn't (${fmt.pts(r.diff)} pts, n=${r.n}).`,
});

const UPGRADES = {
  id: 'upgrades',
  label: 'Upgrades',
  second: { label: 'Against', options: [AGAINST.win, AGAINST.floor] },
  kinds: [upgradeKind('cards', 'Cards', 'cards', 'card'), upgradeKind('slotted', 'Slotted relics', 'relics', 'slotted')],
};

// ---------- Runs: Win rate and Survival ----------

const STANDARD = ['Standard', 'Daily'];
const groupLabel = {
  asc: (r) => [`A${r.ascension}`, Number(r.ascension)],
  mode: (r) => [r.game_mode, 0],
  players: (r) => [`${r.num_players} ${Number(r.num_players) === 1 ? 'player' : 'players'}`, Number(r.num_players)],
};

const WIN_RATE = {
  id: 'winrate',
  label: 'Win rate',
  second: { label: 'By', options: [{ id: 'asc', label: 'Ascension' }, { id: 'mode', label: 'Mode' }, { id: 'players', label: 'Party size' }] },
  kinds: [{
    id: 'runs', label: 'Runs', attrs: [],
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
  }],
};

const SURVIVAL = {
  id: 'survival',
  label: 'Survival',
  second: { label: 'By', options: [{ id: 'mode', label: 'Mode' }, { id: 'asc', label: 'Ascension' }] },
  kinds: [{
    id: 'runs', label: 'Runs', attrs: [],
    rows(ds, opt) {
      const source = (ds.s.run_floors ?? []).filter((r) => opt === 'mode' || STANDARD.includes(r.game_mode));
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
  }],
};

// ---------- Run ends ----------

/** Losses and abandons side by side, by act, floor or the encounter (or room) the run ended in */
const RUN_ENDS = {
  id: 'ends',
  label: 'Run ends',
  second: { label: 'By', options: [{ id: 'act', label: 'Act' }, { id: 'floor', label: 'Floor' }, { id: 'encounter', label: 'Encounter' }] },
  title: (k, opt) => `Losses and abandons by ${opt.label.toLowerCase()}`,
  kinds: [{
    id: 'runs', label: 'Runs', attrs: ['mode'],
    rows(ds, opt) {
      const keyOf = (r, room) => ({ act: `Act ${r.act}`, floor: `Floor ${r.floor}`, encounter: name(r[room] ?? '–') }[opt]);
      const orderOf = (r) => (opt === 'floor' ? Number(r.floor) : opt === 'act' ? Number(r.act) : 0);
      const out = new Map();
      const add = (r, room, field) => {
        const label = keyOf(r, room);
        const key = `${r.game_mode}|${label}`;
        const row = out.get(key) ?? { key, name: label, mode: r.game_mode, order: orderOf(r), losses: 0, abandons: 0 };
        row[field] += Number(r[field] ?? 0);
        out.set(key, row);
      };
      for (const r of ds.s.deaths ?? []) add(r, 'killed_by', 'losses');
      for (const r of ds.s.abandons ?? []) add(r, 'last_room', 'abandons');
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
  }],
};

// ---------- Encounters ----------

const ROOMS = ['Monster', 'Elite', 'Boss'];

const ENCOUNTERS = {
  id: 'encounters',
  label: 'Encounters',
  title: (k, opt) => `Encounters: ${opt.label.toLowerCase()}`,
  second: { label: 'Against', options: [AGAINST.dmg, AGAINST.turns, { id: 'losses', label: 'Losses per fight' }] },
  kinds: [{
    id: 'all', label: 'Encounters', attrs: ['room', 'act'],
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
  }],
};

// ---------- Mechanics ----------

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

/** Share of fights by value of one or more fight_counts measures. series: [[id, measure, change label]] */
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

const COOLDOWN_SERIES = [{ id: 'reduce', label: 'Reduce' }, { id: 'increase', label: 'Increase' }];

/** Mechanic kinds. count/amount: histograms of one fight; act: per fight in each act */
const mechanicKind = ({ id, label, noun, options, countRows, amountRows, actRows, grouped, attrs = [] }) => ({
  id, label, attrs, options,
  rows: (ds, opt) => ({ count: countRows, amount: amountRows, act: actRows }[opt])(ds),
  chart: (rows, ds, opt) => {
    const value = opt === 'act'
      ? { label: `↑ ${noun} per fight`, format: decTick }
      : { label: '↑ Share of fights', format: pctTick };
    const category = { label: opt === 'count' ? `${noun} in one fight` : opt === 'amount' ? `Amount in one fight` : 'Act' };
    return grouped ? { type: 'grouped', series: COOLDOWN_SERIES, value, category } : { type: 'bars', value, category };
  },
  columns: (opt) => opt === 'act'
    ? [nameCol('Act'), ...(grouped ? [col('change', 'Change', 'text')] : []), col('fights', 'Fights'),
        col('value', `${noun} per fight`, 'dec', { compare: true }),
        ...(id === 'siphons' || id === 'rerolls' ? [col('max', 'Most in one fight')] : []),
        ...(id === 'transfers' || grouped ? [col('amount', 'Amount per fight', 'dec', { compare: true })] : [])]
    : [nameCol(opt === 'count' ? `${noun} in one fight` : 'Amount in one fight'), ...(grouped ? [col('change', 'Change', 'text')] : []),
        col('fights', 'Fights'), col('value', 'Share of fights', 'pct', { compare: true })],
  callout: (r, ds, opt) => {
    const what = grouped ? `Cooldown ${r.change === 'Reduce' ? 'reductions' : 'increases'}` : noun;
    const one = r.name === '1' ? what.replace(/s$/, '') : what;
    if (opt === 'act') {
      const amount = r.amount == null ? '' : grouped ? `, ${fmt.dec1(r.amount)} turns ${r.change === 'Reduce' ? 'removed' : 'added'}` : `, ${fmt.dec1(r.amount)} moved`;
      return `${r.name}: ${fmt.dec1(r.value)} ${what} per fight${amount} (n=${r.n}).`;
    }
    if (opt === 'amount') return `${fmt.pct(r.value)} of fights ${grouped ? `had ${r.name} turns of Cooldown ${r.change === 'Reduce' ? 'removed' : 'added'}` : `moved ${r.name} in Transfers`} (n=${r.n}).`;
    return `${fmt.pct(r.value)} of fights had ${r.name} ${one} (n=${r.n}).`;
  },
});

/** Siphon and Reroll counts per fight come from the mod's own per-fight tallies (every clean run) */
const tallyHistogram = (prefix) => (ds) => {
  const list = (ds.s.mechanics ?? []).filter((r) => r.prefix === prefix);
  const fights = sum(list, 'total');
  return list.map((r) => ({ key: String(r.item), name: String(r.item), order: Number(r.item), fights: r.total, n: r.total, value: ratio(r.total, fights) }))
    .sort((a, b) => a.order - b.order);
};

const perAct = (field, { maxField, amountField } = {}) => (ds) => (ds.s.per_fight ?? []).map((r) => ({
  key: String(r.act), name: `Act ${r.act}`, order: Number(r.act), fights: r.fights, n: r.fights, value: ratio(r[field], r.fights),
  max: maxField ? r[maxField] : null, amount: amountField ? ratio(r[amountField], r.fights) : null,
}));

const cooldownPerAct = (ds) => (ds.s.per_fight ?? []).flatMap((r) => [
  ['reduce', 'Reduce', 'cooldown_cuts', 'cut_amt'], ['increase', 'Increase', 'cooldown_raises', 'raise_amt'],
].map(([id, change, field, amt]) => {
  const value = ratio(r[field], r.fights);
  return { key: `${id}:${r.act}`, name: `Act ${r.act}`, order: Number(r.act), change, fights: r.fights, n: r.fights, value, [id]: value, amount: ratio(r[amt], r.fights) };
}));

const MECHANICS = {
  id: 'mechanics',
  label: 'Mechanics',
  title: (k, opt) => ({ count: `${k.label}: count in one fight`, amount: `${k.label}: amount in one fight`, act: `${k.label}: per fight, by act` }[opt.id]),
  second: { label: 'By', options: [{ id: 'count', label: 'Count per fight' }, { id: 'amount', label: 'Amount per fight' }, { id: 'act', label: 'Act' }] },
  kinds: [
    mechanicKind({ id: 'siphons', label: 'Siphons', noun: 'Siphons', options: ['count', 'act'], countRows: tallyHistogram('siphon_fight'), actRows: perAct('siphons', { maxField: 'max_siphons' }) }),
    mechanicKind({ id: 'rerolls', label: 'Rerolls', noun: 'Rerolls', options: ['count', 'act'], countRows: tallyHistogram('reroll_fight'), actRows: perAct('rerolls', { maxField: 'max_rerolls' }) }),
    mechanicKind({
      id: 'transfers', label: 'Transfers', noun: 'Transfers', options: ['count', 'amount', 'act'],
      countRows: (ds) => histogramRows(ds, [['value', 'transfers']]), amountRows: (ds) => histogramRows(ds, [['value', 'transferred']]),
      actRows: perAct('transfers', { amountField: 'transferred' }),
    }),
    mechanicKind({
      id: 'cooldown', label: 'Cooldown', noun: 'Changes', options: ['count', 'amount', 'act'], grouped: true, attrs: ['change'],
      countRows: (ds) => histogramRows(ds, [['reduce', 'cuts', 'Reduce'], ['increase', 'raises', 'Increase']]),
      amountRows: (ds) => histogramRows(ds, [['reduce', 'cut_amt', 'Reduce'], ['increase', 'raise_amt', 'Increase']]),
      actRows: cooldownPerAct,
    }),
  ],
};

// ---------- Sources ----------

/** "cut_current:POTION_BELT" -> { change: 'Reduce', which: 'Current', source: 'POTION_BELT' } */
const splitCooldown = (item) => {
  const at = String(item).indexOf(':');
  const label = at < 0 ? String(item) : item.slice(0, at);
  return {
    change: label.startsWith('raise') ? 'Increase' : 'Reduce',
    which: label.endsWith('max') ? 'Max' : 'Current',
    source: at < 0 ? '' : item.slice(at + 1),
  };
};

const SOURCES = {
  id: 'sources',
  label: 'Sources',
  second: null,
  kinds: [
    {
      id: 'siphons', label: 'Siphons', attrs: [],
      rows: (ds) => (ds.s.mechanics ?? []).filter((r) => r.prefix === 'siphon_src')
        .map((r) => ({ key: r.item, name: name(r.item), runs: r.runs, value: r.total, n: r.total })).sort((a, b) => b.value - a.value),
      chart: () => ({ type: 'bars', horizontal: true, value: { label: 'Siphons →', format: intTick } }),
      columns: () => [nameCol('Source'), col('runs', 'Runs'), col('value', 'Siphons', 'int', { compare: true })],
      callout: (r) => `${r.name} caused ${fmt.int(r.value)} Siphons over ${fmt.int(r.runs)} runs.`,
    },
    {
      id: 'cooldowns', label: 'Cooldown', attrs: ['change'],
      rows: (ds) => (ds.s.mechanics ?? []).filter((r) => r.prefix === 'cooldown_src').map((r) => {
        const c = splitCooldown(r.item);
        return { key: r.item, name: name(c.source), change: c.change, which: c.which, runs: r.runs, value: r.total, n: r.total };
      }).sort((a, b) => b.value - a.value),
      chart: () => ({ type: 'bars', horizontal: true, value: { label: 'Cooldown changes →', format: intTick }, colorBy: { field: 'change', values: ['Reduce', 'Increase'], label: 'Change' } }),
      columns: () => [nameCol('Source'), col('change', 'Change', 'text'), col('which', 'Cooldown', 'text', { title: 'The current Cooldown, or the Cooldown it resets to' }),
        col('runs', 'Runs'), col('value', 'Times', 'int', { compare: true })],
      callout: (r) => `${r.name}: ${r.change === 'Reduce' ? 'reduced' : 'increased'} a ${r.which.toLowerCase()} Cooldown ${fmt.int(r.value)} times over ${fmt.int(r.runs)} runs.`,
      note: () => 'Each change counts once per relic it touched.',
    },
    {
      id: 'rerolls', label: 'Rerolls', attrs: ['what'],
      rows(ds) {
        const out = new Map();
        const kinds = { reroll_from: ['Card', 'away'], reroll_into: ['Card', 'into'], potion_reroll_from: ['Potion', 'away'], potion_reroll_into: ['Potion', 'into'] };
        for (const r of ds.s.mechanics ?? []) {
          const k = kinds[r.prefix];
          if (!k) continue;
          const key = `${k[0]}:${r.item}`;
          const row = out.get(key) ?? { key, name: name(r.item, k[0] === 'Card' ? 'cards' : 'potions'), what: k[0], away: 0, into: 0 };
          row[k[1]] += Number(r.total);
          out.set(key, row);
        }
        return [...out.values()].map((r) => ({ ...r, away_n: r.away, into_n: r.into, net: r.into - r.away, value: r.away + r.into, n: r.away + r.into }))
          .sort((a, b) => b.value - a.value);
      },
      chart: () => ({
        type: 'grouped', horizontal: true, value: { label: 'Times →', format: intTick },
        series: [{ id: 'away', label: 'Rerolled away' }, { id: 'into', label: 'Rerolled into' }],
      }),
      columns: () => [nameCol('Card or potion'), col('what', 'Kind', 'text'),
        col('away', 'Rerolled away', 'int', { compare: true, title: 'Times it was the card or potion a Reroll replaced' }),
        col('into', 'Rerolled into', 'int', { compare: true, title: 'Times a Reroll turned something into it (at random, or picked from a chosen Reroll)' }),
        col('net', 'Into minus away', 'delta', { title: 'Positive: Rerolls brought it in more often than they took it away' })],
      callout: (r) => `${r.name} was Rerolled away ${fmt.int(r.away)} times and Rerolled into ${fmt.int(r.into)} times.`,
      note: () => 'Rerolled away: the card or potion a Reroll replaced. Rerolled into: what the Reroll turned it into, at random or picked from a chosen Reroll.',
    },
  ],
};

// ---------- Merchant ----------

const MERCHANT = {
  id: 'merchant',
  label: 'Merchant',
  second: null,
  kinds: [
    {
      id: 'services', label: 'Services', attrs: [],
      rows: (ds) => (ds.s.merchant ?? []).filter((r) => r.kind === 'service').map((r) => ({
        key: r.item, name: tidy(r.item), bought: r.bought, n: r.bought, value: ratio(r.bought, ds.summary.shop_visits),
        gold: ratio(r.gold, r.bought),
      })).sort((a, b) => b.value - a.value),
      chart: () => ({ type: 'bars', horizontal: true, value: { label: 'Bought, per shop visit →', format: pctTick } }),
      columns: () => [nameCol('Service'), col('bought', 'Bought', 'int', { compare: true }),
        col('value', '% of shop visits', 'pct', { compare: true }), col('gold', 'Avg gold', 'int', { compare: true })],
      callout: (r) => `${r.name} is bought on ${fmt.pct(r.value)} of shop visits, for ${fmt.int(r.gold)} gold on average.`,
    },
    {
      id: 'purchases', label: 'Purchases', attrs: ['what'],
      rows: (ds) => (ds.s.merchant ?? []).filter((r) => r.kind !== 'service').map((r) => ({
        key: `${r.kind}:${r.item}`, name: name(r.item, { relic: 'relics', potion: 'potions', card: 'cards' }[r.kind]),
        what: tidy(r.kind), value: r.bought, n: r.bought,
      })).sort((a, b) => b.value - a.value),
      chart: () => ({ type: 'bars', horizontal: true, value: { label: 'Bought →', format: decTick } }),
      columns: () => [nameCol('Item'), col('what', 'Kind', 'text'), col('value', 'Bought', 'int', { compare: true })],
      callout: (r) => `${r.name} (${r.what.toLowerCase()}) was bought ${fmt.int(r.value)} times.`,
    },
  ],
};

export const INSIGHTS = [PICK, USAGE, UPGRADES, WIN_RATE, SURVIVAL, RUN_ENDS, ENCOUNTERS, MECHANICS, SOURCES, MERCHANT];

/** Labels and value order of the attribute filters */
export const ATTRS = {
  rarity: { label: 'Rarity', order: ['Starter', 'Basic', 'Common', 'Uncommon', 'Rare', 'Ancient', 'Shop', 'Event', 'Boss', 'Token', 'Special', 'Status', 'Curse', 'Quest', 'None', 'Unknown'] },
  type: { label: 'Type', order: ['Attack', 'Skill', 'Power', 'Status', 'Curse', 'Quest'] },
  cost: { label: 'Cost', order: ['0', '1', '2', '3', '4', '5', 'X', 'Unplayable'] },
  pool: { label: 'Pool', order: ['Discombobulator'] },
  act: { label: 'Act', order: ['1', '2', '3', '4'] },
  mode: { label: 'Mode', order: ['Standard', 'Daily'] },
  source: { label: 'Source', order: [] },
  what: { label: 'Kind', order: ['Card', 'Potion', 'Relic'] },
  change: { label: 'Change', order: ['Reduce', 'Increase'] },
  room: { label: 'Room', order: ['Monster', 'Elite', 'Boss'] },
};

export { scatterCallouts };
