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

/** Win rate of all Standard and Daily runs, the baseline every "vs all runs" compares to */
const baseWin = (ds) => ratio(ds.summary.standard_wins, ds.summary.standard_runs);
const baseDmg = (ds) => ratio(ds.summary.standard_dmg, ds.summary.standard_fights);
const baseTurns = (ds) => ratio(ds.summary.standard_turns, ds.summary.standard_fights);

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
  dmg: ['less damage, rarely used', 'less damage, used a lot', 'more damage, rarely used', 'more damage, used a lot'],
  turns: ['short fights, rarely used', 'short fights, used a lot', 'long fights, rarely used', 'long fights, used a lot'],
  pickDmg: ['less damage but skipped', 'less damage and popular', 'more damage and skipped', 'popular but more damage'],
  pickTurns: ['shorter fights but skipped', 'shorter fights and popular', 'longer fights and skipped', 'popular but longer fights'],
};

/** x baseline for a scatter: the pooled rate over the rows shown */
const pooled = (rows, num, den) => ratio(sum(rows, num), sum(rows, den));

// ---------- Pick rate ----------

/** A kind for the Pick rate insight. take(row) -> { x numerator/denominator, wins/runs } */
const pickKind = ({ id, label, catalog, section, idOf, nameOf, take, xLabel = 'Pick rate', columns, attrs, deckKind }) => ({
  id, label, attrs: attrs ?? ITEM_ATTRS[catalog] ?? [],
  // Kinds that stay with the player (cards in the deck, relics held) can also be measured by the fights after the pick
  options: deckKind ? ['win', 'dmg', 'turns'] : ['win'],
  rows: (ds, opt) => {
    const perFight = deckKind && (opt === 'dmg' || opt === 'turns');
    const fights = perFight ? new Map((ds.s.deck_fights ?? []).filter((f) => f.kind === deckKind).map((f) => [f.item, f])) : null;
    const base = opt === 'dmg' ? baseDmg(ds) : baseTurns(ds);
    return (ds.s[section] ?? []).map((r) => {
      const t = take(r, ds);
      const row = {
        key: idOf(r), name: nameOf(r), ...(catalog ? metaFields(catalog, idOf(r)) : { group: 'Other' }), ...t,
        n: t.offered, x: ratio(t.picked, t.offered), y: ratio(t.wins, t.runs),
        vs_all: t.runs ? 100 * (ratio(t.wins, t.runs) - baseWin(ds)) : null,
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
      : { label: '↑ Win rate', format: pctTick, base: baseWin(ds) },
    corners: deckKind && opt === 'dmg' ? CORNERS.pickDmg : deckKind && opt === 'turns' ? CORNERS.pickTurns : CORNERS.pick,
  }),
  columns: (opt) => [nameCol(label.replace(/s$/, '')), ...(META_COLS[catalog] ?? []),
    ...(deckKind && (opt === 'dmg' || opt === 'turns')
      ? [col('offered', 'Offered'), col('picked', 'Picked'), col('x', 'Pick %', 'pct', { compare: true }),
          col('fights', 'Fights after', { title: deckKind === 'card' ? 'Fights fought with it in the deck, after the floor it was gained on' : 'Fights fought while holding it, after the floor it was gained on' }),
          col('y', opt === 'dmg' ? 'Damage per fight' : 'Turns per fight', 'dec', { compare: true }),
          col('vs_all', 'vs all fights', 'delta', { title: 'Minus the average over every fight' })]
      : columns)],
  callout: (r, ds, opt) => deckKind && (opt === 'dmg' || opt === 'turns')
    ? `${r.name} is picked ${fmt.pct(r.x)} of the time it's offered, and fights after picking it take ${fmt.dec1(r.y)} ${opt === 'dmg' ? 'damage' : 'turns'} on average (${fmtChange('dec', r.vs_all)} vs all fights, ${fmt.int(r.fights)} fights).`
    : `${r.name} is picked ${fmt.pct(r.x)} of the time it's offered, and ${winVsAll(r.y, baseWin(ds), 'runs with it')} (n=${r.n}).`,
  note: (opt) => (deckKind && (opt === 'dmg' || opt === 'turns')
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
    options: [{ id: 'win', label: 'Win rate' }, { id: 'dmg', label: 'Damage per fight' }, { id: 'turns', label: 'Turns per fight' }],
  },
  kinds: [
    pickKind({
      id: 'cards', label: 'Cards', catalog: 'cards', section: 'card_picks', idOf: (r) => r.card, nameOf: (r) => name(r.card, 'cards'),
      take: (r) => ({ offered: r.offered, picked: r.picked, wins: r.wins_with, runs: r.runs_with }),
      columns: pickCols('Offered', 'Picked', 'Runs ending with it'), deckKind: 'card',
    }),
    pickKind({
      id: 'relics', label: 'Relics', catalog: 'relics', section: 'relic_choices', idOf: (r) => r.relic, nameOf: (r) => name(r.relic, 'relics'),
      take: (r) => ({ offered: r.offered, picked: r.picked, wins: r.wins_with, runs: r.runs_with, ended_slotted: r.ended_slotted }),
      columns: [...pickCols('Offered', 'Picked', 'Runs ending with it'), col('ended_slotted', 'Ended slotted')], deckKind: 'relic',
    }),
    pickKind({
      id: 'slotted', label: 'Slotted relics', catalog: 'relics', section: 'slotted_relics', idOf: (r) => r.relic, nameOf: (r) => name(r.relic, 'relics'),
      xLabel: 'Slot rate',
      take: (r) => ({
        offered: r.offered, picked: r.slotted, wins: r.wins_slotted, runs: r.runs_slotted,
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
      take: (r) => ({ offered: r.offered, picked: r.picked, wins: r.wins_used, runs: r.runs_used }),
      columns: pickCols('Offered', 'Picked', 'Runs that used it'),
    }),
    pickKind({
      id: 'ancients', label: 'Ancient options', section: 'ancients', attrs: ['source'],
      idOf: (r) => `${r.ancient}.${r.option}`, nameOf: (r) => `${name(r.ancient, 'events')}: ${optionName(r.ancient, r.option)}`,
      take: (r) => ({ offered: r.offered, picked: r.picked, wins: r.wins_picked, runs: r.picked, source: name(r.ancient, 'events') }),
      columns: [col('source', 'Ancient', 'text'), ...pickCols('Offered', 'Picked', 'Runs that picked it')],
    }),
    {
      ...pickKind({
        id: 'events', label: 'Event options', section: 'events', attrs: ['source'], xLabel: "Share of the event's picks",
        idOf: (r) => `${r.event}.${r.option}`, nameOf: (r) => `${name(r.event, 'events')}: ${optionName(r.event, r.option)}`,
        take: (r) => ({ offered: r.picks, picked: r.picks, wins: r.wins, runs: r.runs, source: name(r.event, 'events') }),
        columns: [],
      }),
      // The game records only the option picked, so the x axis is each option's share of its event's picks
      rows(ds) {
        const totals = groupBy(ds.s.events ?? [], (r) => r.event);
        return (ds.s.events ?? []).map((r) => ({
          key: `${r.event}.${r.option}`, name: `${name(r.event, 'events')}: ${optionName(r.event, r.option)}`, group: 'Other',
          source: name(r.event, 'events'), picks: r.picks, runs: r.runs, wins: r.wins,
          n: r.picks, x: ratio(r.picks, sum(totals.get(r.event), 'picks')), y: ratio(r.wins, r.runs),
          vs_all: r.runs ? 100 * (ratio(r.wins, r.runs) - baseWin(ds)) : null,
        }));
      },
      chart: (rows, ds) => ({
        type: 'quad',
        x: { label: "Share of the event's picks →", format: pctTick, base: 0.5 },
        y: { label: '↑ Win rate', format: pctTick, base: baseWin(ds) },
        corners: CORNERS.pick,
      }),
      columns: () => [nameCol('Option'), col('source', 'Event', 'text'), col('picks', 'Picks'),
        col('x', "Share of event's picks", 'pct', { compare: true }), col('runs', 'Runs'), col('y', 'Win %', 'pct'), vsAll()],
      callout: (r, ds) => `${r.name} takes ${fmt.pct(r.x)} of its event's picks, and ${winVsAll(r.y, baseWin(ds), 'runs that pick it')} (n=${r.n}).`,
    },
    pickKind({
      id: 'rerolls', label: 'Chosen Rerolls', catalog: 'cards', section: 'reroll_picks', idOf: (r) => r.card, nameOf: (r) => name(r.card, 'cards'),
      take: (r) => ({ offered: r.offered, picked: r.picked, wins: r.wins_picked, runs: r.runs_picked }),
      columns: pickCols('Offered', 'Picked', 'Runs that picked it'),
    }),
  ],
};

// ---------- Usage ----------

/** A kind for the Usage insight: per run against win rate, per fight against damage or turns */
const usageKind = ({ id, label, catalog, verb, noun, perRun, fightKind }) => ({
  id, label, attrs: ITEM_ATTRS[catalog],
  rows(ds, opt) {
    if (opt === 'win') {
      return perRun(ds).map((r) => ({
        ...r, ...metaFields(catalog, r.key), name: name(r.key, catalog),
        n: r.runs, x: ratio(r.uses, r.runs), y: ratio(r.wins, r.runs),
        vs_all: r.runs ? 100 * (ratio(r.wins, r.runs) - baseWin(ds)) : null,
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
  chart: (rows, ds, opt) => opt === 'win'
    ? {
        type: 'quad',
        x: { label: `${noun} per run →`, format: decTick, base: pooled(rows, 'uses', 'runs') },
        y: { label: '↑ Win rate', format: pctTick, base: baseWin(ds) },
        corners: CORNERS.usage,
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
  columns: (opt) => opt === 'win'
    ? [nameCol(label.replace(/s$/, '')), ...META_COLS[catalog], col('runs', `Runs that ${verb} it`), col('uses', noun),
        col('x', `${noun} per run`, 'dec', { compare: true }), col('y', 'Win %', 'pct'), vsAll()]
    : [nameCol(label.replace(/s$/, '')), ...META_COLS[catalog], col('fights', 'Fights'), col('uses', noun),
        col('x', `${noun} per fight`, 'dec', { compare: true }),
        col('y', opt === 'dmg' ? 'Damage per fight' : 'Turns per fight', 'dec', { compare: true }),
        col('vs_all', 'vs all fights', 'delta', { title: 'Minus the average over every fight' })],
  callout: (r, ds, opt) => opt === 'win'
    ? `${r.name} is ${verb} ${fmt.dec1(r.x)} times a run, and ${winVsAll(r.y, baseWin(ds), 'those runs')} (n=${r.n}).`
    : `${r.name} is ${verb} ${fmt.dec1(r.x)} times a fight, in fights that take ${fmt.dec1(r.y)} ${opt === 'dmg' ? 'damage' : 'turns'} on average (${fmtChange('dec', r.vs_all)} vs all fights, n=${r.n}).`,
});

const USAGE = {
  id: 'usage',
  label: 'Play rate',
  second: {
    label: 'Against',
    options: [{ id: 'win', label: 'Win rate' }, { id: 'dmg', label: 'Damage per fight' }, { id: 'turns', label: 'Turns per fight' }],
  },
  kinds: [
    usageKind({
      id: 'cards', label: 'Cards', catalog: 'cards', verb: 'played', noun: 'Plays', fightKind: 'card',
      perRun: (ds) => (ds.s.card_plays ?? []).map((r) => ({ key: r.card, runs: r.runs_played, wins: r.wins_played, uses: r.plays })),
    }),
    usageKind({
      id: 'slotted', label: 'Slotted relics', catalog: 'relics', verb: 'Siphoned', noun: 'Siphons', fightKind: 'slotted',
      perRun: (ds) => (ds.s.slotted_relics ?? []).map((r) => ({ key: r.relic, runs: r.runs_slotted, wins: r.wins_slotted, uses: r.siphons })),
    }),
    usageKind({
      id: 'potions', label: 'Potions', catalog: 'potions', verb: 'used', noun: 'Uses', fightKind: 'potion',
      perRun: (ds) => (ds.s.potions ?? []).map((r) => ({ key: r.potion, runs: r.runs_used, wins: r.wins_used, uses: r.used })),
    }),
  ],
};

// ---------- Upgrades ----------

const upgradeKind = (id, label, catalog, kind) => ({
  id, label, attrs: ITEM_ATTRS[catalog],
  rows(ds) {
    const byItem = groupBy((ds.s.upgrades ?? []).filter((r) => r.kind === kind), (r) => r.item);
    return [...byItem].map(([item, list]) => {
      const off = list.find((r) => !Number(r.upgraded)) ?? { runs: 0, wins: 0 };
      const on = list.find((r) => Number(r.upgraded)) ?? { runs: 0, wins: 0 };
      const a = ratio(off.wins, off.runs), b = ratio(on.wins, on.runs);
      return {
        key: item, name: name(item, catalog), ...metaFields(catalog, item),
        na: off.runs, nb: on.runs, a, b, n: off.runs + on.runs, diff: a != null && b != null ? 100 * (b - a) : null,
      };
    });
  },
  chart: (rows, ds) => ({ type: 'dumbbell', x: { label: 'Win rate →', format: pctTick, base: baseWin(ds) }, labels: ['Not upgraded', 'Upgraded'] }),
  columns: () => [nameCol(label.replace(/s$/, '')), ...META_COLS[catalog],
    col('na', 'Runs, not upgraded'), col('a', 'Win %, not upgraded', 'pct'),
    col('nb', 'Runs, upgraded'), col('b', 'Win %, upgraded', 'pct'),
    col('diff', 'Upgraded minus not', 'pts', { compare: true, title: 'Win rate when upgraded minus win rate when not, in percentage points' })],
  callout: (r) => `Runs with ${r.name} upgraded win ${fmt.pct(r.b)} of the time, against ${fmt.pct(r.a)} when it isn't (${fmt.pts(r.diff)} pts, n=${r.n}).`,
});

const UPGRADES = {
  id: 'upgrades',
  label: 'Upgrades',
  second: { label: 'Against', options: [{ id: 'win', label: 'Win rate' }] },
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
    chart: () => ({ type: 'lines', x: { label: 'Floor →' }, y: { label: '↑ Runs still going', format: pctTick } }),
    columns: (opt) => [nameCol(opt === 'mode' ? 'Mode' : 'Ascension'), col('runs', 'Runs'), col('wins', 'Wins'),
      col('value', 'Win %', 'pct', { compare: true }), col('floor', 'Avg floor reached', 'dec1', { compare: true }), col('median', 'Median floor')],
    callout: (r) => `${r.name}: half of runs reach floor ${r.median}, and ${fmt.pct(r.value)} win (n=${r.n}).`,
    note: (opt) => (opt === 'mode' ? null : 'Standard and Daily runs only.'),
  }],
};

// ---------- Run ends ----------

const endKind = (id, label, section, countKey, roomKey) => ({
  id, label, attrs: ['mode'],
  rows(ds, opt) {
    const source = ds.s[section] ?? [];
    const keyOf = { act: (r) => `Act ${r.act}`, floor: (r) => `Floor ${r.floor}`, encounter: (r) => r[roomKey] ?? '–' }[opt];
    const total = sum(source, countKey);
    const groups = groupBy(source, (r) => `${r.game_mode}|${keyOf(r)}`);
    return [...groups].map(([k, list]) => {
      const raw = keyOf(list[0]);
      const count = sum(list, countKey);
      return {
        key: k, name: opt === 'encounter' ? name(raw) : raw, mode: list[0].game_mode,
        order: opt === 'floor' ? Number(list[0].floor) : opt === 'act' ? Number(list[0].act) : -count,
        value: count, n: count, share: ratio(count, total),
      };
    }).sort((a, b) => a.order - b.order);
  },
  chart: (rows, ds, opt) => ({ type: 'bars', horizontal: opt === 'encounter', value: { label: `${label} →`, format: decTick }, category: { label: null } }),
  columns: (opt) => [nameCol({ act: 'Act', floor: 'Floor', encounter: roomKey === 'killed_by' ? 'Killed by' : 'Last room' }[opt]),
    col('mode', 'Mode', 'text'), col('value', label, 'int', { compare: true }), col('share', `% of ${label.toLowerCase()}`, 'pct', { compare: true })],
  callout: (r) => `${r.name}: ${fmt.int(r.value)} ${label.toLowerCase()}, ${fmt.pct(r.share)} of all (${r.mode}).`,
});

const RUN_ENDS = {
  id: 'ends',
  label: 'Run ends',
  second: { label: 'By', options: [{ id: 'act', label: 'Act' }, { id: 'floor', label: 'Floor' }, { id: 'encounter', label: 'Encounter' }] },
  kinds: [endKind('losses', 'Losses', 'deaths', 'losses', 'killed_by'), endKind('abandons', 'Abandons', 'abandons', 'abandons', 'last_room')],
};

// ---------- Encounters ----------

const encounterKind = (id, label, room) => ({
  id, label, attrs: ['act'],
  rows(ds, opt) {
    const groups = groupBy((ds.s.encounters ?? []).filter((r) => r.room_type === room), (r) => r.encounter);
    return [...groups].map(([enc, list]) => {
      const fights = sum(list, 'fights');
      const r = {
        key: enc, name: name(enc, 'encounters'), act: String(list[0].act), fights, n: fights,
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
  }),
  columns: () => [nameCol('Encounter'), col('act', 'Act', 'text'), col('fights', 'Fights'),
    col('dmg', 'Damage per fight', 'dec', { compare: true }), col('turns', 'Turns per fight', 'dec', { compare: true }),
    col('losses', 'Losses'), col('loss_rate', 'Loss rate', 'pct', { compare: true, title: 'Fights against it that ended a lost run' })],
  callout: (r, ds, opt) => opt === 'losses'
    ? `${r.name} ended ${fmt.pct(r.loss_rate)} of the runs that fought it (n=${r.n}).`
    : `${r.name} costs ${fmt.dec1(r.dmg)} damage over ${fmt.dec1(r.turns)} turns per fight (n=${r.n}).`,
});

const ENCOUNTERS = {
  id: 'encounters',
  label: 'Encounters',
  title: (k, opt) => `${k.label} encounters: ${opt.label.toLowerCase()}`,
  second: { label: 'Against', options: [{ id: 'dmg', label: 'Damage per fight' }, { id: 'turns', label: 'Turns per fight' }, { id: 'losses', label: 'Losses per fight' }] },
  kinds: [encounterKind('monster', 'Monster', 'Monster'), encounterKind('elite', 'Elite', 'Elite'), encounterKind('boss', 'Boss', 'Boss')],
};

// ---------- Mechanics ----------

const mechanicKind = (id, label, { perFight, field, maxField, amountField }) => ({
  id, label, attrs: [], options: perFight ? ['count', 'act'] : ['act'],
  rows(ds, opt) {
    if (opt === 'count') {
      const list = (ds.s.mechanics ?? []).filter((r) => r.prefix === perFight);
      const fights = sum(list, 'total');
      return list.map((r) => ({ key: String(r.item), name: String(r.item), order: Number(r.item), fights: r.total, n: r.total, value: ratio(r.total, fights) }))
        .sort((a, b) => a.order - b.order);
    }
    return (ds.s.per_fight ?? []).map((r) => ({
      key: String(r.act), name: `Act ${r.act}`, fights: r.fights, n: r.fights, value: ratio(r[field], r.fights),
      max: maxField ? r[maxField] : null, amount: amountField ? ratio(r[amountField], r.fights) : null,
    }));
  },
  chart: (rows, ds, opt) => opt === 'count'
    ? { type: 'bars', value: { label: '↑ Share of fights', format: pctTick }, category: { label: `${label} in one fight` } }
    : { type: 'bars', value: { label: `↑ ${label} per fight`, format: decTick }, category: { label: 'Act' } },
  columns: (opt) => opt === 'count'
    ? [nameCol(`${label} in one fight`), col('fights', 'Fights'), col('value', 'Share of fights', 'pct', { compare: true })]
    : [nameCol('Act'), col('fights', 'Fights'), col('value', `${label} per fight`, 'dec', { compare: true }),
        ...(maxField ? [col('max', 'Most in one fight')] : []), ...(amountField ? [col('amount', 'Amount per fight', 'dec', { compare: true })] : [])],
  callout: (r, ds, opt) => opt === 'count'
    ? `${fmt.pct(r.value)} of fights had ${r.name} ${label.toLowerCase()} (n=${r.n}).`
    : `${r.name}: ${fmt.dec(r.value)} ${label.toLowerCase()} per fight (n=${r.n}).`,
});

const MECHANICS = {
  id: 'mechanics',
  label: 'Mechanics',
  second: { label: 'By', options: [{ id: 'count', label: 'Count per fight' }, { id: 'act', label: 'Act' }] },
  kinds: [
    mechanicKind('siphons', 'Siphons', { perFight: 'siphon_fight', field: 'siphons', maxField: 'max_siphons' }),
    mechanicKind('rerolls', 'Rerolls', { perFight: 'reroll_fight', field: 'rerolls', maxField: 'max_rerolls' }),
    mechanicKind('transfers', 'Transfers', { field: 'transfers', amountField: 'transferred' }),
    mechanicKind('cooldowns', 'Cooldown cuts', { field: 'cooldown_cuts' }),
  ],
};

// ---------- Sources ----------

/** "cut_current:POTION_BELT" -> ["Cut current", "POTION_BELT"] */
const splitChange = (item) => {
  const at = String(item).indexOf(':');
  return at < 0 ? [tidy(item), ''] : [tidy(item.slice(0, at)), item.slice(at + 1)];
};

const sourceKind = (id, label, prefixes, describe) => ({
  id, label, attrs: id === 'rerolled' ? ['what'] : id === 'cooldowns' ? ['change'] : [],
  rows: (ds) => (ds.s.mechanics ?? []).filter((r) => prefixes.includes(r.prefix))
    .map((r) => ({ key: `${r.prefix}:${r.item}`, ...describe(r), runs: r.runs, value: r.total, n: r.total }))
    .sort((a, b) => b.value - a.value),
  chart: () => ({ type: 'bars', horizontal: true, value: { label: 'Times →', format: decTick } }),
  columns: () => [nameCol(id === 'rerolled' ? 'Rerolled into' : 'Source'),
    ...(id === 'cooldowns' ? [col('change', 'Change', 'text')] : []), ...(id === 'rerolled' ? [col('what', 'Kind', 'text')] : []),
    col('runs', 'Runs'), col('value', 'Times', 'int', { compare: true })],
  callout: (r) => `${r.name}: ${fmt.int(r.value)} times over ${fmt.int(r.runs)} runs.`,
});

const SOURCES = {
  id: 'sources',
  label: 'Sources',
  second: null,
  kinds: [
    sourceKind('siphons', 'Siphons', ['siphon_src'], (r) => ({ name: name(r.item) })),
    sourceKind('cooldowns', 'Cooldown changes', ['cooldown_src'], (r) => {
      const [change, source] = splitChange(r.item);
      return { name: name(source), change };
    }),
    sourceKind('rerolled', 'Rerolled into', ['reroll_into', 'potion_reroll_into'], (r) => ({
      name: name(r.item, r.prefix === 'reroll_into' ? 'cards' : 'potions'), what: r.prefix === 'reroll_into' ? 'Card' : 'Potion',
    })),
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
  change: { label: 'Change', order: [] },
};

export { scatterCallouts };
