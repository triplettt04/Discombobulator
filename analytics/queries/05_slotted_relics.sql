-- Slotted relics: how often slotted, floors spent slotted, Siphons per slotted floor, upgrades,
-- and win rate of runs that ended with it slotted
WITH t AS (
  SELECT t.item AS relic,
         sum(CASE WHEN t.prefix = 'slot' THEN t.n END) AS times_slotted,
         sum(CASE WHEN t.prefix = 'unslot' THEN t.n END) AS times_swapped_out,
         sum(CASE WHEN t.prefix = 'slotted_floors' THEN t.n END) AS floors_slotted,
         sum(CASE WHEN t.prefix = 'siphon' THEN t.n END) AS siphons,
         sum(CASE WHEN t.prefix = 'slot_upgrade' THEN t.n END) AS upgrades,
         count(DISTINCT CASE WHEN t.prefix = 'slotted_floors' THEN t.run_id END) AS runs_slotted
  FROM v_tally t JOIN standard_runs r ON r.id = t.run_id
  WHERE t.prefix IN ('slot', 'unslot', 'slotted_floors', 'siphon', 'slot_upgrade')
  GROUP BY t.item
),
ending AS (
  SELECT s.relic, count(*) AS runs_ending, avg(s.level) AS avg_level, avg(r.victory) AS win_rate
  FROM v_slotted s JOIN standard_runs r ON r.id = s.run_id
  GROUP BY s.relic
)
SELECT t.relic, t.runs_slotted, coalesce(t.times_slotted, 0) AS times_slotted,
       coalesce(t.times_swapped_out, 0) AS swapped_out, coalesce(t.floors_slotted, 0) AS floors_slotted,
       coalesce(t.siphons, 0) AS siphons,
       round(1.0 * t.siphons / nullif(t.floors_slotted, 0), 2) AS siphons_per_floor,
       coalesce(t.upgrades, 0) AS upgrades,
       coalesce(e.runs_ending, 0) AS runs_ending_slotted, round(e.avg_level, 2) AS avg_end_level,
       round(100.0 * e.win_rate, 1) AS win_pct_ending_slotted
FROM t LEFT JOIN ending e ON e.relic = t.relic
ORDER BY floors_slotted DESC;
