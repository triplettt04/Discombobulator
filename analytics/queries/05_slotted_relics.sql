-- Slotted relics: how often offered on the Slot Relic screen and slotted, how often kept when already slotted, fights
-- spent slotted, Siphons per slotted fight, upgrades, and win rate of runs that ended with it slotted. held: Slot 
-- Relic screens it was already slotted on; kept: of those, the ones where the player didn't swap it out
WITH t AS (
  SELECT t.item AS relic,
         sum(CASE WHEN t.prefix = 'slot_offer' THEN t.n END) AS offered,
         sum(CASE WHEN t.prefix = 'slot_held' THEN t.n END) AS held,
         sum(CASE WHEN t.prefix = 'slot_kept' THEN t.n END) AS kept,
         sum(CASE WHEN t.prefix = 'slot' THEN t.n END) AS times_slotted,
         sum(CASE WHEN t.prefix = 'unslot' THEN t.n END) AS times_swapped_out,
         sum(CASE WHEN t.prefix = 'slotted_floors' THEN t.n END) AS floors_slotted,
         sum(CASE WHEN t.prefix = 'slotted_fights' THEN t.n END) AS fights_slotted,
         sum(CASE WHEN t.prefix = 'siphon' THEN t.n END) AS siphons,
         sum(CASE WHEN t.prefix = 'slot_upgrade' THEN t.n END) AS upgrades,
         count(DISTINCT CASE WHEN t.prefix = 'slotted_floors' THEN t.run_id END) AS runs_slotted
  FROM v_tally t JOIN standard_runs r ON r.id = t.run_id
  WHERE t.prefix IN ('slot', 'slot_offer', 'slot_held', 'slot_kept', 'unslot', 'slotted_floors', 'slotted_fights', 'siphon', 'slot_upgrade')
  GROUP BY t.item
),
ending AS (
  SELECT s.relic, count(*) AS runs_ending, avg(s.level) AS avg_level, avg(r.victory) AS win_rate
  FROM v_slotted s JOIN standard_runs r ON r.id = s.run_id
  GROUP BY s.relic
)
SELECT t.relic, coalesce(t.offered, 0) AS offered, t.runs_slotted, coalesce(t.times_slotted, 0) AS times_slotted,
       round(100.0 * t.times_slotted / nullif(t.offered, 0), 1) AS slot_pct,
       coalesce(t.held, 0) AS held, round(100.0 * t.kept / nullif(t.held, 0), 1) AS kept_pct,
       coalesce(t.times_swapped_out, 0) AS swapped_out, coalesce(t.floors_slotted, 0) AS floors_slotted,
       coalesce(t.fights_slotted, 0) AS fights_slotted, coalesce(t.siphons, 0) AS siphons,
       round(1.0 * t.siphons / nullif(t.fights_slotted, 0), 2) AS siphons_per_fight,
       coalesce(t.upgrades, 0) AS upgrades,
       coalesce(e.runs_ending, 0) AS runs_ending_slotted, round(e.avg_level, 2) AS avg_end_level,
       round(100.0 * e.win_rate, 1) AS win_pct_ending_slotted
FROM t LEFT JOIN ending e ON e.relic = t.relic
ORDER BY fights_slotted DESC, floors_slotted DESC;
