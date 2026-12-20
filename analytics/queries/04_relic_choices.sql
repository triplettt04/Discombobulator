-- Relic rewards: offered and picked, and runs that ended with the relic (held or slotted), won, and the floors they
-- reached. Picked against skipped: of the runs that were offered it, the ones that took it at least once and the ones
-- that never did, with the wins and floors of each (0 for relics never offered).
WITH offered AS (
  SELECT c.item AS relic, count(*) AS offered, coalesce(sum(c.picked), 0) AS picked
  FROM v_choices c JOIN standard_runs r ON r.id = c.run_id
  WHERE c.kind = 'relic'
  GROUP BY c.item
),
per_run AS (
  SELECT c.item AS relic, c.run_id, max(coalesce(c.picked, 0)) AS took
  FROM v_choices c JOIN standard_runs r ON r.id = c.run_id
  WHERE c.kind = 'relic'
  GROUP BY c.item, c.run_id
),
split AS (
  SELECT p.relic,
         sum(p.took) AS runs_picked, sum(p.took * r.victory) AS wins_picked, sum(p.took * r.floor) AS floor_picked,
         sum(1 - p.took) AS runs_skipped, sum((1 - p.took) * r.victory) AS wins_skipped, sum((1 - p.took) * r.floor) AS floor_skipped
  FROM per_run p JOIN standard_runs r ON r.id = p.run_id
  GROUP BY p.relic
),
ending AS (
  SELECT v.relic, count(*) AS runs_with, coalesce(sum(r.victory), 0) AS wins_with,
         coalesce(sum(r.floor), 0) AS floor_with, sum(v.slotted) AS ended_slotted
  FROM (SELECT relic, run_id, sum(slotted) AS slotted FROM v_relics GROUP BY relic, run_id) v
  JOIN standard_runs r ON r.id = v.run_id
  GROUP BY v.relic
)
SELECT o.relic, o.offered, o.picked, coalesce(e.runs_with, 0) AS runs_with, coalesce(e.wins_with, 0) AS wins_with,
       coalesce(e.floor_with, 0) AS floor_with, coalesce(e.ended_slotted, 0) AS ended_slotted,
       s.runs_picked, s.wins_picked, s.floor_picked, s.runs_skipped, s.wins_skipped, s.floor_skipped
FROM offered o LEFT JOIN ending e ON e.relic = o.relic JOIN split s ON s.relic = o.relic
UNION ALL
SELECT e.relic, 0, 0, e.runs_with, e.wins_with, e.floor_with, e.ended_slotted, 0, 0, 0, 0, 0, 0
FROM ending e WHERE e.relic NOT IN (SELECT relic FROM offered)
ORDER BY runs_with DESC;
