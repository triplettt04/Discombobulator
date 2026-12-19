-- Slotted relics: offered on the Slot Relic screen and slotted, kept when already slotted, fights spent slotted,
-- Siphons, upgrades, runs it was slotted in (won, and the floors they reached), and runs that ended with it slotted (and won, and upgraded).
-- held: Slot Relic screens it was already slotted on; kept: of those, the ones where it wasn't swapped out.
WITH t AS (
  SELECT t.item AS relic,
         coalesce(sum(CASE WHEN t.prefix = 'slot_offer' THEN t.n END), 0) AS offered,
         coalesce(sum(CASE WHEN t.prefix = 'slot' THEN t.n END), 0) AS slotted,
         coalesce(sum(CASE WHEN t.prefix = 'slot_held' THEN t.n END), 0) AS held,
         coalesce(sum(CASE WHEN t.prefix = 'slot_kept' THEN t.n END), 0) AS kept,
         coalesce(sum(CASE WHEN t.prefix = 'unslot' THEN t.n END), 0) AS swapped_out,
         coalesce(sum(CASE WHEN t.prefix = 'slotted_floors' THEN t.n END), 0) AS floors_slotted,
         coalesce(sum(CASE WHEN t.prefix = 'slotted_fights' THEN t.n END), 0) AS fights_slotted,
         coalesce(sum(CASE WHEN t.prefix = 'siphon' THEN t.n END), 0) AS siphons,
         coalesce(sum(CASE WHEN t.prefix = 'slot_upgrade' THEN t.n END), 0) AS upgrades,
         count(DISTINCT CASE WHEN t.prefix = 'slotted_floors' THEN t.run_id END) AS runs_slotted,
         count(DISTINCT CASE WHEN t.prefix = 'slotted_floors' AND r.victory = 1 THEN t.run_id END) AS wins_slotted,
         -- One slotted_floors tally per run and relic, so this adds each run's floor once
         coalesce(sum(CASE WHEN t.prefix = 'slotted_floors' THEN r.floor END), 0) AS floor_slotted
  FROM v_tally t JOIN standard_runs r ON r.id = t.run_id
  WHERE t.prefix IN ('slot', 'slot_offer', 'slot_held', 'slot_kept', 'unslot', 'slotted_floors', 'slotted_fights', 'siphon', 'slot_upgrade')
  GROUP BY t.item
),
ending AS (
  SELECT s.relic, count(*) AS runs_ending, coalesce(sum(r.victory), 0) AS wins_ending,
         coalesce(sum(s.level), 0) AS sum_end_level
  FROM v_slotted s JOIN standard_runs r ON r.id = s.run_id
  GROUP BY s.relic
)
SELECT t.*, coalesce(e.runs_ending, 0) AS runs_ending, coalesce(e.wins_ending, 0) AS wins_ending,
       coalesce(e.sum_end_level, 0) AS sum_end_level
FROM t LEFT JOIN ending e ON e.relic = t.relic
ORDER BY fights_slotted DESC, floors_slotted DESC;
